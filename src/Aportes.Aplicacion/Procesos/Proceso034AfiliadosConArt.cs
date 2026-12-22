using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

public sealed class Proceso034AfiliadosConArt : ProcesoBase
{
    public Proceso034AfiliadosConArt(AfiliacionesDb db, ILogger<Proceso034AfiliadosConArt> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("034");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        r.Info("Sin ventana de vigencia. SR 1 con primario común: default Clarion = No (RechazarSiempre). Replica: un ART viejo también pasa de 1/2/3 a 20. Cambio del 24/11/2026: si ese mismo período también aporta un empleador, no se toca.");

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);

        // Decisión del área (24/11/2026): si en el mismo período también aporta un empleador (no ART,
        // CUIT distinto del CUIL), no pasa a 20. El Clarion lo pasaba igual.
        const string sql = """
            SELECT d.nCuil, d.nCuit, d.sPeriodo
            FROM   DgiAA d
            WHERE  d.nCuit IN (SELECT nCuit FROM PadronART)
              AND  d.sPeriodo = (
                     SELECT MAX(d2.sPeriodo)
                     FROM   DgiAA d2
                     WHERE  d2.nCuil = d.nCuil
                   )
              AND  NOT EXISTS (
                     SELECT 1
                     FROM   DgiAA d3
                     WHERE  d3.nCuil = d.nCuil
                       AND  d3.sPeriodo = d.sPeriodo
                       AND  d3.nCuit <> d3.nCuil
                       AND  d3.nCuit NOT IN (SELECT nCuit FROM PadronART)
                   )
            ORDER BY d.nCuil, d.nCuit
            """;

        var filas = new List<(decimal Cuil, decimal Cuit, string Periodo)>();
        await using (var cmd = Db.Cmd(cn, sql))
        await using (var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false))
        {
            while (await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false))
            {
                filas.Add((
                    rd.GetDecimal(0),
                    rd.GetDecimal(1),
                    rd.IsDBNull(2) ? "" : Convert.ToString(rd.GetValue(2)) ?? ""));
            }
        }

        var vistos = new HashSet<decimal>();
        foreach (var fila in filas)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            if (!vistos.Add(fila.Cuil))
            {
                continue;
            }

            r.Leidos++;
            var tit = await Db.TitularOrdenCeroAsync(cn, fila.Cuil, ctx.CancellationToken).ConfigureAwait(false);
            if (tit is null || !ReglasAfiliadosConArt.EntraAlUniverso(tit.NSituacionRevista))
            {
                r.Omitidos++;
                continue;
            }

            var primarioComun = await PrimarioNoEspecialAsync(cn, fila.Cuil, ctx.CancellationToken).ConfigureAwait(false);
            if (ReglasAfiliadosConArt.RequiereConfirmacion(tit.NSituacionRevista, primarioComun)
                && !ctx.AplicarSr1ConPrimario)
            {
                r.Omitidos++;
                r.Info("CUIL " + fila.Cuil.ToString("0") + " SR 1 con primario común: no se aplica (equivalente al No de Clarion). Período ART " + fila.Periodo + ".");
                continue;
            }

            r.Info("CUIL " + fila.Cuil.ToString("0") + ": último período ART " + fila.Periodo
                + ". Pasa de " + tit.NSituacionRevista + " a 20.");
            r.Caso(fila.Cuil, "Situación titular", tit.NSituacionRevista, Sr.SinAportes,
                "Último período ART " + fila.Periodo + " (CUIT " + fila.Cuit.ToString("0") + ")");
            await Db.PonerSituacionTitularAsync(cn, fila.Cuil, Sr.SinAportes, ctx.Hoy, false, null, false, ctx.Simular, ctx.CancellationToken).ConfigureAwait(false);
            r.Modificados++;

            var fams = await Db.FamiliaresAsync(cn, fila.Cuil, ctx.CancellationToken).ConfigureAwait(false);
            foreach (var fam in fams.Where(f => ReglasAfiliadosConArt.TocarFamiliar(f.NSituacionRevista)))
            {
                r.Familiares++;
            }

            if (!ctx.Simular)
            {
                await Db.PropagarFamiliaresAsync(
                    cn, fila.Cuil, Sr.SinAportes, ctx.Hoy, false, false,
                    AfiliacionesDb.FamiliaresModificables,
                    false, ctx.CancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<bool> PrimarioNoEspecialAsync(System.Data.Odbc.OdbcConnection cn, decimal cuil, CancellationToken ct)
    {
        const string sql = """
            SELECT nCuit FROM TitularPadron
            WHERE  nCuil = ? AND sPrimario = '1'
              AND  nCuit NOT IN (99000000058, 99000000034, 33637617449, 99000000082, 99000000098)
            """;
        await using var cmd = Db.Cmd(cn, sql);
        AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
        var o = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return o is not null && o is not DBNull;
    }
}
