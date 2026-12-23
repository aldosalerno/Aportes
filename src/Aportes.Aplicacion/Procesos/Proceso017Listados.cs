using Aportes.Datos;
using Aportes.Dominio;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

/// <summary>
/// Clarion Jubilados.exe, menú Reportes (jubilados004.clw y jubilados005.clw): Distribución filiales y
/// Totales por filial con lo cargado en la tabla para el período. Solo lee.
/// </summary>
public sealed class Proceso017Listados : ProcesoJubiladosBase
{
    public Proceso017Listados(AfiliacionesDb db, ILogger<Proceso017Listados> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("017L");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        if (Periodo(r, ctx) is not { } periodo)
        {
            return;
        }

        await using var web = Db.AbrirWeb();
        await web.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        var filas = await LeerCargaAsync(web, periodo, ctx.CancellationToken).ConfigureAwait(false);
        r.Leidos = filas.Count;
        if (filas.Count == 0)
        {
            r.Errores++;
            r.Info("No hay nada cargado en " + Db.Opt.Tablas.Jubilados + " para el período " + periodo + ". No salen listados.");
            return;
        }

        var judiciales = filas.Count(f => f.Judicial);
        r.Info("Cargado para el período: " + (filas.Count - judiciales) + " renglones de cápitas y " + judiciales + " de judicializados.");

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ctx.CancellationToken).ConfigureAwait(false);
        r.Jubilados = new ListadoJubilados
        {
            Periodo = periodo,
            Filas = filas,
            DescripcionFilial = await DescripcionFilialAsync(cn, ctx.CancellationToken).ConfigureAwait(false)
        };
        r.Info("Total de la rendición: " + r.Jubilados.Total.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("es-AR")) + ".");
    }
}
