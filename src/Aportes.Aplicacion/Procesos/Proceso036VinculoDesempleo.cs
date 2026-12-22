using System.Data.Odbc;
using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

/// <summary>
/// Proceso nuevo (decisión del área, 24/11/2026), se corre antes del 025. A quien cobra desempleo
/// (cápita del mes en curso o del anterior) y tiene otro vínculo principal, le carga ANSES como
/// principal en la sucursal de la misma filial; el principal actual pasa a vínculo común. No cambia
/// la situación de revista: la pasa a 1 el 025.
/// </summary>
public sealed class Proceso036VinculoDesempleo : ProcesoBase
{
    public Proceso036VinculoDesempleo(AfiliacionesDb db, ILogger<Proceso036VinculoDesempleo> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("036");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        var (actual, anterior) = ReglasVinculoDesempleo.PeriodosVigentes(ctx.Hoy);
        r.Info("Cápitas de desempleo de " + actual + " o " + anterior + ". No cambia la situación de revista: la pasa a 1 el 025, que se corre después.");

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        await using var web = Db.AbrirWeb();
        await web.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);

        var capitas = await CapitasAsync(web, actual, anterior, ctx.CancellationToken).ConfigureAwait(false);
        var sucursales = await SucursalesAnsesAsync(cn, ctx.CancellationToken).ConfigureAwait(false);

        foreach (var (cuil, periodo) in capitas)
        {
            ctx.CancellationToken.ThrowIfCancellationRequested();
            r.Leidos++;

            var tit = await Db.TitularOrdenCeroAsync(cn, cuil, ctx.CancellationToken).ConfigureAwait(false);
            if (tit is null)
            {
                r.Omitidos++;
                r.Info("CUIL " + cuil.ToString("0") + ": cápita " + periodo + ", no está en Titular.");
                continue;
            }

            if (NoModificable(tit, r))
            {
                r.Omitidos++;
                continue;
            }

            var vinculos = await VinculosAsync(cn, cuil, ctx.CancellationToken).ConfigureAwait(false);
            var principal = vinculos.FirstOrDefault(v => v.Primario);
            if (principal is null)
            {
                r.Omitidos++;
                r.Info("CUIL " + cuil.ToString("0") + ": sin vínculo principal, no hay de dónde tomar la filial. No se carga.");
                r.Caso(cuil, "Vínculo principal", "Sin vínculo principal", "Sin vínculo principal",
                    "Cápita " + periodo + ". No hay de dónde tomar la filial: no se carga ANSES");
                continue;
            }

            if (principal.Cuit == CuitsEspeciales.Desempleados)
            {
                r.Omitidos++;
                continue;
            }

            var actualTxt = "CUIT " + principal.Cuit.ToString("0") + " suc " + principal.Sucursal + " (filial " + principal.Filial + ")";
            var suc = ReglasVinculoDesempleo.Sucursal(sucursales, principal.Filial, principal.Centro);
            if (suc is null)
            {
                r.Omitidos++;
                r.Info("CUIL " + cuil.ToString("0") + ": ANSES no tiene sucursal en la filial " + principal.Filial + ". No se carga.");
                r.Caso(cuil, "Vínculo principal", actualTxt, actualTxt,
                    "Cápita " + periodo + ". ANSES no tiene sucursal en la filial " + principal.Filial + ": no se carga");
                continue;
            }

            var existente = vinculos.FirstOrDefault(v => v.Cuit == CuitsEspeciales.Desempleados && v.Sucursal == suc.Sucursal);
            var otraFilial = vinculos.FirstOrDefault(v => v.Cuit == CuitsEspeciales.Desempleados && v.Sucursal != suc.Sucursal);
            var motivo = "Cápita " + periodo + ". "
                + (existente is not null
                    ? "Ya tenía ANSES de esa filial como vínculo común: se marca principal"
                    : "Se agrega ANSES, clase " + ReglasVinculoDesempleo.ClaseAnses + ", último aporte " + periodo)
                + (otraFilial is not null && existente is null
                    ? ". El ANSES de la filial " + otraFilial.Filial + " (suc " + otraFilial.Sucursal + ") queda como vínculo común"
                    : "")
                + ". El principal actual pasa a vínculo común";

            r.Info("CUIL " + cuil.ToString("0") + ": " + motivo + ".");
            r.Caso(cuil, "Vínculo principal", actualTxt,
                "ANSES suc " + suc.Sucursal + " (filial " + suc.Filial + ")", motivo);
            r.Modificados++;

            if (!ctx.Simular)
            {
                await GrabarAsync(cn, cuil, suc, existente is not null, periodo, ctx).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Titulares (parentesco 0) con cápita vigente; por CUIL, el período más nuevo.</summary>
    private async Task<List<(decimal Cuil, string Periodo)>> CapitasAsync(OdbcConnection web, string actual, string anterior, CancellationToken ct)
    {
        var sql = "SELECT CUIL, MAX(Periodo) FROM " + Db.Opt.Tablas.Capitas
            + " WHERE Periodo IN (?, ?) AND ParentescoId = 0 AND CUIL IS NOT NULL GROUP BY CUIL ORDER BY CUIL";
        await using var cmd = Db.Cmd(web, sql);
        AfiliacionesDb.AddStr(cmd, "@a", actual);
        AfiliacionesDb.AddStr(cmd, "@b", anterior);
        var list = new List<(decimal, string)>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add((rd.GetDecimal(0), Convert.ToString(rd.GetValue(1))?.Trim() ?? ""));
        }

        return list;
    }

    private async Task<List<SucursalAnses>> SucursalesAnsesAsync(OdbcConnection cn, CancellationToken ct)
    {
        await using var cmd = Db.Cmd(cn, "SELECT nSucursal, nFilial, nCentro FROM Padron WHERE nCuit = ?");
        AfiliacionesDb.AddDec(cmd, "@cuit", CuitsEspeciales.Desempleados);
        var list = new List<SucursalAnses>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new SucursalAnses(Convert.ToInt32(rd.GetValue(0)), Convert.ToInt32(rd.GetValue(1)), Convert.ToInt32(rd.GetValue(2))));
        }

