using System.Data.Odbc;
using Aportes.Datos;
using Aportes.Dominio;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

/// <summary>
/// Lo común de los pasos de jubilados (017C, 017J, 017 y 017L), separados como en el Clarion
/// (pedido de Aldo, 23/12/2026): las cargas graban en la tabla Jubilados de WebDB; la actualización
/// y los listados leen de ahí el período que se indica.
/// </summary>
public abstract class ProcesoJubiladosBase : ProcesoBase
{
    protected ProcesoJubiladosBase(AfiliacionesDb db, ILogger logger) : base(db, logger) { }

    /// <summary>Período AAAAMM de la pantalla, o null (con el error en el registro) si falta.</summary>
    protected static string? Periodo(ResultadoProceso r, ContextoEjecucion ctx)
    {
        if (ctx.Jubilados?.Periodo is { Length: 6 } periodo)
        {
            r.Info("Período: " + periodo + ".");
            return periodo;
        }

        r.Errores++;
        r.Info("Falta el período (AAAAMM). No se procesa.");
        return null;
    }

    /// <summary>
    /// Vínculo principal con jubilados: es el universo de la primera pasada y da la filial de la carga
    /// (nFilial * 100 + nCentro, como el Clarion; nulo se lee 0). Con dos sucursales primarias, la primera.
    /// </summary>
    protected async Task<Dictionary<decimal, int>> FilialPorCuilAsync(OdbcConnection cn, CancellationToken ct)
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
    protected async Task<Dictionary<int, string>> DescripcionFilialAsync(OdbcConnection cn, CancellationToken ct)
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

    /// <summary>
    /// Todo lo cargado en la tabla para el período (cápitas y judicializados), como lo leen el aportes017
    /// y los listados del Clarion. Primero las cápitas y después los judicializados; nulos se leen 0.
    /// </summary>
    protected async Task<List<FilaJubilado>> LeerCargaAsync(OdbcConnection web, string periodo, CancellationToken ct)
    {
        var sql = "SELECT nBeneficio, nParentesco, nNroDocumento, dFechaNacimiento, sApellidoNombre, nCuil, nCapita, nFilial, nEdad, Judicial FROM "
            + Db.Opt.Tablas.Jubilados + " WHERE sPeriodo = ? "
            + "ORDER BY CASE WHEN Judicial = 'S' THEN 1 ELSE 0 END, nFilial, nCuil, nParentesco";
        await using var cmd = Db.Cmd(web, sql);
        AfiliacionesDb.AddStr(cmd, "@p", periodo);
        var filas = new List<FilaJubilado>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            filas.Add(new FilaJubilado(
                Beneficio: rd.IsDBNull(0) ? 0m : Convert.ToDecimal(rd.GetValue(0)),
                Parentesco: rd.IsDBNull(1) ? 0 : Convert.ToInt32(rd.GetValue(1)),
                NroDocumento: rd.IsDBNull(2) ? 0m : Convert.ToDecimal(rd.GetValue(2)),
                FechaNacimiento: rd.IsDBNull(3) ? null : rd.GetDateTime(3),
                ApellidoNombre: rd.IsDBNull(4) ? "" : Convert.ToString(rd.GetValue(4))!.TrimEnd(),
                // nCuil admite null; como el Clarion, se lee 0 y sale como "no encontrado en Titular".
                Cuil: rd.IsDBNull(5) ? 0m : Convert.ToDecimal(rd.GetValue(5)),
                Capita: rd.IsDBNull(6) ? 0m : Convert.ToDecimal(rd.GetValue(6)),
                Filial: rd.IsDBNull(7) ? 0 : Convert.ToInt32(rd.GetValue(7)),
                Judicial: !rd.IsDBNull(9) && string.Equals(Convert.ToString(rd.GetValue(9))?.Trim(), "S", StringComparison.Ordinal),
                Edad: rd.IsDBNull(8) ? null : Convert.ToInt32(rd.GetValue(8))));
        }

