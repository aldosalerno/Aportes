using System.Globalization;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Xunit;

namespace Aportes.Dominio.Tests;

// 002 Actualización de aportes, rehecho desde la consigna del área (02/12/2026).

public class Aporte002CuentaTests
{
    // Consigna: el aporte está vigente si período + meses >= mes en curso.
    [Theory]
    [InlineData(2026, 8, "2026-11-15", true)]
    [InlineData(2026, 7, "2026-11-15", false)]
    [InlineData(2026, 9, "2026-12-02", true)]
    [InlineData(2026, 8, "2026-12-02", false)]
    // Cambio de año: 10/2026 + 3 = 01/2027.
    [InlineData(2026, 10, "2027-01-10", true)]
    [InlineData(2026, 9, "2027-01-10", false)]
    public void Vigente_PeriodoMasMesesContraMesEnCurso(int anio, int mes, string hoy, bool esperado)
    {
        var fecha = DateTime.Parse(hoy, CultureInfo.InvariantCulture);
        Assert.Equal(esperado, ReglasActualizacionAportes.AporteCuenta(new Periodo(anio, mes), fecha, 3, false, false));
    }

    // Consigna: los aportes de ART y de domésticas no cuentan, aunque estén al día.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ArtODomestica_NuncaCuenta(bool esArt, bool esDomestica)
    {
        var hoy = new DateTime(2026, 12, 2);
        Assert.False(ReglasActualizacionAportes.AporteCuenta(new Periodo(2026, 12), hoy, 3, esArt, esDomestica));
    }
}

public class Clasificacion002Tests
{
    private const decimal Cuil = 20111111112m;
    private const decimal EmpA = 30000000001m;
    private const decimal EmpB = 30000000002m;
    private const decimal EmpC = 30000000003m;

    private static AporteVigente Ap(decimal cuit, int anio, int mes) => new(cuit, new Periodo(anio, mes));

    private static Clasificacion002 Clasificar(AporteVigente[] vigentes, params decimal[] padron)
    {
        var enPadron = new HashSet<decimal>(padron);
        return ReglasActualizacionAportes.ClasificarParte1(Cuil, vigentes, enPadron.Contains);
    }

    // Caso 1A: sin aportes vigentes.
    [Fact]
    public void SinVigentes_Caso1A()
    {
        Assert.Equal(new Clasificacion002(Caso002.Caso1A, null), Clasificar([]));
    }

    // Caso 1B1: el más nuevo es de un empleador que está en el padrón.
    [Fact]
    public void EmpleadorMasNuevoEnPadron_Caso1B1()
    {
        var a = Ap(EmpA, 2026, 10);
        Assert.Equal(new Clasificacion002(Caso002.Caso1B1, a), Clasificar([a, Ap(Cuil, 2026, 9)], EmpA));
    }

    // Caso 1B2: el más nuevo es de un empleador que no está en el padrón.
    [Fact]
    public void EmpleadorMasNuevoFueraDelPadron_Caso1B2()
    {
        var a = Ap(EmpA, 2026, 10);
        Assert.Equal(new Clasificacion002(Caso002.Caso1B2, a), Clasificar([a, Ap(Cuil, 2026, 9)]));
    }

    // Empleador elegido: el del padrón gana aunque otro empleador tenga un período más nuevo.
    [Fact]
    public void EligeElEmpleadorDelPadron_AunqueSeaMasViejo()
    {
        var a = Ap(EmpA, 2026, 9);
        var b = Ap(EmpB, 2026, 11);
        Assert.Equal(new Clasificacion002(Caso002.Caso1B1, a), Clasificar([b, a], EmpA));
    }

    // Empleador elegido: con varios en el padrón, el de período más nuevo entre ellos.
    [Fact]
    public void VariosEnPadron_EligeElMasNuevoDeLosDelPadron()
    {
        var a = Ap(EmpA, 2026, 8);
        var b = Ap(EmpB, 2026, 9);
        var c = Ap(EmpC, 2026, 10);
        Assert.Equal(new Clasificacion002(Caso002.Caso1B1, b), Clasificar([a, c, b], EmpA, EmpB));
    }

    // Empleador elegido: si ninguno está en el padrón, el de período más nuevo.
    [Fact]
    public void NingunoEnPadron_EligeElMasNuevo()
    {
        var a = Ap(EmpA, 2026, 8);
        var b = Ap(EmpB, 2026, 10);
        Assert.Equal(new Clasificacion002(Caso002.Caso1B2, b), Clasificar([b, a]));
    }

