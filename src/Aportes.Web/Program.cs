using System.Net;
using System.Text.Json;
using Aportes.Aplicacion.Procesos;
using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Web;
using Aportes.Web.Components;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Caching.Memory;
using MudBlazor.Services;
using Sistemas.Data;
using Sistemas.UI.Shared;
using Sistemas.UI.Shared.Seguridad;

var builder = WebApplication.CreateBuilder(args);

var proxyIpsConfig = builder.Configuration.GetSection("ForwardedHeaders:TrustedProxyIps").Get<string[]>() ?? [];
var proxyNetworksConfig = builder.Configuration.GetSection("ForwardedHeaders:TrustedNetworks").Get<string[]>() ?? [];

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    if (proxyIpsConfig.Length == 0 && proxyNetworksConfig.Length == 0)
    {
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        return;
    }

    foreach (var ip in proxyIpsConfig)
        options.KnownProxies.Add(IPAddress.Parse(ip));

    foreach (var network in proxyNetworksConfig)
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
});

var cnGlobal = builder.Configuration.GetConnectionString("SqlFatsa_GlobalDB");
if (string.IsNullOrWhiteSpace(cnGlobal))
    throw new InvalidOperationException("No se encontró la cadena de conexión 'SqlFatsa_GlobalDB'.");

foreach (var nombre in new[] { "AfiliacionesDB", "DgiDB", "WebDB" })
{
    if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString(nombre)))
        throw new InvalidOperationException($"No se encontró la cadena de conexión '{nombre}'.");
}

builder.Services.AddMemoryCache();
builder.Services.AddSingleton(sp =>
    new SeguridadOdbcService(
        cnGlobal,
        sp.GetRequiredService<ILogger<SeguridadOdbcService>>(),
        sp.GetRequiredService<IMemoryCache>()));
builder.Services.AddSingleton<IAccesoService>(sp => sp.GetRequiredService<SeguridadOdbcService>());
builder.Services.AddSingleton(new SistemaActual(SistemaIds.App));
builder.Services.AddHttpContextAccessor();

var rutaClaves = builder.Environment.IsDevelopment()
    ? Path.Combine(builder.Environment.ContentRootPath, "Keys")
    : "/storage/keys/";

Directory.CreateDirectory(rutaClaves);

builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(rutaClaves))
    .SetApplicationName("Sistemas.Plataforma");

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.Cookie.Name = CustomAuthStateProvider.NombreCookie;
        opciones.LoginPath = "/";
        opciones.AccessDeniedPath = "/";
        opciones.SlidingExpiration = true;
    });

builder.Services.AddScoped<ProveedorSesion>();
builder.Services.AddScoped<CustomAuthStateProvider>(sp => sp.GetRequiredService<ProveedorSesion>());
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<ProveedorSesion>());
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddPoliticasPorNivel();
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy(PoliticasAutorizacion.Consulta, p => p.RequireAssertion(c =>
        NivelRolPlataforma(c.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value) >= 1));
});

static int NivelRolPlataforma(string? rol) => (rol ?? "").Trim().ToUpperInvariant() switch
{
    "ADMIN" or "ADMINISTRADOR" => 3,
    "OPERADOR" => 2,
    "CONSULTA" or "FILIAL" => 1,
    _ => Roles.Nivel(rol)
};

var erroresDetallados = builder.Environment.IsDevelopment();

builder.Services.AddMudServices();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors = erroresDetallados;
    });

builder.Services.Configure<AportesOptions>(builder.Configuration.GetSection("Aportes"));
builder.Services.AddSingleton<AfiliacionesDb>();
builder.Services.AddSingleton<IProcesoAportes, Proceso002ActualizacionAportes>();
builder.Services.AddSingleton<IProcesoAportes, Proceso009Adherentes>();
builder.Services.AddSingleton<IProcesoAportes, Proceso029PersonalDomestico>();
builder.Services.AddSingleton<IProcesoAportes, Proceso027Monotributistas>();
builder.Services.AddSingleton<IProcesoAportes, Proceso034AfiliadosConArt>();
builder.Services.AddSingleton<IProcesoAportes, Proceso033SwissMedical>();
builder.Services.AddSingleton<IProcesoAportes, Proceso017CargaCapitas>();
builder.Services.AddSingleton<IProcesoAportes, Proceso017CargaJudicializados>();
builder.Services.AddSingleton<IProcesoAportes, Proceso017Jubilados>();
builder.Services.AddSingleton<IProcesoAportes, Proceso017Listados>();
builder.Services.AddSingleton<IProcesoAportes, Proceso036VinculoDesempleo>();
builder.Services.AddSingleton<IProcesoAportes, Proceso025Desempleados>();
builder.Services.AddSingleton<IProcesoAportes, Proceso023UltPeriodo>();

var app = builder.Build();

var pathBase = builder.Configuration["PathBase"];
if (!string.IsNullOrWhiteSpace(pathBase))
    app.UsePathBase(pathBase);

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.UseRouting();

app.MapGet("/health", () => Results.Ok("healthy")).AllowAnonymous();

app.UseAuthentication();
app.UseMiddleware<SistemasAuthPrincipalMiddleware>();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapGet("/auth/cerrar", async (
    IDataProtectionProvider dpProvider,
    IAccesoService accesoService,
    HttpContext httpCtx) =>
{
    if (httpCtx.Request.Cookies.TryGetValue(CustomAuthStateProvider.NombreCookie, out var valorCookie))
    {
        try
        {
            var protector = dpProvider.CreateProtector(CustomAuthStateProvider.PropositoProtector);
            var datosJson = protector.Unprotect(valorCookie);
            var datos = JsonSerializer.Deserialize<CustomAuthStateProvider.DatosSesionUsuario>(datosJson);
            if (datos is not null)
                await accesoService.InvalidarSesionAsync(datos.SesionId);
        }
        catch
        {
            // Cookie inválida: igualmente se borra.
        }

        httpCtx.Response.Cookies.Delete(CustomAuthStateProvider.NombreCookie);
    }

    return Results.Redirect($"{httpCtx.Request.PathBase}/");
}).AllowAnonymous();

app.MapGet("/auth/activar", (
    string t,
    IDataProtectionProvider dpProvider,
    HttpContext httpCtx) =>
{
    var pb = httpCtx.Request.PathBase.Value ?? "";

    try
    {
        var protector = dpProvider.CreateProtector(CustomAuthStateProvider.PropositoProtector);
        var datosJson = protector.Unprotect(t);
        var datos = JsonSerializer.Deserialize<CustomAuthStateProvider.DatosSesionUsuario>(datosJson);

        if (datos is null || datos.ExpiraEnUtc <= DateTime.UtcNow)
            return Results.Redirect($"{pb}/?error=sesion_expirada");

        if (datos.SistemaId != SistemaIds.App)
            return Results.Redirect($"{pb}/?error=token_invalido");

        httpCtx.Response.Cookies.Append(
            CustomAuthStateProvider.NombreCookie,
            t,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = httpCtx.Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                Path = "/"
            });

        return Results.Redirect($"{pb}/inicio");
    }
    catch
    {
        return Results.Redirect($"{pb}/?error=token_invalido");
    }
}).AllowAnonymous();

app.Run();
