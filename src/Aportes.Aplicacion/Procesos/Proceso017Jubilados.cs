using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

public sealed class Proceso017Jubilados : ProcesoBase
{
    public Proceso017Jubilados(AfiliacionesDb db, ILogger<Proceso017Jubilados> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("017");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        if (ctx.Jubilados is not { } archivos)
        {
            r.Errores++;
            r.Info("Faltan el período y el txt de cápitas. No se procesa.");
            return;
        }

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        await using var web = Db.AbrirWeb();
        await web.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);

        var periodo = archivos.Periodo;
        r.Info("Período de la cápita: " + periodo + ". sUltAporte: siempre el período de la cápita (decisión del 22/12/2026).");

        // Paso 1: carga de cápitas (Clarion Jubilados.exe, jubilados002.clw).
        var filiales = await FilialPorCuilAsync(cn, ctx.CancellationToken).ConfigureAwait(false);
        var capitas = LectorJubilados.LeerCapitas(archivos.Capitas, filiales);
        r.Lineas.AddRange(capitas.Avisos);
        if (capitas.Filas.Count == 0)
        {
            r.Errores++;
            r.Info("El txt de cápitas no trae ningún renglón válido. No se procesa.");
            return;
        }

        // Paso 2: carga de judicializados (jubilados009.clw), solo si ANSES mandó el archivo. Si no, quedan
        // los judicializados del período que ya están en la tabla, como en el Clarion.
        List<FilaJubilado> judicializados;
        if (archivos.Judicializados is { } txtJudicializados)
        {
            var lectura = LectorJubilados.LeerJudicializados(txtJudicializados, periodo, filiales);
            r.Lineas.AddRange(lectura.Avisos);
            if (lectura.Filas.Count == 0)
            {
                r.Errores++;
                r.Info("El txt de judicializados no trae ningún renglón válido. No se procesa.");
                return;
            }

            judicializados = lectura.Filas;
        }
        else
        {
            judicializados = await JudicializadosCargadosAsync(web, periodo, ctx.CancellationToken).ConfigureAwait(false);
            r.Info("Sin txt de judicializados: se toman los " + judicializados.Count + " judicializados del período que ya están en "
                + Db.Opt.Tablas.Jubilados + ".");
            if (judicializados.Count == 0)
            {
                r.Info("ATENCIÓN: no hay judicializados cargados para el período. Los judicializados con vínculo principal de jubilados quedarían en 20.");
            }
        }

        if (ctx.Simular)
        {
            r.Info("Simulación: no se graba en " + Db.Opt.Tablas.Jubilados + ". Cápitas: " + capitas.Filas.Count
                + " renglones; judicializados: " + judicializados.Count + ".");
        }
        else
        {
            await GrabarCargaAsync(web, periodo, capitas.Filas, archivos.Judicializados is null ? null : judicializados, ctx.CancellationToken)
                .ConfigureAwait(false);
            r.Info("Grabado en " + Db.Opt.Tablas.Jubilados + ": " + capitas.Filas.Count + " renglones de cápitas"
                + (archivos.Judicializados is null ? "" : " y " + judicializados.Count + " de judicializados") + ".");
        }

        // Paso 3: los dos listados por filial (PDF), con todo el período: cápitas y judicializados.
        var filas = capitas.Filas.Concat(judicializados).ToList();
        r.Jubilados = new ListadoJubilados
        {
            Periodo = periodo,
            Filas = filas,
            DescripcionFilial = await DescripcionFilialAsync(cn, ctx.CancellationToken).ConfigureAwait(false)
        };

        // Paso 4: aportes017 sobre la carga del período.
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

