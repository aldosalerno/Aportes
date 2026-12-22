namespace Aportes.Dominio;

/// <summary>
/// Los seis CUITs que UpAportes (002) excluye. Cada proceso de menú usa el suyo.
/// </summary>
public static class CuitsEspeciales
{
    public const decimal Adherentes = 99000000058m;
    public const decimal Monotributo = 99000000034m;
    public const decimal Desempleados = 33637617449m;
    public const decimal Provisorios = 99000000066m;
    public const decimal Jubilados = 99000000082m;
    public const decimal PersonalDomestico = 99000000098m;

    public static readonly decimal[] Todos =
    [
        Adherentes,
        Monotributo,
        Desempleados,
        Provisorios,
        Jubilados,
        PersonalDomestico
    ];

    /// <summary>034 pregunta si hay primario común: cinco CUITs, sin provisorios.</summary>
    public static readonly decimal[] ArtExcluyePrimario =
    [
        Adherentes,
        Monotributo,
        Desempleados,
        Jubilados,
        PersonalDomestico
    ];

    /// <summary>
    /// Afiliaciones principales protegidas en el 002 (decisión del área, 06/11/2026): esos afiliados se
    /// resuelven en su propio proceso. Provisorios (99000000066) no: cubre a quien trabaja en un
    /// establecimiento que todavía no se inscribió en la obra social.
    /// </summary>
    public static readonly decimal[] Protegidos =
    [
        Jubilados,
        PersonalDomestico,
        Monotributo,
        Adherentes,
        Desempleados
    ];

    public static bool EsEspecial(decimal cuit) => Todos.Contains(cuit);

    public static bool EsPrimarioComunParaArt(decimal cuit) => !ArtExcluyePrimario.Contains(cuit);
}
