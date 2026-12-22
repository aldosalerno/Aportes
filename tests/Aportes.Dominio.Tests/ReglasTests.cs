using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Xunit;

namespace Aportes.Dominio.Tests;

public class PeriodoTests
{
    [Fact]
    public void MasMeses_NormalizaAnio()
    {
        var p = new Periodo(2026, 11).MasMeses(3);
        Assert.Equal(new Periodo(2027, 2), p);
    }

    [Fact]
    public void Parsear_CortaASeisDigitos()
    {
        Assert.Equal("202605", Periodo.Parsear("20260501")!.Value.Aaaamm);
    }
}

public class AdherentesTests
{
    [Fact]
    public void PagoPosteriorAlCorteDejaAlDia()
    {
        var alta = new Periodo(2026, 1);
        var corte = new Periodo(2026, 9);
        var cuotas = new[] { new Periodo(2026, 1), new Periodo(2026, 2), new Periodo(2026, 10) };
        var rec = ReglasAdherentes.Contar(alta, corte, cuotas);
        Assert.Equal(0, rec.Impagas);
        Assert.Equal(Sr.AdherenteAlDia, ReglasAdherentes.SituacionDestino(16, rec, out _));
    }

    [Fact]
    public void TresImpagasPasaA16()
    {
        var alta = new Periodo(2026, 1);
        var corte = new Periodo(2026, 9);
        var cuotas = Enumerable.Range(1, 6).Select(m => new Periodo(2026, m)).ToList();
        var rec = ReglasAdherentes.Contar(alta, corte, cuotas);
        Assert.True(rec.Impagas >= 3);
        Assert.Equal(Sr.AdherenteSinCobertura, ReglasAdherentes.SituacionDestino(19, rec, out _));
    }
}

public class DomesticoTests
{
    [Fact]
    public void MaxPeriodoDeOtroConceptoDejaEn44()
    {
        var hoy = new DateTime(2026, 9, 22);
        var d = ReglasPersonalDomestico.Decidir("202608", [("202608", "O12")], 0, hoy);
        Assert.Equal(Sr.DomesticoSinCobertura, d.SrTitular);
    }

    [Fact]
    public void O02DeMayoCubreSeptiembre()
    {
        var hoy = new DateTime(2026, 9, 22);
        var d = ReglasPersonalDomestico.Decidir("202605", [("202605", "O02")], 0, hoy);
        Assert.Equal(Sr.DomesticoCubierto, d.SrTitular);
    }
}

public class MonotributoTests
{
    [Fact]
    public void PrimerMesFaltantePasaA41()
    {
        var alta = new Periodo(2026, 1);
        var corte = new Periodo(2026, 8);
        var pagos = Enumerable.Range(1, 7).Select(m => (new Periodo(2026, m), (string?)"1")).ToList();
        var d = ReglasMonotributo.Decidir(40, new DateTime(2026, 1, 1), alta, corte, pagos, false, new DateTime(2026, 9, 22));
        Assert.Equal(Sr.MonotributoSinCobertura, d.SrTitular);
    }
}

public class ArtSwissJubiladosTests
{
    [Fact]
    public void ArtEntraSinMirarVigencia()
    {
        Assert.True(ReglasAfiliadosConArt.EntraAlUniverso(3));
        Assert.False(ReglasAfiliadosConArt.EntraAlUniverso(20));
        Assert.True(ReglasAfiliadosConArt.RequiereConfirmacion(1, true));
    }

    [Fact]
    public void SwissPasaDe61A60SinAporte()
    {
        Assert.Equal(Sr.SwissSinAportes, ReglasSwissMedical.Destino(false));
        Assert.Equal(Sr.SwissConAportes, ReglasSwissMedical.Destino(true));
    }

    [Fact]
    public void DesempleadoFamiliarSinCapita()
    {
        Assert.False(ReglasDesempleados.DarDeBajaFamiliar(false, true));
        Assert.True(ReglasDesempleados.DarDeBajaFamiliar(true, false));
        Assert.Equal(Sr.SinAportes, ReglasDesempleados.DestinoTitular(false));
    }

    // 023 (decisión del área, 16/11/2026): completa el vacío y nunca pisa con un período más viejo.
    [Theory]
    [InlineData("202606", null, "202606")]
    [InlineData("202606", "", "202606")]
    [InlineData("202606", "000000", "202606")]
    [InlineData("202606", "202601", "202606")]
    [InlineData("201503", "202406", null)]
    [InlineData("202606", "202606", null)]
    [InlineData(null, "202406", null)]
    [InlineData("202606", "000012", "202606")]
    public void UltPeriodo_CompletaVacioYNoPisaConMasViejo(string? afip, string? padron, string? esperado)
    {
        Assert.Equal(esperado, ReglasUltPeriodo.PeriodoAGrabar(afip, padron));
    }
}

// Regla general (06/11/2026): solo activos y SR distinta de 30, 32, 50 y 52, en todos los procesos.
public class ReglaGeneralModificablesTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(45, true)]
    [InlineData(30, false)]
    [InlineData(32, false)]
    [InlineData(50, false)]
    [InlineData(52, false)]
    [InlineData(100, false)]
    [InlineData(105, false)]
    public void TodosLosProcesos_MismoCriterioParaFamiliares(int sr, bool esperado)
    {
        Assert.Equal(esperado, Sr.EsModificable(sr));
        Assert.Equal(esperado, ReglasAdherentes.TocarFamiliar(sr));
        Assert.Equal(esperado, ReglasMonotributo.TocarFamiliar(sr));
        Assert.Equal(esperado, ReglasPersonalDomestico.TocarFamiliar(sr));
        Assert.Equal(esperado, ReglasAfiliadosConArt.TocarFamiliar(sr));
        Assert.Equal(esperado, ReglasSwissMedical.TocarFamiliar(sr));
        Assert.Equal(esperado, ReglasJubilados.TocarFamiliar(sr));
        Assert.Equal(esperado, ReglasDesempleados.TocarFamiliar(sr));
    }
}

public class VinculoDesempleoTests
{
    // Decisión del área (24/11/2026): cápita del mes en curso o del anterior; más vieja no entra.
    [Theory]
    [InlineData("2026-11-24", "202611", "202610")]
    [InlineData("2027-01-05", "202701", "202612")]
    public void PeriodosVigentes_MesEnCursoYAnterior(string hoy, string actual, string anterior)
    {
        var p = ReglasVinculoDesempleo.PeriodosVigentes(DateTime.Parse(hoy, System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal((actual, anterior), p);
    }

    private static readonly SucursalAnses[] Anses =
    [
        new(6, 7, 0),
        new(7, 8, 0),
        new(37, 8, 1)
    ];

    [Theory]
    [InlineData(7, 0, 6)]
    [InlineData(8, 0, 7)]
    [InlineData(8, 1, 37)]
    [InlineData(8, 5, 7)]
    public void Sucursal_MismaFilialYCentro(int filial, int centro, int esperada)
    {
        Assert.Equal(esperada, ReglasVinculoDesempleo.Sucursal(Anses, filial, centro)!.Sucursal);
    }

    [Fact]
    public void Sucursal_FilialSinAnses_EsNull()
    {
        Assert.Null(ReglasVinculoDesempleo.Sucursal(Anses, 99, 0));
    }
}
