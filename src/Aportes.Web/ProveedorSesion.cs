using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Sistemas.Data;
using Sistemas.UI.Shared;

namespace Aportes.Web;

/// <summary>
/// CustomAuthStateProvider + el usuario que Blazor entrega al circuito.
/// En el circuito interactivo no siempre hay HttpContext (sin WebSocket, nunca), y el
/// proveedor compartido daba la sesión por anónima. Blazor pasa por acá el usuario de
/// la conexión, que SistemasAuthPrincipalMiddleware ya validó desde la cookie.
/// Mismo arreglo que AdmInspecciones.
/// </summary>
public sealed class ProveedorSesion(
    IHttpContextAccessor httpContextAccessor,
    IDataProtectionProvider dataProtectionProvider,
    IAccesoService accesoService,
    SistemaActual sistemaActual)
    : CustomAuthStateProvider(httpContextAccessor, dataProtectionProvider, accesoService, sistemaActual),
      IHostEnvironmentAuthenticationStateProvider
{
    private Task<AuthenticationState>? _estadoDelHost;

    public void SetAuthenticationState(Task<AuthenticationState> authenticationStateTask)
    {
        _estadoDelHost = authenticationStateTask;
        NotifyAuthenticationStateChanged(authenticationStateTask);
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var estado = await base.GetAuthenticationStateAsync();
        if (estado.User.Identity?.IsAuthenticated == true || _estadoDelHost is null)
            return estado;

        return await _estadoDelHost;
    }
}
