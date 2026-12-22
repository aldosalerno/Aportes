using System.Data;
using System.Data.Odbc;
using Aportes.Dominio;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Aportes.Datos;

public sealed class AfiliacionesDb
{
    private readonly IConfiguration _config;
    private readonly AportesOptions _opt;

    public AfiliacionesDb(IConfiguration config, IOptions<AportesOptions> opt)
    {
        _config = config;
        _opt = opt.Value;
    }

    public bool PuedeConectar =>
        !SqlDb.FaltaCredencial(_config.GetConnectionString("AfiliacionesDb"));

    public OdbcConnection AbrirAfiliaciones()
        => SqlDb.CreateConnection(_config.GetConnectionString("AfiliacionesDb")!);

    public OdbcConnection AbrirDgi()
        => SqlDb.CreateConnection(_config.GetConnectionString("DgiDb")!);

    public OdbcConnection AbrirWeb()
        => SqlDb.CreateConnection(_config.GetConnectionString("WebDb")!);

    public async Task ProbarAsync(CancellationToken ct)
    {
        await using var cn = AbrirAfiliaciones();
        await cn.OpenAsync(ct).ConfigureAwait(false);
        await using var cmd = new OdbcCommand("SELECT 1", cn) { CommandTimeout = 15 };
        await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
    }

    public OdbcCommand Cmd(OdbcConnection cn, string sql)
    {
        var cmd = new OdbcCommand(sql, cn) { CommandTimeout = _opt.CommandTimeoutSeconds };
        cmd.CommandType = CommandType.Text;
        return cmd;
    }

    public static void AddDec(OdbcCommand cmd, string name, decimal value)
        => cmd.Parameters.Add(new OdbcParameter(name, OdbcType.Decimal) { Value = value, Precision = 11, Scale = 0 });

    public static void AddInt(OdbcCommand cmd, string name, int value)
        => cmd.Parameters.Add(new OdbcParameter(name, OdbcType.Int) { Value = value });

    public static void AddStr(OdbcCommand cmd, string name, string? value)
        => cmd.Parameters.Add(new OdbcParameter(name, OdbcType.VarChar, 50) { Value = (object?)value ?? DBNull.Value });

    public static void AddDate(OdbcCommand cmd, string name, DateTime? value)
        => cmd.Parameters.Add(new OdbcParameter(name, OdbcType.DateTime) { Value = (object?)value ?? DBNull.Value });

    public async Task<TitularFila?> TitularOrdenCeroAsync(OdbcConnection cn, decimal cuil, CancellationToken ct)
    {
        const string sql = """
            SELECT nCuil, nOrden, nSituacionRevista, dFechaTope, dFechaNacimiento, dFechaAltaOS
            FROM   Titular
            WHERE  nCuil = ? AND nOrden = 0
            """;
        await using var cmd = Cmd(cn, sql);
        AddDec(cmd, "@cuil", cuil);
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (!await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            return null;
        }

        return LeerTitular(rd);
    }

    public static TitularFila LeerTitular(System.Data.Common.DbDataReader rd) => new()
    {
        NCuil = rd.GetDecimal(0),
        NOrden = Convert.ToInt32(rd.GetValue(1)),
        NSituacionRevista = Convert.ToInt32(rd.GetValue(2)),
        DFechaTope = rd.IsDBNull(3) ? null : rd.GetDateTime(3),
        DFechaNacimiento = rd.FieldCount > 4 && !rd.IsDBNull(4) ? rd.GetDateTime(4) : null,
        DFechaAltaOs = rd.FieldCount > 5 && !rd.IsDBNull(5) ? rd.GetDateTime(5) : null
    };

