using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

public sealed class Proceso017Jubilados : ProcesoJubiladosBase
{
    public Proceso017Jubilados(AfiliacionesDb db, ILogger<Proceso017Jubilados> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("017");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        // Como el aportes017 del Clarion: trabaja con lo cargado en la tabla Jubilados (las dos cargas son
        // pasos aparte). Diferencia pedida (23/12/2026): el período se indica en pantalla; el Clarion
        // tomaba MAX(sPeriodo).
        if (Periodo(r, ctx) is not { } periodo)
        {
            return;
        }

        r.Info("sUltAporte: siempre el período (decisión del 22/12/2026).");

        await using var web = Db.AbrirWeb();
        await web.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        var filas = await LeerCargaAsync(web, periodo, ctx.CancellationToken).ConfigureAwait(false);
        var judiciales = filas.Count(f => f.Judicial);
        if (filas.Count == judiciales)
        {
            r.Errores++;
            r.Info("No hay cápitas cargadas en " + Db.Opt.Tablas.Jubilados + " para el período " + periodo + ". No se procesa.");
            return;
        }

        r.Info("Cargado para el período: " + (filas.Count - judiciales) + " renglones de cápitas y " + judiciales + " de judicializados.");
        if (judiciales == 0)
        {
            r.Info("ATENCIÓN: no hay judicializados cargados para el período. Los judicializados con vínculo principal de jubilados que no estén en cápitas quedarían en 20.");
        }

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        var filiales = await FilialPorCuilAsync(cn, ctx.CancellationToken).ConfigureAwait(false);

        // Primera pasada: vínculo principal de jubilados que no está en la carga. Segunda: cada titular cargado.
        var titulares = ReglasJubilados.TitularesDelArchivo(filas);
        var enArchivo = titulares.Select(t => t.Cuil).ToHashSet();

        foreach (var cuil in filiales.Keys)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            r.Leidos++;
            if (enArchivo.Contains(cuil))
            {
                continue;
            }

            var tit = await Db.TitularOrdenCeroAsync(cn, cuil, ctx.CancellationToken).ConfigureAwait(false);
            if (tit is null || NoModificable(tit, r))
            {
                r.Omitidos++;
                continue;
            }

            r.Info("CUIL " + cuil.ToString("0") + ": vínculo principal de jubilados y no está en la carga del período. Pasa de " + tit.NSituacionRevista + " a 20.");
            r.Caso(cuil, "Situación titular", tit.NSituacionRevista, Sr.SinAportes, "Vínculo principal de jubilados y no está en la carga del período");
            await AplicarAsync(cn, cuil, Sr.SinAportes, ctx, r).ConfigureAwait(false);
        }

        foreach (var (cuil, capita) in titulares)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            r.Leidos++;
            var tit = await Db.TitularOrdenCeroAsync(cn, cuil, ctx.CancellationToken).ConfigureAwait(false);
            if (tit is null)
            {
                r.Omitidos++;
                r.Info("CUIL " + cuil.ToString("0") + ": en la carga, no encontrado en Titular.");
                continue;
            }

            if (NoModificable(tit, r))
            {
                r.Omitidos++;
                continue;
            }

