using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

public sealed class Proceso033SwissMedical : ProcesoBase
{
    public Proceso033SwissMedical(AfiliacionesDb db, ILogger<Proceso033SwissMedical> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("033");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        r.Info("Lee " + Db.Opt.Tablas.Salida + " (no DGIAA). Universo: primario clase 11 y SR 60/61. Ventana de 3 meses.");

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);

        const string sql = """
            SELECT t.nCuil, tit.nSituacionRevista
            FROM   TitularPadron t
            INNER JOIN Titular tit ON tit.nCuil = t.nCuil AND tit.nOrden = 0
            WHERE  t.sPrimario = '1' AND t.nClase = 11
              AND  tit.nSituacionRevista IN (60, 61)
            ORDER BY t.nCuil
            """;
        var filas = new List<(decimal Cuil, int Sr)>();
        await using (var cmd = Db.Cmd(cn, sql))
        await using (var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false))
        {
            while (await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false))
            {
                filas.Add((rd.GetDecimal(0), Convert.ToInt32(rd.GetValue(1))));
            }
        }

        foreach (var fila in filas)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            r.Leidos++;
            var vigente = await HayAporteSalidaAsync(cn, fila.Cuil, ctx).ConfigureAwait(false);
            var destino = ReglasSwissMedical.Destino(vigente);
            r.Info("CUIL " + fila.Cuil.ToString("0") + ": aporte en Salida=" + vigente
                + ". Pasa de " + fila.Sr + " a " + destino + ".");
            r.Caso(fila.Cuil, "Situación titular", fila.Sr, destino, vigente ? "Con aporte en Salida" : "Sin aporte en Salida");
            await Db.PonerSituacionTitularAsync(cn, fila.Cuil, destino, ctx.Hoy, true, null, false, ctx.Simular, ctx.CancellationToken).ConfigureAwait(false);
            r.Modificados++;
            if (destino == Sr.SwissConAportes)
            {
                // Clarion sólo suma el contador visible cuando queda en 61.
            }

            var fams = await Db.FamiliaresAsync(cn, fila.Cuil, ctx.CancellationToken).ConfigureAwait(false);
            foreach (var fam in fams.Where(f => ReglasSwissMedical.TocarFamiliar(f.NSituacionRevista)))
            {
                r.Familiares++;
            }

            if (!ctx.Simular)
            {
                await Db.PropagarFamiliaresAsync(
                    cn, fila.Cuil, destino, ctx.Hoy, true, false,
                    AfiliacionesDb.FamiliaresModificables,
                    false, ctx.CancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<bool> HayAporteSalidaAsync(System.Data.Odbc.OdbcConnection cn, decimal cuil, ContextoEjecucion ctx)
    {
        var sql = "SELECT sPeriodo FROM " + Db.Opt.Tablas.Salida + " WHERE nCuil = ?";
        await using var cmd = Db.Cmd(cn, sql);
        AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
        await using var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false);
        while (await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false))
        {
            var p = Periodo.Parsear(rd.IsDBNull(0) ? null : Convert.ToString(rd.GetValue(0)));
            if (p is not null && ReglasVigencia.AporteVigente(p, ctx.Hoy, ReglasVigencia.MesesSwiss033))
            {
                return true;
            }
        }

        return false;
    }
}
