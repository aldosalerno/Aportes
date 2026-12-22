using Aportes.Dominio;
using Xunit;

namespace Aportes.Dominio.Tests;

public class ListadoCasosTests
{
    private static ResultadoProceso Nuevo() => new() { Codigo = "034", Nombre = "Afiliados con ART" };

    [Fact]
    public void MismoCuilYDato_MuestraComoQuedaAlFinal()
    {
        var r = Nuevo();
        r.Caso(20123456789m, "Situación titular", 1, 2, "CUIT nuevo A");
        r.Caso(20123456789m, "Situación titular", 2, 25, "Sin aportes vigentes B");

        var caso = Assert.Single(r.Casos);
        Assert.Equal("1", caso.Actual);
        Assert.Equal("25", caso.Nuevo);
        Assert.Equal("Sin aportes vigentes B", caso.Motivo);
        Assert.Equal(2, caso.Evaluaciones);
    }

    [Fact]
    public void DistintoCuitODato_SonFilasDistintas()
    {
        var r = Nuevo();
        r.Caso(20123456789m, "Último aporte", "202601", "202602", "x", cuit: 30111111111m);
        r.Caso(20123456789m, "Último aporte", "202601", "202603", "x", cuit: 30222222222m);
        r.Caso(20123456789m, "Familiar orden 1", 1, "Baja (motivo 11)", "x");

        Assert.Equal(3, r.Casos.Count);
    }

    [Fact]
    public void Cambia_ComparaActualYNuevo()
    {
        var r = Nuevo();
        r.Caso(1m, "Situación titular", 61, 61, "regraba");
        r.Caso(2m, "Alta titular", null, 2, "alta");

        Assert.False(r.Casos[0].Cambia);
        Assert.True(r.Casos[1].Cambia);
        Assert.Equal("", r.Casos[1].Actual);
    }
}
