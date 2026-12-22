using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

public sealed class Proceso029PersonalDomestico : ProcesoBase
{
    public Proceso029PersonalDomestico(AfiliacionesDb db, ILogger<Proceso029PersonalDomestico> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("029");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        r.Info("CUIT empleador 99-00000009-8. Vigencia: período + 4 meses, contra el último día del mes. Replica Max(sPeriodo) sin filtrar concepto.");

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        await using var dgi = Db.AbrirDgi();
        await dgi.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);

        const string sql = """
            SELECT nCuil FROM TitularPadron
            WHERE  nCuit = ? AND sPrimario = '1'
            ORDER BY nCuil
            """;
        await using var cmd = Db.Cmd(cn, sql);
        AfiliacionesDb.AddDec(cmd, "@cuit", CuitsEspeciales.PersonalDomestico);
        var cuiles = new List<decimal>();
        await using (var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false))
        {
            while (await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false))
            {
                cuiles.Add(rd.GetDecimal(0));
            }
        }

        foreach (var cuil in cuiles)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            r.Leidos++;
            if (await Db.EsIntocableAportesAsync(cn, cuil, true, ctx.CancellationToken).ConfigureAwait(false))
            {
                r.Omitidos++;
                continue;
            }

            var titular = await Db.TitularOrdenCeroAsync(cn, cuil, ctx.CancellationToken).ConfigureAwait(false);
            if (titular is null || NoModificable(titular, r))
            {
                r.Omitidos++;
                continue;
            }

            var (maxPeriodo, filasMax) = await AportesDelMaxAsync(dgi, cuil, ctx.CancellationToken).ConfigureAwait(false);
            var fams = await Db.FamiliaresAsync(cn, cuil, ctx.CancellationToken).ConfigureAwait(false);
            var decision = ReglasPersonalDomestico.Decidir(maxPeriodo, filasMax, fams.Count, ctx.Hoy);

            r.Info("CUIL " + cuil.ToString("0") + ": MAX período=" + (maxPeriodo ?? "-")
                + " O02=" + decision.TitularPaga + " O16=" + decision.FamiliaresPagos
                + ". Titular pasa de " + titular.NSituacionRevista + " a " + decision.SrTitular + ".");
            r.Caso(cuil, "Situación titular", titular.NSituacionRevista, decision.SrTitular,
                "Último período " + (maxPeriodo ?? "-") + ", O02 " + (decision.TitularPaga ? "sí" : "no") + ", O16 " + decision.FamiliaresPagos);

            await Db.PonerSituacionTitularAsync(cn, cuil, decision.SrTitular, ctx.Hoy, false, null, false, ctx.Simular, ctx.CancellationToken).ConfigureAwait(false);
            r.Modificados++;

            foreach (var fam in fams.Where(f => ReglasPersonalDomestico.TocarFamiliar(f.NSituacionRevista)))
            {
                r.Familiares++;
            }

            if (!ctx.Simular)
            {
                await Db.PropagarFamiliaresAsync(cn, cuil, decision.SrFamiliar, ctx.Hoy, false, false, AfiliacionesDb.FamiliaresModificables, false, ctx.CancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<(string? Max, List<(string Periodo, string Concepto)> Filas)> AportesDelMaxAsync(
        System.Data.Odbc.OdbcConnection dgi, decimal cuil, CancellationToken ct)
    {
        var tabla = Db.Opt.Tablas.Aportes;
        await using var maxCmd = Db.Cmd(dgi, "SELECT MAX(sPeriodo) FROM " + tabla + " WHERE nCuit = ?");
        AfiliacionesDb.AddDec(maxCmd, "@cuil", cuil);
        var maxObj = await maxCmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        var max = maxObj is null or DBNull ? null : Convert.ToString(maxObj)?.Trim();
        var list = new List<(string, string)>();
        if (string.IsNullOrEmpty(max))
        {
            return (max, list);
        }

        await using var cmd = Db.Cmd(dgi, "SELECT sPeriodo, sConcepto FROM " + tabla + " WHERE nCuit = ? AND sPeriodo = ? AND sConcepto IN ('O02','O12','O16')");
        AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
        AfiliacionesDb.AddStr(cmd, "@p", max);
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add((
                Convert.ToString(rd.GetValue(0)) ?? "",
                rd.IsDBNull(1) ? "" : Convert.ToString(rd.GetValue(1)) ?? ""));
        }

        return (max, list);
    }
}
