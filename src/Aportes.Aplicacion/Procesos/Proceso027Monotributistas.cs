using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

public sealed class Proceso027Monotributistas : ProcesoBase
{
    public Proceso027Monotributistas(AfiliacionesDb db, ILogger<Proceso027Monotributistas> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("027");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        var corte = ReglasVigencia.CorteMonotributo(ctx.Hoy);
        r.Info("Corte = hoy menos 30 días, mes " + corte.Aaaamm + ". Replica: el primer mes faltante pasa de 40 a 41 (los comentarios pedían 3 seguidos / 5 totales).");

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        await using var dgi = Db.AbrirDgi();
        await dgi.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);

        const string sql = """
            SELECT nCuil, dFechaIngreso FROM TitularPadron
            WHERE  nCuit = ? AND sPrimario = '1'
            ORDER BY nCuil
            """;
        await using var cmd = Db.Cmd(cn, sql);
        AfiliacionesDb.AddDec(cmd, "@cuit", CuitsEspeciales.Monotributo);
        var filas = new List<(decimal Cuil, DateTime? Ingreso)>();
        await using (var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false))
        {
            while (await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false))
            {
                filas.Add((rd.GetDecimal(0), rd.IsDBNull(1) ? null : rd.GetDateTime(1)));
            }
        }

        foreach (var fila in filas)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            r.Leidos++;
            if (await Db.EsIntocableAportesAsync(cn, fila.Cuil, true, ctx.CancellationToken).ConfigureAwait(false))
            {
                r.Omitidos++;
                continue;
            }

            var titular = await Db.TitularOrdenCeroAsync(cn, fila.Cuil, ctx.CancellationToken).ConfigureAwait(false);
            if (titular is null || NoModificable(titular, r))
            {
                r.Omitidos++;
                continue;
            }

            var alta = fila.Ingreso is { } fi ? Periodo.De(fi) : corte;
            var pagos = await PagosAsync(dgi, fila.Cuil, ctx.CancellationToken).ConfigureAwait(false);
            var seo = await HaySeoAsync(dgi, fila.Cuil, ctx.CancellationToken).ConfigureAwait(false);
            var decision = ReglasMonotributo.Decidir(
                titular.NSituacionRevista,
                fila.Ingreso ?? ctx.Hoy,
                alta,
                corte,
                pagos,
                seo,
                ctx.Hoy);

            if (!decision.Tocar || decision.SrTitular is null)
            {
                r.Omitidos++;
                r.Info("CUIL " + fila.Cuil.ToString("0") + ": marca no reconocida o sin cambios. Se queda en " + titular.NSituacionRevista + ".");
                continue;
            }

            r.Info("CUIL " + fila.Cuil.ToString("0") + ": hueco=" + decision.Hueco
                + ". Titular pasa de " + titular.NSituacionRevista + " a " + decision.SrTitular + ".");
            r.Caso(fila.Cuil, "Situación titular", titular.NSituacionRevista, decision.SrTitular,
                decision.Hueco ? "Falta un pago mensual o la última marca es sin aportes" : "Sin meses faltantes");

            await Db.PonerSituacionTitularAsync(cn, fila.Cuil, decision.SrTitular.Value, ctx.Hoy, false, null, true, ctx.Simular, ctx.CancellationToken).ConfigureAwait(false);
            r.Modificados++;

            var fams = await Db.FamiliaresAsync(cn, fila.Cuil, ctx.CancellationToken).ConfigureAwait(false);
            foreach (var fam in fams.Where(f => ReglasMonotributo.TocarFamiliar(f.NSituacionRevista)))
            {
                r.Familiares++;
            }

            if (!ctx.Simular)
            {
                await Db.PropagarFamiliaresAsync(cn, fila.Cuil, decision.SrFamiliar, ctx.Hoy, false, false, AfiliacionesDb.FamiliaresModificables, true, ctx.CancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<List<(Periodo Periodo, string? Estado)>> PagosAsync(System.Data.Odbc.OdbcConnection dgi, decimal cuil, CancellationToken ct)
    {
        var sql = "SELECT sPeriodo, sEstado FROM " + Db.Opt.Tablas.PagosMonotributo + " WHERE nCuil = ? ORDER BY sPeriodo";
        await using var cmd = Db.Cmd(dgi, sql);
        AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
        var list = new List<(Periodo, string?)>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            var p = Periodo.Parsear(rd.IsDBNull(0) ? null : Convert.ToString(rd.GetValue(0)));
            if (p is not null)
            {
                list.Add((p.Value, rd.IsDBNull(1) ? null : Convert.ToString(rd.GetValue(1))));
            }
        }

        return list;
    }

    private async Task<bool> HaySeoAsync(System.Data.Odbc.OdbcConnection dgi, decimal cuil, CancellationToken ct)
    {
        var sql = "SELECT 1 FROM " + Db.Opt.Tablas.Aportes + " WHERE nCuit = ? AND sConcepto = 'SEO'";
        await using var cmd = Db.Cmd(dgi, sql);
        AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
        var o = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return o is not null && o is not DBNull;
    }
}