    // Empate de período entre empleador y monotributo: gana el empleador (1B, no 1C).
    [Fact]
    public void EmpateConMonotributo_GanaElEmpleador()
    {
        var a = Ap(EmpA, 2026, 10);
        Assert.Equal(new Clasificacion002(Caso002.Caso1B1, a), Clasificar([Ap(Cuil, 2026, 10), a], EmpA));
    }

    // Caso 1C1 sin otro: el más nuevo es monotributo (CUIT == CUIL) y no hay empleador vigente.
    [Fact]
    public void SoloMonotributo_Caso1C1SinOtro()
    {
        Assert.Equal(new Clasificacion002(Caso002.Caso1C1SinOtro, null), Clasificar([Ap(Cuil, 2026, 10)]));
    }

    // Caso 1C1 con otro: el más nuevo es monotributo y el empleador elegido está en el padrón.
    [Fact]
    public void MonotributoMasNuevo_EmpleadorEnPadron_Caso1C1ConOtro()
    {
        var a = Ap(EmpA, 2026, 9);
        Assert.Equal(new Clasificacion002(Caso002.Caso1C1ConOtro, a), Clasificar([Ap(Cuil, 2026, 10), a], EmpA));
    }

    // Caso 1C2: el más nuevo es monotributo y el empleador elegido no está en el padrón.
    [Fact]
    public void MonotributoMasNuevo_EmpleadorFueraDelPadron_Caso1C2()
    {
        var a = Ap(EmpA, 2026, 9);
        Assert.Equal(new Clasificacion002(Caso002.Caso1C2, a), Clasificar([Ap(Cuil, 2026, 10), a]));
    }

    // Caso 1C: con monotributo más nuevo también se elige el empleador del padrón, aunque sea más viejo.
    [Fact]
    public void MonotributoMasNuevo_EligeElEmpleadorDelPadron()
    {
        var a = Ap(EmpA, 2026, 8);
        var b = Ap(EmpB, 2026, 9);
        Assert.Equal(new Clasificacion002(Caso002.Caso1C1ConOtro, a), Clasificar([Ap(Cuil, 2026, 10), b, a], EmpA));
    }
}

public class EmpleadorVigente002Tests
{
    private const decimal Cuil = 20111111112m;

    // Parte 2: hay empleador vigente si algún aporte es de un CUIT distinto del CUIL; el monotributo no cuenta.
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void SoloCuentaUnCuitDistintoDelCuil(bool conMonotributo, bool conEmpleador, bool esperado)
    {
        var vigentes = new List<AporteVigente>();
        if (conMonotributo) vigentes.Add(new AporteVigente(Cuil, new Periodo(2026, 10)));
        if (conEmpleador) vigentes.Add(new AporteVigente(30000000001m, new Periodo(2026, 9)));

        Assert.Equal(esperado, ReglasActualizacionAportes.TieneEmpleadorVigente(Cuil, vigentes));
    }
}

public class DecisionParte1Tests
{
    private const string Hoy = "2026-12-02";
    private const string TopeVigente = "2026-12-31";
    private const string TopeVencida = "2026-11-30";
    private const int Comun = 7;
    private const int Prepaga = 11;

    private static DateTime? Fecha(string? s) => s is null ? null : DateTime.Parse(s, CultureInfo.InvariantCulture);

    private static void Verificar(Caso002 caso, int sr, string? tope, int clase, int srEsperada, string? topeEsperada, bool verificar)
    {
        var real = ReglasActualizacionAportes.DecidirParte1(caso, sr, Fecha(tope), clase, Fecha(Hoy)!.Value);
        Assert.Equal((caso, sr, clase, new Resultado002(srEsperada, Fecha(topeEsperada), verificar)), (caso, sr, clase, real));
    }

    // SR que procesa la parte 1 de la consigna.
    [Fact]
    public void SrParte1_SonLasDeLaConsigna()
    {
        Assert.Equal(new[] { 1, 2, 3, 20, 21, 25, 27, 60, 61 }, ReglasActualizacionAportes.SrParte1.Order());
    }

