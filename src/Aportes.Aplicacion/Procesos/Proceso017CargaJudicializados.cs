using Aportes.Datos;
using Aportes.Dominio;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

/// <summary>Clarion Jubilados.exe, Carga - Judicializados (jubilados009.clw): txt de judicializados a la tabla Jubilados.</summary>
public sealed class Proceso017CargaJudicializados : ProcesoJubiladosBase
{
    public Proceso017CargaJudicializados(AfiliacionesDb db, ILogger<Proceso017CargaJudicializados> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("017J");

    protected override Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
        => CargarAsync(r, ctx, judicializados: true, LectorJubilados.LeerJudicializados);
}
