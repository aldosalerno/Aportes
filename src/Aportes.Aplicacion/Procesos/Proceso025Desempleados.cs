using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

public sealed class Proceso025Desempleados : ProcesoBase
{
    public Proceso025Desempleados(AfiliacionesDb db, ILogger<Proceso025Desempleados> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("025");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        await using var web = Db.AbrirWeb();
        await web.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);

        var periodo = await MaxPeriodoCapitasAsync(web, ctx.CancellationToken).ConfigureAwait(false);
        r.Info("Período de cápitas (MAX): " + (periodo ?? "(vacío: Clarion no corta, a todos los pasa a 20)") + ". Replica: titular sin cápita, familiar pasa a 20 sin baja.");

        const string sql = "SELECT nCuil FROM TitularPadron WHERE nCuit = ? AND sPrimario = '1' ORDER BY nCuil";
        var cuiles = new List<decimal>();
        await using (var cmd = Db.Cmd(cn, sql))
        {
            AfiliacionesDb.AddDec(cmd, "@cuit", CuitsEspeciales.Desempleados);
            await using var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false);
            while (await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false))
            {
                cuiles.Add(rd.GetDecimal(0));
            }
        }

        foreach (var cuil in cuiles)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            r.Leidos++;
            var tit = await Db.TitularOrdenCeroAsync(cn, cuil, ctx.CancellationToken).ConfigureAwait(false);
            if (tit is null)
            {
                r.Errores++;
                r.Info("CUIL " + cuil.ToString("0") + ": no hay titular (Clarion dice que no debería ocurrir y sigue).");
                continue;
            }

            if (NoModificable(tit, r))
            {
                r.Omitidos++;
                continue;
            }

            var titularCapita = periodo is not null && await HayCapitaCuilAsync(web, cuil, periodo, ctx.CancellationToken).ConfigureAwait(false);
            var destino = ReglasDesempleados.DestinoTitular(titularCapita);
            r.Info("CUIL " + cuil.ToString("0") + ": cápita titular=" + titularCapita + ". Pasa de " + tit.NSituacionRevista + " a " + destino + ".");
            r.Caso(cuil, "Situación titular", tit.NSituacionRevista, destino, titularCapita ? "Titular con cápita" : "Titular sin cápita");

            await Db.PonerSituacionTitularAsync(
                cn, cuil, destino, ctx.Hoy,
                estampar: !titularCapita,
                fechaTope: null,
                borrarTope: titularCapita,
                ctx.Simular,
                ctx.CancellationToken).ConfigureAwait(false);
            r.Modificados++;

            var fams = await Db.FamiliaresAsync(cn, cuil, ctx.CancellationToken).ConfigureAwait(false);
            foreach (var fam in fams.Where(f => ReglasDesempleados.TocarFamiliar(f.NSituacionRevista)))
            {
                var famCapita = false;
                if (titularCapita && periodo is not null)
                {
                    famCapita = await HayCapitaCuilAsync(web, fam.NCuil, periodo, ctx.CancellationToken).ConfigureAwait(false)
                        || await HayCapitaDocAsync(web, fam.NTipoDoc, fam.NNroDoc, ctx.CancellationToken).ConfigureAwait(false);
                }

                if (ReglasDesempleados.DarDeBajaFamiliar(titularCapita, famCapita))
                {
                    r.Familiares++;
                    r.Info("  Familiar orden " + fam.NOrden + ": sin cápita, se da de baja (motivo 11).");
                    r.Caso(cuil, "Familiar orden " + fam.NOrden, fam.NSituacionRevista, "Baja (motivo 11)", "Titular con cápita y familiar sin cápita");
                    if (!ctx.Simular)
                    {
                        await BajaFamiliarAsync(cn, fam, ctx).ConfigureAwait(false);
                    }
                }
                else
                {
                    r.Familiares++;
                    if (!ctx.Simular)
                    {
                        const string upd = "UPDATE Familiar SET nSituacionRevista = ?, dFUM = ?, lTransmision = 1 WHERE nCuil = ? AND nOrden = ? AND " + AfiliacionesDb.FamiliaresModificables;
                        await using var u = Db.Cmd(cn, upd);
                        AfiliacionesDb.AddInt(u, "@sr", destino);
                        AfiliacionesDb.AddDate(u, "@f", ctx.Hoy.Date);
                        AfiliacionesDb.AddDec(u, "@cuil", fam.NCuil);
                        AfiliacionesDb.AddInt(u, "@ord", fam.NOrden);
                        await u.ExecuteNonQueryAsync(ctx.CancellationToken).ConfigureAwait(false);
                    }
                }
            }
        }
    }

    private async Task BajaFamiliarAsync(System.Data.Odbc.OdbcConnection cn, FamiliarFila fam, ContextoEjecucion ctx)
    {
        try
        {
            // BajaFamiliar(@Cuil, @Orden, @CodBaja, @FechaBajaStr, @Login, @SistProceso). La fecha la convierte con estilo 103 (dd/MM/yyyy).
            await using var sp = Db.Cmd(cn, "EXEC BajaFamiliar ?, ?, ?, ?, ?, ?");
            AfiliacionesDb.AddDec(sp, "@cuil", fam.NCuil);
            AfiliacionesDb.AddInt(sp, "@ord", fam.NOrden);
            AfiliacionesDb.AddInt(sp, "@mot", CodigosProceso.MotivoBajaDesempleado);
            AfiliacionesDb.AddStr(sp, "@fecha", ctx.Hoy.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture));
            AfiliacionesDb.AddStr(sp, "@usr", CodigosProceso.UsuarioBajaDesempleados);
            AfiliacionesDb.AddStr(sp, "@sist", Db.Opt.CodSistProceso);
            await sp.ExecuteNonQueryAsync(ctx.CancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.LogWarning(ex, "BajaFamiliar no disponible; se anota BajasDesempleados.");
        }

        try
        {
            const string ins = "INSERT INTO BajasDesempleados (nCuil, nOrden, nTipoDoc, nNroDoc, dFechaBaja) VALUES (?, ?, ?, ?, ?)";
            await using var i = Db.Cmd(cn, ins);
            AfiliacionesDb.AddDec(i, "@cuil", fam.NCuil);
            AfiliacionesDb.AddInt(i, "@ord", fam.NOrden);
            AfiliacionesDb.AddInt(i, "@td", fam.NTipoDoc);
            AfiliacionesDb.AddDec(i, "@nd", fam.NNroDoc);
            AfiliacionesDb.AddDate(i, "@f", ctx.Hoy.Date);
            await i.ExecuteNonQueryAsync(ctx.CancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.LogWarning(ex, "No se pudo insertar BajasDesempleados.");
        }
    }

    private async Task<string?> MaxPeriodoCapitasAsync(System.Data.Odbc.OdbcConnection web, CancellationToken ct)
    {
        await using var cmd = Db.Cmd(web, "SELECT MAX(Periodo) FROM " + Db.Opt.Tablas.Capitas);
        var o = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return o is null or DBNull ? null : Convert.ToString(o)?.Trim();
    }

    private async Task<bool> HayCapitaCuilAsync(System.Data.Odbc.OdbcConnection web, decimal cuil, string periodo, CancellationToken ct)
    {
        var sql = "SELECT 1 FROM " + Db.Opt.Tablas.Capitas + " WHERE CUIL = ? AND Periodo = ?";
        await using var cmd = Db.Cmd(web, sql);
        AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
        AfiliacionesDb.AddStr(cmd, "@p", periodo);
        var o = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return o is not null && o is not DBNull;
    }

    private async Task<bool> HayCapitaDocAsync(System.Data.Odbc.OdbcConnection web, int tipoDoc, decimal nroDoc, CancellationToken ct)
    {
        // Réplica: segundo intento por documento, cualquier período.
        var sql = "SELECT 1 FROM " + Db.Opt.Tablas.Capitas + " WHERE DocumentoID = ? AND NroDocumento = ?";
        await using var cmd = Db.Cmd(web, sql);
        AfiliacionesDb.AddInt(cmd, "@t", tipoDoc);
        AfiliacionesDb.AddDec(cmd, "@n", nroDoc);
        try
        {
            var o = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
            return o is not null && o is not DBNull;
        }
        catch
        {
            return false;
        }
    }
}