    // Caso 1A (sin aportes vigentes).
    [Theory]
    [InlineData(1, TopeVigente, Comun, 20, null, false)]
    [InlineData(1, TopeVigente, Prepaga, 20, null, false)]
    [InlineData(20, TopeVigente, Comun, 20, null, false)]
    // 21 con tope vigente (tope >= hoy) no se toca; vencida o sin tope pasa a 20.
    [InlineData(21, TopeVigente, Comun, 21, TopeVigente, false)]
    [InlineData(21, Hoy, Comun, 21, Hoy, false)]
    [InlineData(21, TopeVencida, Comun, 20, null, false)]
    [InlineData(21, null, Comun, 20, null, false)]
    [InlineData(2, TopeVigente, Comun, 25, null, false)]
    [InlineData(3, TopeVigente, Comun, 25, null, false)]
    // Contraste: la regla ASIGNA 25 aunque ya fuera 25, así que borra la tope.
    [InlineData(25, TopeVigente, Comun, 25, null, false)]
    [InlineData(27, TopeVigente, Comun, 25, null, false)]
    // 60 y 61: clase 11 pasa a 60 (conserva tope); otra clase pasa a 20 y se verifica a mano.
    [InlineData(60, TopeVigente, Prepaga, 60, TopeVigente, false)]
    [InlineData(61, TopeVigente, Prepaga, 60, TopeVigente, false)]
    [InlineData(60, TopeVigente, Comun, 20, null, true)]
    [InlineData(61, TopeVigente, Comun, 20, null, true)]
    public void Caso1A(int sr, string? tope, int clase, int srEsperada, string? topeEsperada, bool verificar)
    {
        Verificar(Caso002.Caso1A, sr, tope, clase, srEsperada, topeEsperada, verificar);
    }

    // Casos 1B1 y 1C1 con otro (empleador elegido en el padrón): misma regla.
    [Theory]
    [InlineData(1, TopeVigente, Comun, 1, null, false)]
    [InlineData(20, TopeVigente, Comun, 1, null, false)]
    [InlineData(21, TopeVigente, Comun, 1, null, false)]
    [InlineData(21, null, Comun, 1, null, false)]
    // Contraste: la regla ASIGNA 2 aunque ya fuera 2, así que borra la tope.
    [InlineData(2, TopeVigente, Comun, 2, null, false)]
    [InlineData(2, TopeVigente, Prepaga, 2, null, false)]
    [InlineData(3, TopeVigente, Comun, 2, null, false)]
    [InlineData(25, TopeVigente, Comun, 2, null, false)]
    [InlineData(27, TopeVigente, Comun, 2, null, false)]
    // 60 y 61: clase 11 pasa a 61 (conserva tope); otra clase pasa a 1 y se verifica a mano.
    [InlineData(60, TopeVigente, Prepaga, 61, TopeVigente, false)]
    [InlineData(61, TopeVigente, Prepaga, 61, TopeVigente, false)]
    [InlineData(60, TopeVigente, Comun, 1, null, true)]
    [InlineData(61, TopeVigente, Comun, 1, null, true)]
    public void Caso1B1y1C1ConOtro(int sr, string? tope, int clase, int srEsperada, string? topeEsperada, bool verificar)
    {
        foreach (var caso in new[] { Caso002.Caso1B1, Caso002.Caso1C1ConOtro })
        {
            Verificar(caso, sr, tope, clase, srEsperada, topeEsperada, verificar);
        }
    }

    // Casos 1B2 y 1C2 (empleador elegido fuera del padrón): misma regla.
    [Theory]
    [InlineData(1, TopeVigente, Comun, 20, null, false)]
    [InlineData(20, TopeVigente, Comun, 20, null, false)]
    // 21 igual que en 1A.
    [InlineData(21, TopeVigente, Comun, 21, TopeVigente, false)]
    [InlineData(21, TopeVencida, Comun, 20, null, false)]
    [InlineData(21, null, Comun, 20, null, false)]
    // 2, 3, 25 y 27 quedan igual. C8 (área, 04/12/2026): si queda en 2 o 25 se borra la tope; 3 y 27 la conservan.
    [InlineData(2, TopeVigente, Comun, 2, null, false)]
    [InlineData(3, TopeVigente, Comun, 3, TopeVigente, false)]
    [InlineData(25, TopeVigente, Comun, 25, null, false)]
    [InlineData(27, TopeVigente, Comun, 27, TopeVigente, false)]
    // 60 y 61 pasan a 60 (conserva tope); con clase distinta de 11 se verifica a mano.
    [InlineData(60, TopeVigente, Prepaga, 60, TopeVigente, false)]
    [InlineData(61, TopeVigente, Prepaga, 60, TopeVigente, false)]
    [InlineData(60, TopeVigente, Comun, 60, TopeVigente, true)]
    [InlineData(61, TopeVigente, Comun, 60, TopeVigente, true)]
    public void Caso1B2y1C2(int sr, string? tope, int clase, int srEsperada, string? topeEsperada, bool verificar)
    {
        foreach (var caso in new[] { Caso002.Caso1B2, Caso002.Caso1C2 })
        {
            Verificar(caso, sr, tope, clase, srEsperada, topeEsperada, verificar);
        }
    }