        return list;
    }

    private async Task<List<Vinculo>> VinculosAsync(OdbcConnection cn, decimal cuil, CancellationToken ct)
    {
        const string sql = "SELECT nCuit, nSucursal, nFilial, nCentro, sPrimario FROM TitularPadron WHERE nCuil = ? ORDER BY nCuit, nSucursal";
        await using var cmd = Db.Cmd(cn, sql);
        AfiliacionesDb.AddDec(cmd, "@cuil", cuil);
        var list = new List<Vinculo>();
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new Vinculo(
                rd.GetDecimal(0),
                Convert.ToInt32(rd.GetValue(1)),
                Convert.ToInt32(rd.GetValue(2)),
                Convert.ToInt32(rd.GetValue(3)),
                string.Equals(Convert.ToString(rd.GetValue(4))?.Trim(), "1", StringComparison.Ordinal)));
        }

        return list;
    }

    /// <summary>
    /// En una transacción: el principal actual pasa a común y ANSES queda principal (se marca el
    /// existente o se agrega). TitularPadron no tiene valores por defecto: el alta graba todas las
    /// columnas obligatorias.
    /// </summary>
    private async Task GrabarAsync(OdbcConnection cn, decimal cuil, SucursalAnses suc, bool existe, string periodo, ContextoEjecucion ctx)
    {
        var ct = ctx.CancellationToken;
        await using var tx = cn.BeginTransaction();

        await using (var u = Db.Cmd(cn, "UPDATE TitularPadron SET sPrimario = '0', dFUM = ? WHERE nCuil = ? AND sPrimario = '1'"))
        {
            u.Transaction = tx;
            AfiliacionesDb.AddDate(u, "@f", ctx.Hoy.Date);
            AfiliacionesDb.AddDec(u, "@cuil", cuil);
            await u.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        if (existe)
        {
            const string upd = """
                UPDATE TitularPadron
                SET    sPrimario = '1', dFUM = ?,
                       sUltAporte = CASE WHEN sUltAporte IS NULL OR sUltAporte < ? THEN ? ELSE sUltAporte END
                WHERE  nCuil = ? AND nCuit = ? AND nSucursal = ?
                """;
            await using var m = Db.Cmd(cn, upd);
            m.Transaction = tx;
            AfiliacionesDb.AddDate(m, "@f", ctx.Hoy.Date);
            AfiliacionesDb.AddStr(m, "@p1", periodo);
            AfiliacionesDb.AddStr(m, "@p2", periodo);
            AfiliacionesDb.AddDec(m, "@cuil", cuil);
            AfiliacionesDb.AddDec(m, "@cuit", CuitsEspeciales.Desempleados);
            AfiliacionesDb.AddInt(m, "@suc", suc.Sucursal);
            await m.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
        else
        {
            const string ins = """
                INSERT INTO TitularPadron (nCuil, nCuit, nSucursal, nFilial, nCentro, nClase, sPrimario, dFechaIngreso, sUltAporte, dFUM, lTransmision, sCodUsuario, sCodSistProceso)
                VALUES (?, ?, ?, ?, ?, ?, '1', ?, ?, ?, 1, ?, ?)
                """;
            await using var i = Db.Cmd(cn, ins);
            i.Transaction = tx;
            AfiliacionesDb.AddDec(i, "@cuil", cuil);
            AfiliacionesDb.AddDec(i, "@cuit", CuitsEspeciales.Desempleados);
            AfiliacionesDb.AddInt(i, "@suc", suc.Sucursal);
            AfiliacionesDb.AddInt(i, "@fil", suc.Filial);
            AfiliacionesDb.AddInt(i, "@cen", suc.Centro);
            AfiliacionesDb.AddInt(i, "@cla", ReglasVinculoDesempleo.ClaseAnses);
            AfiliacionesDb.AddDate(i, "@ing", ctx.Hoy.Date);
            AfiliacionesDb.AddStr(i, "@ult", periodo);
            AfiliacionesDb.AddDate(i, "@fum", ctx.Hoy.Date);
            AfiliacionesDb.AddStr(i, "@u", Db.Opt.CodUsuario);
            AfiliacionesDb.AddStr(i, "@s", Db.Opt.CodSistProceso);
            await i.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }

        tx.Commit();
    }

    private sealed record Vinculo(decimal Cuit, int Sucursal, int Filial, int Centro, bool Primario);
}