            var destino = ReglasJubilados.DestinoEstaEnArchivo(capita);
            r.Info("CUIL " + cuil.ToString("0") + ": en la carga, cápita=" + capita + ". Pasa de " + tit.NSituacionRevista + " a " + destino + ".");
            r.Caso(cuil, "Situación titular", tit.NSituacionRevista, destino, capita ? "En la carga, con cápita" : "En la carga, sin cápita");
            await AplicarAsync(cn, cuil, destino, ctx, r).ConfigureAwait(false);
            await AsegurarVinculoAsync(cn, tit, periodo, ctx).ConfigureAwait(false);
        }
    }

    private async Task AplicarAsync(System.Data.Odbc.OdbcConnection cn, decimal cuil, int sr, ContextoEjecucion ctx, ResultadoProceso r)
    {
        await Db.PonerSituacionTitularAsync(cn, cuil, sr, ctx.Hoy, false, null, false, ctx.Simular, ctx.CancellationToken).ConfigureAwait(false);
        r.Modificados++;
        var fams = await Db.FamiliaresAsync(cn, cuil, ctx.CancellationToken).ConfigureAwait(false);
        r.Familiares += fams.Count(f => ReglasJubilados.TocarFamiliar(f.NSituacionRevista));

        if (!ctx.Simular)
        {
            await Db.PropagarFamiliaresAsync(cn, cuil, sr, ctx.Hoy, false, false, AfiliacionesDb.FamiliaresModificables, false, ctx.CancellationToken).ConfigureAwait(false);
            await EstamparFumAsync(cn, cuil, ctx).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Como el Clarion (aportes017.clw), solo en el 017 (pedido de Aldo, 22/12/2026): al cambiar la SR graba
    /// dFUM en el titular y en los familiares que tocó. Sin las marcas de transmisión del "estampar" general.
    /// </summary>
    private async Task EstamparFumAsync(System.Data.Odbc.OdbcConnection cn, decimal cuil, ContextoEjecucion ctx)
    {
        string[] sqls =
        [
            "UPDATE Titular SET dFUM = ? WHERE nCuil = ? AND nOrden = 0",
            "UPDATE Familiar SET dFUM = ? WHERE nCuil = ? AND " + AfiliacionesDb.FamiliaresModificables
        ];
        foreach (var sql in sqls)
        {
            await using var cmd = Db.Cmd(cn, sql);
            AfiliacionesDb.AddDate(cmd, "@fum", ctx.Hoy.Date);
            AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
            await cmd.ExecuteNonQueryAsync(ctx.CancellationToken).ConfigureAwait(false);
        }
    }

    private async Task AsegurarVinculoAsync(System.Data.Odbc.OdbcConnection cn, TitularFila tit, string periodo, ContextoEjecucion ctx)
    {
        var cuil = tit.NCuil;
        const string sel = "SELECT sUltAporte, sPrimario FROM TitularPadron WHERE nCuil = ? AND nCuit = ?";
        await using var cmd = Db.Cmd(cn, sel);
        AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
        AfiliacionesDb.AddDec(cmd, "@cuit", CuitsEspeciales.Jubilados);
        var existe = false;
        await using (var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false))
        {
            existe = await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false);
        }

        // Siempre el período de la cápita (C3, 22/12/2026). El Clarion ponía el mes de hoy al crear.
        var valor = periodo;
        if (ctx.Simular)
        {
            return;
        }

        if (existe)
        {
            // Como el Clarion: actualiza siempre (también la dFUM), aunque el período ya sea el mismo.
            const string upd = "UPDATE TitularPadron SET sUltAporte = ?, dFUM = ? WHERE nCuil = ? AND nCuit = ?";
            await using var u = Db.Cmd(cn, upd);
            AfiliacionesDb.AddStr(u, "@p", valor);
            AfiliacionesDb.AddDate(u, "@f", ctx.Hoy.Date);
            AfiliacionesDb.AddDec(u, "@cuil", cuil);
            AfiliacionesDb.AddDec(u, "@cuit", CuitsEspeciales.Jubilados);
            await u.ExecuteNonQueryAsync(ctx.CancellationToken).ConfigureAwait(false);
            return;
        }

        var hayOtroPrimario = false;
        await using (var p = Db.Cmd(cn, "SELECT 1 FROM TitularPadron WHERE nCuil = ? AND sPrimario = '1'"))
        {
            AfiliacionesDb.AddDec(p, "@cuil", cuil);
            var oPrim = await p.ExecuteScalarAsync(ctx.CancellationToken).ConfigureAwait(false);
            hayOtroPrimario = oPrim is not null && oPrim is not DBNull;
        }

        const string ins = """
            INSERT INTO TitularPadron (nCuil, nCuit, nSucursal, nFilial, nCentro, nClase, sPrimario, sUltAporte, dFechaIngreso, dFUM, sCodUsuario, sCodSistProceso)
            VALUES (?, ?, 0, 1, 0, 5, ?, ?, ?, ?, ?, ?)
            """;
        await using var i = Db.Cmd(cn, ins);
        AfiliacionesDb.AddDec(i, "@cuil", cuil);
        AfiliacionesDb.AddDec(i, "@cuit", CuitsEspeciales.Jubilados);
        AfiliacionesDb.AddStr(i, "@pr", hayOtroPrimario ? "0" : "1");
        AfiliacionesDb.AddStr(i, "@ult", valor);
        // Como el Clarion (aportes017.clw): filial 1, centro 0, clase 5, ingreso = alta en la obra social, FUM = hoy.
        AfiliacionesDb.AddDate(i, "@ing", tit.DFechaAltaOs);
        AfiliacionesDb.AddDate(i, "@fum", ctx.Hoy.Date);
        // Usuario logueado (decisión del 22/12/2026; el Clarion grababa 'luis'). sCodUsuario es de 15.
        var usuario = string.IsNullOrWhiteSpace(ctx.Usuario) ? Db.Opt.CodUsuario : ctx.Usuario.Trim();
        AfiliacionesDb.AddStr(i, "@u", usuario.Length > 15 ? usuario[..15] : usuario);
        AfiliacionesDb.AddStr(i, "@s", Db.Opt.CodSistProceso);
        await i.ExecuteNonQueryAsync(ctx.CancellationToken).ConfigureAwait(false);
    }
}
