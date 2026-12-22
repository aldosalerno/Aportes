namespace Aportes.Dominio.Reglas;

/// <summary>Caso de la consigna del 002 (02/12/2026) en el que cae un titular.</summary>
public enum Caso002
{
    Caso1A,
    Caso1B1,
    Caso1B2,
    Caso1C1SinOtro,
    Caso1C1ConOtro,
    Caso1C2,
    Caso2A,
    Caso2B
}

/// <summary>Un aporte vigente de Salida: CUIT que aportó y período (ya sin ART ni domésticas).</summary>
public readonly record struct AporteVigente(decimal Cuit, Periodo Periodo);

/// <summary>Caso de la Parte 1 y el empleador que lo decidió (null si no hay empleador vigente).</summary>
public readonly record struct Clasificacion002(Caso002 Caso, AporteVigente? Elegido);

/// <summary>Cómo queda el titular: SR, fecha tope y si sale para verificar la afiliación a mano.</summary>
public readonly record struct Resultado002(int Sr, DateTime? FechaTope, bool VerificarAMano);

/// <summary>
/// 002 · Actualización de Aportes, armado desde la consigna del área (02/12/2026); reemplaza al 002
/// y al 015 anteriores. Lo que la consigna no dice sigue las respuestas del área a las consultas
/// C1 a C13 (04/12/2026 y 14/12/2026) en docs/plan-002-nuevo.md.
/// </summary>
public static class ReglasActualizacionAportes
{
    /// <summary>Parte 1: titulares con empleador principal en estas SR.</summary>
    public static readonly int[] SrParte1 = [1, 2, 3, 20, 21, 25, 27, 60, 61];

    /// <summary>Parte 2: titulares sin empleador principal en estas SR.</summary>
    public static readonly int[] SrParte2 = [2, 3, 25, 27];

    /// <summary>SR que no llevan fecha tope: si el proceso deja al afiliado en una de ellas, se borra.</summary>
    public static readonly int[] SrSinFechaTope = [1, 2, 20, 25, 40];

    /// <summary>Vigente: período + meses alcanza o supera el mes en curso. No cuentan ART ni domésticas (O02).</summary>
    public static bool AporteCuenta(Periodo periodo, DateTime hoy, int meses, bool esArt, bool esDomestica)
        => !esArt && !esDomestica && ReglasVigencia.AporteVigente(periodo, hoy, meses);

    /// <summary>
    /// Caso de la Parte 1 a partir de los aportes vigentes del CUIL. De los empleadores manda el que está
    /// en el padrón (el más nuevo si hay varios); si ninguno está, el más nuevo. Monotributo: CUIT = CUIL.
    /// Empate de período entre monotributo y empleador: gana el empleador.
    /// </summary>
    public static Clasificacion002 ClasificarParte1(decimal cuil, IReadOnlyCollection<AporteVigente> vigentes, Func<decimal, bool> estaEnPadron)
    {
        if (vigentes.Count == 0)
        {
            return new Clasificacion002(Caso002.Caso1A, null);
        }

        var empleadores = vigentes.Where(a => a.Cuit != cuil).ToList();
        AporteVigente? elegido = empleadores
            .OrderByDescending(a => estaEnPadron(a.Cuit))
            .ThenByDescending(a => a.Periodo)
            .ThenBy(a => a.Cuit)
            .Select(a => (AporteVigente?)a)
            .FirstOrDefault();

        if (elegido is not { } e)
        {
            return new Clasificacion002(Caso002.Caso1C1SinOtro, null);
        }

        var enPadron = estaEnPadron(e.Cuit);
        var ultimoEmpleador = empleadores.Max(a => a.Periodo);
        var monotributo = vigentes.Where(a => a.Cuit == cuil).Select(a => (Periodo?)a.Periodo).Max();
        var masNuevoEsEmpleador = monotributo is null || ultimoEmpleador >= monotributo.Value;

        var caso = masNuevoEsEmpleador
            ? (enPadron ? Caso002.Caso1B1 : Caso002.Caso1B2)
            : (enPadron ? Caso002.Caso1C1ConOtro : Caso002.Caso1C2);
        return new Clasificacion002(caso, e);
    }

    /// <summary>Parte 2: aporte vigente de un empleador; el monotributo no cuenta (C9).</summary>
    public static bool TieneEmpleadorVigente(decimal cuil, IReadOnlyCollection<AporteVigente> vigentes)
        => vigentes.Any(a => a.Cuit != cuil);

