using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

public sealed class Proceso023UltPeriodo : ProcesoBase
{
    public Proceso023UltPeriodo(AfiliacionesDb db, ILogger<Proceso023UltPeriodo> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("023");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        r.Info("Decisión del área (16/11/2026): por vínculo, el período más nuevo de DGIAA completa el último aporte vacío (nulo, en blanco o 000000) "
            + "y reemplaza uno más viejo; nunca lo pisa con uno más viejo. Destino TitularPadron.sUltAporte, no UltApo.tps.");

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);

        // El Clarion leía DGIAA para elegir y DgiCompleto (el mismo dbo.DGIAA) para el valor. Ahora una sola
        // lectura, con el período más nuevo del vínculo; el NULL entra (el <> solo lo dejaba afuera).
        const string sql = """
            SELECT t.nCuil, t.nCuit, t.nSucursal, t.sUltAporte, d.sPeriodo
            FROM   TitularPadron t
            JOIN   (SELECT nCuil, nCuit, MAX(sPeriodo) AS sPeriodo FROM DGIAA GROUP BY nCuil, nCuit) d
                   ON d.nCuil = t.nCuil AND d.nCuit = t.nCuit
            WHERE  t.sUltAporte IS NULL OR t.sUltAporte <> d.sPeriodo
            ORDER BY t.nCuil, t.nCuit, t.nSucursal
            """;

        var filas = new List<(decimal Cuil, decimal Cuit, int Sucursal, string? Ult, string? PeriodoAfip)>();
        await using (var cmd = Db.Cmd(cn, sql))
        await using (var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false))
        {
            while (await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false))
            {
                filas.Add((
                    rd.GetDecimal(0),
                    rd.GetDecimal(1),
                    rd.IsDBNull(2) ? 0 : Convert.ToInt32(rd.GetValue(2)),
                    rd.IsDBNull(3) ? null : Convert.ToString(rd.GetValue(3)),
                    rd.IsDBNull(4) ? null : Convert.ToString(rd.GetValue(4))));
            }
        }

        foreach (var fila in filas)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            r.Leidos++;
            var grabar = ReglasUltPeriodo.PeriodoAGrabar(fila.PeriodoAfip, fila.Ult);
            if (grabar is null)
            {
                r.Omitidos++;
                continue;
            }

            var vacio = Periodo.Parsear(fila.Ult) is null;
            r.Info("CUIL " + fila.Cuil.ToString("0") + " CUIT " + fila.Cuit.ToString("0") + " sucursal " + fila.Sucursal
                + ": sUltAporte pasa de " + (string.IsNullOrWhiteSpace(fila.Ult) ? "(vacío)" : fila.Ult.Trim()) + " a " + grabar + ".");
            r.Caso(fila.Cuil, "Último aporte", fila.Ult, grabar,
                vacio ? "Vacío en el padrón: se completa con el último de DGIAA" : "DGIAA trae un período más nuevo", fila.Cuit);
            r.Modificados++;
            if (ctx.Simular)
            {
                continue;
            }

            const string upd = "UPDATE TitularPadron SET sUltAporte = ? WHERE nCuil = ? AND nCuit = ? AND nSucursal = ?";
            await using var u = Db.Cmd(cn, upd);
            AfiliacionesDb.AddStr(u, "@p", grabar);
            AfiliacionesDb.AddDec(u, "@cuil", fila.Cuil);
            AfiliacionesDb.AddDec(u, "@cuit", fila.Cuit);
            AfiliacionesDb.AddInt(u, "@suc", fila.Sucursal);
            await u.ExecuteNonQueryAsync(ctx.CancellationToken).ConfigureAwait(false);
        }
    }
}