    public async Task<List<FamiliarFila>> FamiliaresAsync(OdbcConnection cn, decimal cuil, CancellationToken ct)
    {
        const string sql = """
            SELECT nCuil, nOrden, nSituacionRevista, nTipoDoc, nNroDoc, dFechaAltaOS
            FROM   Familiar
            WHERE  nCuil = ?
            ORDER BY nOrden
            """;
        await using var cmd = Cmd(cn, sql);
        AddDec(cmd, "@cuil", cuil);
        var list = new List<FamiliarFila>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new FamiliarFila
            {
                NCuil = rd.GetDecimal(0),
                NOrden = Convert.ToInt32(rd.GetValue(1)),
                NSituacionRevista = Convert.ToInt32(rd.GetValue(2)),
                NTipoDoc = rd.IsDBNull(3) ? 0 : Convert.ToInt32(rd.GetValue(3)),
                NNroDoc = rd.IsDBNull(4) ? 0 : Convert.ToDecimal(rd.GetValue(4)),
                DFechaAltaOs = rd.IsDBNull(5) ? null : rd.GetDateTime(5)
            });
        }

        return list;
    }

    public async Task<bool> EsIntocableAportesAsync(OdbcConnection cn, decimal cuil, bool exigeMarcaS, CancellationToken ct)
    {
        var sql = exigeMarcaS
            ? "SELECT 1 FROM Intocables WHERE nCuil = ? AND nOrden = 0 AND sAportes = 'S'"
            : "SELECT 1 FROM Intocables WHERE nCuil = ? AND nOrden = 0";
        await using var cmd = Cmd(cn, sql);
        AddDec(cmd, "@cuil", cuil);
        var o = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return o is not null && o is not DBNull;
    }

    public async Task<HashSet<decimal>> PadronArtAsync(OdbcConnection cn, CancellationToken ct)
    {
        await using var cmd = Cmd(cn, "SELECT nCuit FROM PadronART");
        var set = new HashSet<decimal>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            set.Add(rd.GetDecimal(0));
        }

        return set;
    }

    public async Task<int> PonerSituacionTitularAsync(
        OdbcConnection cn,
        decimal cuil,
        int sr,
        DateTime hoy,
        bool estampar,
        DateTime? fechaTope,
        bool borrarTope,
        bool simular,
        CancellationToken ct)
    {
        if (simular)
        {
            return 1;
        }

        var sets = "nSituacionRevista = ?";
        if (estampar)
        {
            sets += ", dFUM = ?, lTransmision = 1, sAccion = 'M', dFechaTransmision = NULL, sCodSistProceso = ?";
        }

        if (borrarTope)
        {
            sets += ", dFechaTope = NULL";
        }
        else if (fechaTope is not null)
        {
            sets += ", dFechaTope = ?";
        }

        var sql = "UPDATE Titular SET " + sets + " WHERE nCuil = ? AND nOrden = 0";
        await using var cmd = Cmd(cn, sql);
        AddInt(cmd, "@sr", sr);
        if (estampar)
        {
            AddDate(cmd, "@fum", hoy.Date);
            AddStr(cmd, "@proc", _opt.CodSistProceso);
        }

        if (!borrarTope && fechaTope is not null)
        {
            AddDate(cmd, "@tope", fechaTope);
        }

        AddDec(cmd, "@cuil", cuil);
        return await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Filtro de <see cref="PropagarFamiliaresAsync"/> con la regla general: Sr.EsModificable.</summary>
    public const string FamiliaresModificables = "nSituacionRevista < 100 AND nSituacionRevista NOT IN (30, 32, 50, 52)";

    public async Task<int> PropagarFamiliaresAsync(
        OdbcConnection cn,
        decimal cuil,
        int sr,
        DateTime hoy,
        bool estampar,
        bool simular,
        string filtroNotIn,
        bool borrarTope,
        CancellationToken ct)
    {
        if (simular)
        {
            return 0;
        }

        var sets = "nSituacionRevista = ?";
        if (estampar)
        {
            sets += ", dFUM = ?, lTransmision = 1, sAccion = 'M', dFechaTransmision = NULL, sCodSistProceso = ?";
        }

        if (borrarTope)
        {
            sets += ", dFechaTope = NULL";
        }

        var sql = "UPDATE Familiar SET " + sets + " WHERE nCuil = ? AND " + filtroNotIn;
        await using var cmd = Cmd(cn, sql);
        AddInt(cmd, "@sr", sr);
        if (estampar)
        {
            AddDate(cmd, "@fum", hoy.Date);
            AddStr(cmd, "@proc", _opt.CodSistProceso);
        }

        AddDec(cmd, "@cuil", cuil);
        return await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    public async Task<int> DiasGraciaAsync(OdbcConnection cn, int sr, CancellationToken ct)
    {
        await using var cmd = Cmd(cn, "SELECT nDias FROM SituacionRevista WHERE nSituacionRevista = ?");
        AddInt(cmd, "@sr", sr);
        var o = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return o is null or DBNull ? 0 : Convert.ToInt32(o);
    }

    public AportesOptions Opt => _opt;
}