    public static Resultado002 DecidirParte1(Caso002 caso, int sr, DateTime? fechaTope, int clasePrincipal, DateTime hoy)
    {
        if (!SrParte1.Contains(sr))
        {
            return new Resultado002(sr, fechaTope, false);
        }

        var clase11 = clasePrincipal == 11;

        // Siempre que esté en 60 o 61 sin ser clase 11 sale para verificar a mano: no debería pasar (04/12/2026).
        var verificar = sr is 60 or 61 && !clase11;
        var topeVigente = fechaTope is { } t && t.Date >= hoy.Date;

        int? nueva = caso switch
        {
            Caso002.Caso1A => sr switch
            {
                1 or 20 => 20,
                21 => topeVigente ? null : 20,
                2 or 3 or 25 or 27 => 25,
                _ => clase11 ? 60 : 20
            },
            Caso002.Caso1B1 or Caso002.Caso1C1ConOtro => sr switch
            {
                1 or 20 or 21 => 1,
                2 or 3 or 25 or 27 => 2,
                _ => clase11 ? 61 : 1
            },
            Caso002.Caso1B2 or Caso002.Caso1C2 => sr switch
            {
                1 or 20 => 20,
                21 => topeVigente ? null : 20,
                2 or 3 or 25 or 27 => null,
                _ => 60
            },
            Caso002.Caso1C1SinOtro => sr switch
            {
                1 or 20 => 20,
                21 => topeVigente ? null : 20, // C7 (respuesta del área): igual que en 1A.
                2 or 3 => 25,
                25 or 27 => null,              // C6: quedan igual.
                _ => clase11 ? 61 : 20
            },
            _ => null
        };

        var final = nueva ?? sr;
        return new Resultado002(final, Tope(final, fechaTope), verificar);
    }

    public static Resultado002 DecidirParte2(bool conEmpleadorVigente, int sr, DateTime? fechaTope)
    {
        if (!SrParte2.Contains(sr))
        {
            return new Resultado002(sr, fechaTope, false);
        }

        var nueva = conEmpleadorVigente ? 2 : 25;
        return new Resultado002(nueva, Tope(nueva, fechaTope), false);
    }

    /// <summary>
    /// Familiares: heredan SR y fecha tope del titular salvo 30, 32, 50, 52 y las bajas. C5 (respuesta
    /// del área): los que están en 16 a 19 o 40 a 45 también heredan.
    /// </summary>
    public static bool FamiliarSeToca(int srFamiliar)
        => !Sr.EsBaja(srFamiliar) && !Sr.EsFamiliarEspecial(srFamiliar);

    /// <summary>
    /// Cómo queda un familiar de un titular que el proceso cambió (SR y fecha tope del familiar).
    /// Consigna (02/12/2026) y C8 (04/12/2026): si cambió la SR del titular, el familiar hereda SR y
    /// fecha tope; si al titular solo se le borró la fecha tope, solo se le borra al familiar que tiene
    /// la misma SR. 30, 32, 50, 52 y las bajas no se tocan.
    /// </summary>
    public static (int Sr, DateTime? FechaTope) DecidirFamiliar(
        int srTitularAntes, int srTitularNueva, DateTime? topeTitularNueva, int srFamiliar, DateTime? topeFamiliar)
    {
        if (!FamiliarSeToca(srFamiliar))
        {
            return (srFamiliar, topeFamiliar);
        }

        if (srTitularNueva != srTitularAntes)
        {
            return (srTitularNueva, topeTitularNueva);
        }

        return srFamiliar == srTitularNueva ? (srFamiliar, topeTitularNueva) : (srFamiliar, topeFamiliar);
    }

    /// <summary>Empleador principal en uno de los cinco CUIT protegidos: el titular no se toca.</summary>
    public static bool PrincipalProtegido(decimal cuitPrincipal) => CuitsEspeciales.Protegidos.Contains(cuitPrincipal);

    /// <summary>
    /// C8 (respuesta del área): si el titular queda en 1, 2, 20 o 25 (o 40), la fecha tope se borra
    /// siempre, aunque la SR no cambie o el caso diga "queda igual". En otra SR, la conserva.
    /// </summary>
    private static DateTime? Tope(int sr, DateTime? fechaTope)
        => SrSinFechaTope.Contains(sr) ? null : fechaTope;
}