            r.Info("CUIL " + cuil.ToString("0") + ": vínculo principal de jubilados y no está en el archivo. Pasa de " + tit.NSituacionRevista + " a 20.");
            r.Caso(cuil, "Situación titular", tit.NSituacionRevista, Sr.SinAportes, "Vínculo principal de jubilados y no está en el archivo");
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
                r.Info("CUIL " + cuil.ToString("0") + ": en el archivo, no encontrado en Titular.");
                continue;
            }

            if (NoModificable(tit, r))
            {
                r.Omitidos++;
                continue;
            }

            var destino = ReglasJubilados.DestinoEstaEnArchivo(capita);
            r.Info("CUIL " + cuil.ToString("0") + ": en archivo, cápita=" + capita + ". Pasa de " + tit.NSituacionRevista + " a " + destino + ".");
            r.Caso(cuil, "Situación titular", tit.NSituacionRevista, destino, capita ? "En el archivo, con cápita" : "En el archivo, sin cápita");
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
        string? ult = null;
        var existe = false;
        await using (var rd = await cmd.ExecuteReaderAsync(ctx.CancellationToken).ConfigureAwait(false))
        {
            if (await rd.ReadAsync(ctx.CancellationToken).ConfigureAwait(false))
            {
                existe = true;
                ult = rd.IsDBNull(0) ? null : Convert.ToString(rd.GetValue(0));
            }
        }

        // Siempre el período de la cápita (C3, 22/12/2026). El Clarion ponía el mes de hoy al crear.
        var valor = periodo;
        if (ctx.Simular)
        {
            return;
        }

        if (existe)
        {
            if (string.Equals(ult?.Trim(), valor, StringComparison.Ordinal))
            {
                return;
            }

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

    /// <summary>Judicializados del período ya cargados en la tabla (Judicial = 'S').</summary>
    private async Task<List<FilaJubilado>> JudicializadosCargadosAsync(System.Data.Odbc.OdbcConnection web, string periodo, CancellationToken ct)
    {
        var sql = "SELECT nBeneficio, nParentesco, nNroDocumento, dFechaNacimiento, sApellidoNombre, nCuil, nCapita, nFilial, nEdad FROM "
            + Db.Opt.Tablas.Jubilados + " WHERE sPeriodo = ? AND Judicial = 'S'";
        await using var cmd = Db.Cmd(web, sql);
        AfiliacionesDb.AddStr(cmd, "@p", periodo);
        var filas = new List<FilaJubilado>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            filas.Add(new FilaJubilado(
                Beneficio: Convert.ToDecimal(rd.GetValue(0)),
                Parentesco: Convert.ToInt32(rd.GetValue(1)),
                NroDocumento: Convert.ToDecimal(rd.GetValue(2)),
                FechaNacimiento: rd.IsDBNull(3) ? null : rd.GetDateTime(3),
                ApellidoNombre: Convert.ToString(rd.GetValue(4))!.TrimEnd(),
                // nCuil admite null; como el Clarion, se lee 0 y sale como "no encontrado en Titular".
                Cuil: rd.IsDBNull(5) ? 0m : Convert.ToDecimal(rd.GetValue(5)),
                Capita: rd.IsDBNull(6) ? 0m : Convert.ToDecimal(rd.GetValue(6)),
                Filial: rd.IsDBNull(7) ? 0 : Convert.ToInt32(rd.GetValue(7)),
                Judicial: true,
                Edad: rd.IsDBNull(8) ? null : Convert.ToInt32(rd.GetValue(8))));
        }

        return filas;
    }

    /// <summary>
    /// Graba la carga como el Clarion: borra el período y vuelve a insertar. Cápitas borra lo que no es
    /// judicial; judicializados (si vino el txt) borra lo 'S'. Todo en una transacción.
    /// El Clarion nuevo grababa Judicial = '' y borraba solo IS NULL, así que al recargar un período no
    /// borraba lo anterior: acá se borran los dos (NULL y '') y se graba NULL.
    /// </summary>
    private async Task GrabarCargaAsync(
        System.Data.Odbc.OdbcConnection web, string periodo, List<FilaJubilado> capitas, List<FilaJubilado>? judicializados, CancellationToken ct)
    {
        var tabla = Db.Opt.Tablas.Jubilados;
        await using var tx = web.BeginTransaction();

        await BorrarAsync("DELETE FROM " + tabla + " WHERE sPeriodo = ? AND ISNULL(Judicial, '') <> 'S'").ConfigureAwait(false);
        foreach (var f in capitas)
        {
            await InsertarAsync(f, null).ConfigureAwait(false);
        }

        if (judicializados is not null)
        {
            await BorrarAsync("DELETE FROM " + tabla + " WHERE sPeriodo = ? AND Judicial = 'S'").ConfigureAwait(false);
            foreach (var f in judicializados)
            {
                await InsertarAsync(f, "S").ConfigureAwait(false);
            }
        }

        await tx.CommitAsync(ct).ConfigureAwait(false);

        async Task BorrarAsync(string sql)
        {
            await using var cmd = Db.Cmd(web, sql);
            cmd.Transaction = tx;
            AfiliacionesDb.AddStr(cmd, "@p", periodo);
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        async Task InsertarAsync(FilaJubilado f, string? judicial)
        {
            var sql = "INSERT INTO " + tabla + " (nBeneficio, nParentesco, nNroDocumento, dFechaNacimiento, sApellidoNombre, nCuil, "
                + "sMarcaSN, nEdad, nCapita, nFilial, sPeriodo, Judicial) VALUES (?, ?, ?, ?, ?, ?, ' ', ?, ?, ?, ?, ?)";
            await using var cmd = Db.Cmd(web, sql);
            cmd.Transaction = tx;
            cmd.Parameters.Add(new System.Data.Odbc.OdbcParameter("@ben", System.Data.Odbc.OdbcType.Decimal) { Value = f.Beneficio, Precision = 14, Scale = 0 });
            AfiliacionesDb.AddInt(cmd, "@par", f.Parentesco);
            AfiliacionesDb.AddInt(cmd, "@doc", (int)f.NroDocumento);
            AfiliacionesDb.AddDate(cmd, "@nac", f.FechaNacimiento);
            AfiliacionesDb.AddStr(cmd, "@nom", f.ApellidoNombre.Length > 30 ? f.ApellidoNombre[..30] : f.ApellidoNombre);
            AfiliacionesDb.AddDec(cmd, "@cuil", f.Cuil);
            cmd.Parameters.Add(new System.Data.Odbc.OdbcParameter("@edad", System.Data.Odbc.OdbcType.Int) { Value = (object?)f.Edad ?? DBNull.Value });
            cmd.Parameters.Add(new System.Data.Odbc.OdbcParameter("@cap", System.Data.Odbc.OdbcType.Decimal) { Value = f.Capita, Precision = 10, Scale = 3 });
            AfiliacionesDb.AddInt(cmd, "@fil", f.Filial);
            AfiliacionesDb.AddStr(cmd, "@per", periodo);
            AfiliacionesDb.AddStr(cmd, "@jud", judicial);
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Vínculo principal con jubilados: es el universo de la primera pasada y da la filial de la carga
    /// (nFilial * 100 + nCentro, como el Clarion; nulo se lee 0). Con dos sucursales primarias, la primera.
    /// </summary>
    private async Task<Dictionary<decimal, int>> FilialPorCuilAsync(System.Data.Odbc.OdbcConnection cn, CancellationToken ct)
    {
        const string sql = "SELECT nCuil, nFilial, nCentro FROM TitularPadron WHERE nCuit = ? AND sPrimario = '1' ORDER BY nCuil, nSucursal";
        await using var cmd = Db.Cmd(cn, sql);
        AfiliacionesDb.AddDec(cmd, "@cuit", CuitsEspeciales.Jubilados);
        var filiales = new Dictionary<decimal, int>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            var filial = rd.IsDBNull(1) ? 0 : Convert.ToInt32(rd.GetValue(1));
            var centro = rd.IsDBNull(2) ? 0 : Convert.ToInt32(rd.GetValue(2));
            filiales.TryAdd(rd.GetDecimal(0), filial * 100 + centro);
        }

        return filiales;
    }

    /// <summary>Descripción por número de filial, centro 0: la que muestran los listados del Clarion.</summary>
    private async Task<Dictionary<int, string>> DescripcionFilialAsync(System.Data.Odbc.OdbcConnection cn, CancellationToken ct)
    {
        await using var cmd = Db.Cmd(cn, "SELECT nFilial, sDescFilial FROM Filial WHERE nCentro = 0");
        var descripciones = new Dictionary<int, string>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            descripciones.TryAdd(Convert.ToInt32(rd.GetValue(0)), rd.IsDBNull(1) ? "" : Convert.ToString(rd.GetValue(1))!.Trim());
        }

        return descripciones;
    }
}