    // Caso 1C1 sin otro (solo monotributo).
    [Theory]
    [InlineData(1, TopeVigente, Comun, 20, null, false)]
    [InlineData(20, TopeVigente, Comun, 20, null, false)]
    // C7 (área, 04/12/2026): 21 igual que en 1A, con tope vigente (>= hoy) no se toca; vencida o sin tope pasa a 20.
    [InlineData(21, TopeVigente, Comun, 21, TopeVigente, false)]
    [InlineData(21, Hoy, Comun, 21, Hoy, false)]
    [InlineData(21, TopeVencida, Comun, 20, null, false)]
    [InlineData(21, null, Comun, 20, null, false)]
    [InlineData(2, TopeVigente, Comun, 25, null, false)]
    [InlineData(3, TopeVigente, Comun, 25, null, false)]
    // 25 y 27 quedan igual. C8 (área, 04/12/2026): si queda en 25 se borra la tope; 27 la conserva.
    [InlineData(25, TopeVigente, Comun, 25, null, false)]
    [InlineData(27, TopeVigente, Comun, 27, TopeVigente, false)]
    // 60 y 61: clase 11 pasa a 61 (conserva tope); otra clase pasa a 20 y se verifica a mano.
    [InlineData(60, TopeVigente, Prepaga, 61, TopeVigente, false)]
    [InlineData(61, TopeVigente, Prepaga, 61, TopeVigente, false)]
    [InlineData(60, TopeVigente, Comun, 20, null, true)]
    [InlineData(61, TopeVigente, Comun, 20, null, true)]
    public void Caso1C1SinOtro(int sr, string? tope, int clase, int srEsperada, string? topeEsperada, bool verificar)
    {
        Verificar(Caso002.Caso1C1SinOtro, sr, tope, clase, srEsperada, topeEsperada, verificar);
    }

    // SR fuera de la parte 1: devuelve la misma SR y tope, sin verificar.
    [Theory]
    [InlineData(Caso002.Caso1A, 22, Comun)]
    [InlineData(Caso002.Caso1B1, 40, Prepaga)]
    [InlineData(Caso002.Caso1C1SinOtro, 44, Comun)]
    [InlineData(Caso002.Caso1C2, 16, Comun)]
    public void SrFueraDeLaParte1_NoCambia(Caso002 caso, int sr, int clase)
    {
        Verificar(caso, sr, TopeVigente, clase, sr, TopeVigente, false);
    }
}

public class DecisionParte2Tests
{
    private static readonly DateTime Tope = new(2026, 12, 31);

    // SR que procesa la parte 2 de la consigna.
    [Fact]
    public void SrParte2_SonLasDeLaConsigna()
    {
        Assert.Equal(new[] { 2, 3, 25, 27 }, ReglasActualizacionAportes.SrParte2.Order());
    }

    // Parte 2: 2, 3, 25 y 27 pasan a 2 con empleador vigente y a 25 sin él; tope null; nunca se verifica.
    [Theory]
    [InlineData(true, 2, 2)]
    [InlineData(true, 3, 2)]
    [InlineData(true, 25, 2)]
    [InlineData(true, 27, 2)]
    [InlineData(false, 2, 25)]
    [InlineData(false, 3, 25)]
    [InlineData(false, 25, 25)]
    [InlineData(false, 27, 25)]
    public void SrDeLaParte2_DependeDelEmpleadorVigente(bool conEmpleador, int sr, int esperada)
    {
        Assert.Equal(new Resultado002(esperada, null, false), ReglasActualizacionAportes.DecidirParte2(conEmpleador, sr, Tope));
    }

