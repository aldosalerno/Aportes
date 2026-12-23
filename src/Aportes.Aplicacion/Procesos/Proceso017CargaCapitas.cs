using Aportes.Datos;
using Aportes.Dominio;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

/// <summary>Clarion Jubilados.exe, Carga - Cápitas (jubilados002.clw): txt de cápitas a la tabla Jubilados.</summary>
public sealed class Proceso017CargaCapitas : ProcesoJubiladosBase
{
    public Proceso017CargaCapitas(AfiliacionesDb db, ILogger<Proceso017CargaCapitas> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("017C");

    protected override Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
        => CargarAsync(r, ctx, judicializados: false, (txt, _, filiales) => LectorJubilados.LeerCapitas(txt, filiales));
}