        return filas;
    }

    /// <summary>
    /// Graba una carga como el Clarion: borra la del período y vuelve a insertar, en una transacción.
    /// Cápitas borra lo que no es judicial; judicializados borra lo 'S'. El Clarion nuevo grababa
    /// Judicial = '' en cápitas y borraba solo IS NULL, así que al recargar no borraba lo anterior:
    /// acá se borran los dos (NULL y '') y se graba NULL.
    /// </summary>
    protected async Task GrabarCargaAsync(OdbcConnection web, string periodo, List<FilaJubilado> filas, bool judicializados, CancellationToken ct)
    {
        var tabla = Db.Opt.Tablas.Jubilados;
        var judicial = judicializados ? "S" : null;
        await using var tx = web.BeginTransaction();

        await using (var borrar = Db.Cmd(web, "DELETE FROM " + tabla + " WHERE sPeriodo = ? AND "
            + (judicializados ? "Judicial = 'S'" : "ISNULL(Judicial, '') <> 'S'")))
        {
            borrar.Transaction = tx;
            AfiliacionesDb.AddStr(borrar, "@p", periodo);
            await borrar.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        var sql = "INSERT INTO " + tabla + " (nBeneficio, nParentesco, nNroDocumento, dFechaNacimiento, sApellidoNombre, nCuil, "
            + "sMarcaSN, nEdad, nCapita, nFilial, sPeriodo, Judicial) VALUES (?, ?, ?, ?, ?, ?, ' ', ?, ?, ?, ?, ?)";
        foreach (var f in filas)
        {
            await using var cmd = Db.Cmd(web, sql);
            cmd.Transaction = tx;
            cmd.Parameters.Add(new OdbcParameter("@ben", OdbcType.Decimal) { Value = f.Beneficio, Precision = 14, Scale = 0 });
            AfiliacionesDb.AddInt(cmd, "@par", f.Parentesco);
            AfiliacionesDb.AddInt(cmd, "@doc", (int)f.NroDocumento);
            AfiliacionesDb.AddDate(cmd, "@nac", f.FechaNacimiento);
            AfiliacionesDb.AddStr(cmd, "@nom", f.ApellidoNombre.Length > 30 ? f.ApellidoNombre[..30] : f.ApellidoNombre);
            AfiliacionesDb.AddDec(cmd, "@cuil", f.Cuil);
            cmd.Parameters.Add(new OdbcParameter("@edad", OdbcType.Int) { Value = (object?)f.Edad ?? DBNull.Value });
            cmd.Parameters.Add(new OdbcParameter("@cap", OdbcType.Decimal) { Value = f.Capita, Precision = 10, Scale = 3 });
            AfiliacionesDb.AddInt(cmd, "@fil", f.Filial);
            AfiliacionesDb.AddStr(cmd, "@per", periodo);
            AfiliacionesDb.AddStr(cmd, "@jud", judicial);
            await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        await tx.CommitAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Lo común de las dos cargas: lee el txt y, si no simula, lo graba.</summary>
    protected async Task CargarAsync(
        ResultadoProceso r, ContextoEjecucion ctx, bool judicializados,
        Func<byte[], string, IReadOnlyDictionary<decimal, int>, LecturaJubilados> leer)
    {
        var nombre = judicializados ? "judicializados" : "cápitas";
        if (Periodo(r, ctx) is not { } periodo)
        {
            return;
        }

        if (ctx.Jubilados?.Txt is not { } txt)
        {
            r.Errores++;
            r.Info("Falta el txt de " + nombre + ". No se procesa.");
            return;
        }

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        var filiales = await FilialPorCuilAsync(cn, ctx.CancellationToken).ConfigureAwait(false);
        var lectura = leer(txt, periodo, filiales);
        r.Lineas.AddRange(lectura.Avisos);
        r.Leidos = lectura.Filas.Count;
        if (lectura.Filas.Count == 0)
        {
            r.Errores++;
            r.Info("El txt de " + nombre + " no trae ningún renglón válido. No se procesa.");
            return;
        }

        var titulares = lectura.Filas.Count(f => f.Parentesco == 0);
        r.Info("Renglones leídos: " + lectura.Filas.Count + " (titulares " + titulares + ", familiares " + (lectura.Filas.Count - titulares)
            + "). Total de cápitas: " + lectura.Filas.Sum(f => f.Capita).ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("es-AR")) + ".");

        if (ctx.Simular)
        {
            r.Info("Simulación: no se graba en " + Db.Opt.Tablas.Jubilados + ". Grabando, reemplazaría las " + nombre + " del período " + periodo + ".");
            return;
        }

        await using var web = Db.AbrirWeb();
        await web.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        await GrabarCargaAsync(web, periodo, lectura.Filas, judicializados, ctx.CancellationToken).ConfigureAwait(false);
        r.Modificados = lectura.Filas.Count;
        r.Info("Grabado en " + Db.Opt.Tablas.Jubilados + ": " + lectura.Filas.Count + " renglones de " + nombre + " del período " + periodo + ".");
    }
}