    // Parte 2: otra SR queda igual, con su tope.
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 20)]
    [InlineData(true, 21)]
    [InlineData(false, 60)]
    [InlineData(true, 61)]
    public void OtraSr_NoCambia(bool conEmpleador, int sr)
    {
        Assert.Equal(new Resultado002(sr, Tope, false), ReglasActualizacionAportes.DecidirParte2(conEmpleador, sr, Tope));
    }
}

public class Familiares002Tests
{
    // C5 (área, 04/12/2026): no se tocan los familiares en 30, 32, 50, 52 ni 100 o más.
    [Theory]
    [InlineData(30)]
    [InlineData(32)]
    [InlineData(50)]
    [InlineData(52)]
    [InlineData(100)]
    [InlineData(105)]
    public void SrExcluidas_NoSeTocan(int sr)
    {
        Assert.False(ReglasActualizacionAportes.FamiliarSeToca(sr));
    }

    // C5 (área, 04/12/2026): el resto sí se toca; 16-19, 40-42, 44 y 45 heredan la SR del titular.
    [Theory]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(18)]
    [InlineData(19)]
    [InlineData(40)]
    [InlineData(41)]
    [InlineData(42)]
    [InlineData(44)]
    [InlineData(45)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(20)]
    [InlineData(21)]
    [InlineData(25)]
    [InlineData(27)]
    [InlineData(60)]
    [InlineData(61)]
    public void ElResto_SeToca(int sr)
    {
        Assert.True(ReglasActualizacionAportes.FamiliarSeToca(sr));
    }
}

// Qué pasa con cada familiar de un titular que cambió (consigna del área 02/12/2026 y respuesta C8 del 04/12/2026).
// Error real reportado por el área: titulares en SR 1 con fecha tope que siguen en 1 (solo se les borró
// la tope) hacían que sus familiares en SR 2 o 3 pasaran a 1.
public class HerenciaFamiliar002Tests
{
    private static DateTime? Fecha(string? s) =>
        s is null ? null : DateTime.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static void Verificar(int srTitularAntes, int srTitularNueva, string? topeTitularNueva,
        int srFamiliar, string? topeFamiliar, int srEsperada, string? topeEsperada)
    {
        var (sr, tope) = ReglasActualizacionAportes.DecidirFamiliar(
            srTitularAntes, srTitularNueva, Fecha(topeTitularNueva), srFamiliar, Fecha(topeFamiliar));
        Assert.Equal(srEsperada, sr);
        Assert.Equal(Fecha(topeEsperada), tope);
    }

    // C5/C8: los familiares en 30, 32, 50, 52 y 100 o más no se tocan nunca, pase lo que pase con el titular.
    // Incluye el ejemplo literal del área: "un titular en 1 que se le limpia la fecha tope, si tiene algún
    // familiar en 30 mantiene su fecha tope".
    // Sin este test, el proceso le cambiaría la SR o le borraría la tope a un familiar que el área excluyó.
    [Theory]
    [InlineData(1, 1, null, 30, "2026-06-30")]
    [InlineData(20, 1, null, 30, "2026-06-30")]
    [InlineData(61, 60, "2027-03-31", 32, null)]
    [InlineData(1, 20, null, 50, "2026-12-31")]
    [InlineData(2, 2, null, 52, "2026-06-30")]
    [InlineData(1, 2, "2027-03-31", 100, "2026-06-30")]
    [InlineData(20, 1, null, 105, null)]
    public void SrExcluida_NoCambiaNunca(int srTitularAntes, int srTitularNueva, string? topeTitularNueva,
        int srFamiliar, string? topeFamiliar)
    {
        Verificar(srTitularAntes, srTitularNueva, topeTitularNueva, srFamiliar, topeFamiliar,
            srFamiliar, topeFamiliar);
    }

