using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

public sealed class Proceso009Adherentes : ProcesoBase
{
    public Proceso009Adherentes(AfiliacionesDb db, ILogger<Proceso009Adherentes> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("009");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        var corteTxt = ctx.PeriodoCorte ?? Periodo.De(ctx.Hoy).Aaaamm;
        var corte = Periodo.Parsear(corteTxt) ?? Periodo.De(ctx.Hoy);
        r.Info("Fecha de corte (AAAAMM): " + corte.Aaaamm + ". Replica Clarion: un pago posterior al corte deja en 19.");

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        await using var web = Db.AbrirWeb();
        await web.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        var dias17 = await Db.DiasGraciaAsync(cn, Sr.AdherenteDeudaLeve, ctx.CancellationToken).ConfigureAwait(false);

        const string sql = """
            SELECT nCuil, nCuit, nSucursal, nClase, sPrimario, sUltAporte, dFechaIngreso
            FROM   TitularPadron
            WHERE  nCuit = ? AND sPrimario = '1'
            ORDER BY nCuil
            """;
        await using var cmd = Db.Cmd(cn, sql);
        AfiliacionesDb.AddDec(cmd, "@cuit", CuitsEspeciales.Adherentes);
        await using var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false);
        var filas = new List<PadronFila>();
        while (await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false))
        {
            filas.Add(new PadronFila
            {
                NCuil = rd.GetDecimal(0),
                NCuit = rd.GetDecimal(1),
                SUltAporte = rd.IsDBNull(5) ? null : Convert.ToString(rd.GetValue(5)),
                DFechaIngreso = rd.IsDBNull(6) ? null : rd.GetDateTime(6)
            });
        }

        await rd.CloseAsync().ConfigureAwait(false);

        foreach (var fila in filas)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            r.Leidos++;
            if (await Db.EsIntocableAportesAsync(cn, fila.NCuil, false, ctx.CancellationToken).ConfigureAwait(false))
            {
                r.Omitidos++;
                continue;
            }

            var titular = await Db.TitularOrdenCeroAsync(cn, fila.NCuil, ctx.CancellationToken).ConfigureAwait(false);
            if (titular is null || NoModificable(titular, r))
            {
                r.Omitidos++;
                continue;
            }

            var cuotas = await LeerCuotasAsync(web, fila.NCuil, ctx.CancellationToken).ConfigureAwait(false);
            var alta = fila.DFechaIngreso is { } fi ? Periodo.De(fi) : corte;
            var recuento = ReglasAdherentes.Contar(alta, corte, cuotas);
            var destino = ReglasAdherentes.SituacionDestino(titular.NSituacionRevista, recuento, out var poneTope);
            DateTime? tope = poneTope ? ctx.Hoy.Date.AddDays(dias17) : null;

            r.Info("CUIL " + fila.NCuil.ToString("0") + ": " + recuento.CuotasPagas + " cuotas en ventana, "
                + recuento.Impagas + " impagas (último historial " + (recuento.UltPagoHistorial ?? "-")
                + "). Pasa de " + titular.NSituacionRevista + " a " + destino + ".");
            r.Caso(fila.NCuil, "Situación titular", titular.NSituacionRevista, destino,
                recuento.CuotasPagas + " cuotas en ventana, " + recuento.Impagas + " impagas (último pago " + (recuento.UltPagoHistorial ?? "-") + ")");

            await Db.PonerSituacionTitularAsync(cn, fila.NCuil, destino, ctx.Hoy, true, tope, false, ctx.Simular, ctx.CancellationToken).ConfigureAwait(false);
            r.Modificados++;

            var fams = await Db.FamiliaresAsync(cn, fila.NCuil, ctx.CancellationToken).ConfigureAwait(false);
            foreach (var fam in fams.Where(f => ReglasAdherentes.TocarFamiliar(f.NSituacionRevista)))
            {
                r.Familiares++;
            }

            if (!ctx.Simular)
            {
                await Db.PropagarFamiliaresAsync(
                    cn, fila.NCuil, destino, ctx.Hoy, true, false,
                    AfiliacionesDb.FamiliaresModificables,
                    false, ctx.CancellationToken).ConfigureAwait(false);
            }

            if (!ctx.Simular && recuento.UltPagoHistorial is not null)
            {
                const string upd = "UPDATE TitularPadron SET sUltAporte = ?, dFUM = ?, lTransmision = 1, sCodSistProceso = ? WHERE nCuil = ? AND nCuit = ? AND sPrimario = '1'";
                await using var u = Db.Cmd(cn, upd);
                AfiliacionesDb.AddStr(u, "@p", recuento.UltPagoHistorial);
                AfiliacionesDb.AddDate(u, "@f", ctx.Hoy.Date);
                AfiliacionesDb.AddStr(u, "@c", Db.Opt.CodSistProceso);
                AfiliacionesDb.AddDec(u, "@cuil", fila.NCuil);
                AfiliacionesDb.AddDec(u, "@cuit", CuitsEspeciales.Adherentes);
                await u.ExecuteNonQueryAsync(ctx.CancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<List<Periodo>> LeerCuotasAsync(System.Data.Odbc.OdbcConnection web, decimal cuil, CancellationToken ct)
    {
        var tabla = Db.Opt.Tablas.PagosAdherentes;
        var sql = "SELECT PeriodoCuota FROM " + tabla + " WHERE Cuil = ? ORDER BY PeriodoCuota";
        await using var cmd = Db.Cmd(web, sql);
        AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
        var list = new List<Periodo>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            var p = Periodo.Parsear(rd.IsDBNull(0) ? null : Convert.ToString(rd.GetValue(0)));
            if (p is not null)
            {
                list.Add(p.Value);
            }
        }

        return list;
    }
}