    // Consigna 02/12 y C8: si cambió la SR del titular, el familiar que se toca hereda SR y fecha tope del titular.
    // Sin este test, el familiar quedaría con una SR o una tope que ya no corresponden a su titular.
    [Theory]
    // Ejemplo de la consigna: titular 20 -> 1 sin tope, familiar en 2 con tope 31/12/2026 -> (1, sin tope).
    [InlineData(20, 1, null, 2, "2026-12-31", 1, null)]
    // Ejemplo de la consigna: titular 61 -> 60 con tope 31/03/2027, familiar en 61 sin tope -> (60, 31/03/2027).
    [InlineData(61, 60, "2027-03-31", 61, null, 60, "2027-03-31")]
    [InlineData(20, 1, null, 3, null, 1, null)]
    [InlineData(1, 20, null, 1, "2026-06-30", 20, null)]
    [InlineData(1, 21, "2027-03-31", 16, null, 21, "2027-03-31")]
    [InlineData(20, 1, null, 19, "2026-06-30", 1, null)]
    [InlineData(20, 1, null, 40, "2026-06-30", 1, null)]
    [InlineData(60, 1, null, 45, null, 1, null)]
    [InlineData(1, 25, null, 21, "2026-06-30", 25, null)]
    [InlineData(1, 27, "2027-03-31", 25, null, 27, "2027-03-31")]
    [InlineData(1, 61, "2027-03-31", 20, "2026-06-30", 61, "2027-03-31")]
    [InlineData(1, 2, "2027-03-31", 27, null, 2, "2027-03-31")]
    [InlineData(1, 3, null, 60, "2026-06-30", 3, null)]
    public void CambioSrTitular_HeredaSrYTope(int srTitularAntes, int srTitularNueva, string? topeTitularNueva,
        int srFamiliar, string? topeFamiliar, int srEsperada, string? topeEsperada)
    {
        Verificar(srTitularAntes, srTitularNueva, topeTitularNueva, srFamiliar, topeFamiliar,
            srEsperada, topeEsperada);
    }

    // Consigna 02/12 y C8: si la SR del titular no cambió (solo se le borró la tope), el familiar con la MISMA SR
    // conserva su SR y toma la tope del titular (sin tope). "Solo se limpia la fecha tope de los familiares en 1".
    // Sin este test, el familiar con la misma SR que el titular quedaría con una tope que el titular ya no tiene.
    [Theory]
    [InlineData(1, 1, null, 1, "2026-06-30", 1, null)]
    [InlineData(2, 2, null, 2, "2026-06-30", 2, null)]
    public void MismaSrTitularSinCambio_SoloTomaLaTope(int srTitularAntes, int srTitularNueva, string? topeTitularNueva,
        int srFamiliar, string? topeFamiliar, int srEsperada, string? topeEsperada)
    {
        Verificar(srTitularAntes, srTitularNueva, topeTitularNueva, srFamiliar, topeFamiliar,
            srEsperada, topeEsperada);
    }

    // ERROR REPORTADO por el área: titular en 1 que sigue en 1 (solo se le borró la tope); sus familiares en
    // SR 2 o 3 pasaban a 1. Consigna 02/12 y C8: el familiar con OTRA SR no cambia nada.
    // Sin este test, los familiares en 2 o 3 de un titular que queda en 1 vuelven a pasar a SR 1.
    [Theory]
    // Error reportado: familiar en 2 con tope 30/06/2026 -> sigue en 2 con su tope.
    [InlineData(1, 1, null, 2, "2026-06-30")]
    // Error reportado: familiar en 3 sin tope -> sigue en 3 sin tope.
    [InlineData(1, 1, null, 3, null)]
    // Mismo caso con titular 2 -> 2: el familiar en 1 no cambia.
    [InlineData(2, 2, null, 1, "2026-06-30")]
    public void OtraSrTitularSinCambio_NoCambiaNada(int srTitularAntes, int srTitularNueva, string? topeTitularNueva,
        int srFamiliar, string? topeFamiliar)
    {
        Verificar(srTitularAntes, srTitularNueva, topeTitularNueva, srFamiliar, topeFamiliar,
            srFamiliar, topeFamiliar);
    }
}

public class PrincipalProtegido002Tests
{
    // Principales protegidos; provisorios (99000000066) y cualquier otro CUIT no lo son.
    [Theory]
    [InlineData(99000000082, true)]
    [InlineData(99000000034, true)]
    [InlineData(99000000058, true)]
    [InlineData(99000000098, true)]
    [InlineData(33637617449, true)]
    [InlineData(99000000066, false)]
    [InlineData(30000000001, false)]
    public void SoloLosCuitsDeLaConsigna(long cuit, bool esperado)
    {
        Assert.Equal(esperado, ReglasActualizacionAportes.PrincipalProtegido(cuit));
    }
}
