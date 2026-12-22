using System.Text;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Xunit;

namespace Aportes.Dominio.Tests;

// Carga de cápitas de jubilados (Clarion jubilados002 = cápitas, jubilados009 = judicializados,
// jubilados004/005 = listados). Estos tests cubren la lectura de los txt y los listados, sin base.
// Especificación vigente: decisión de Aldo del 22/12/2026 (judicializados opcional, edad de judicializados,
// fecha y edad nulas en cápitas).
// Los datos personales de estos tests son inventados.

/// <summary>Arma renglones de los dos txt respetando el layout de Jubilados.clw (JubiladosTxt y JUBILADOS2).</summary>
internal static class TxtJubilados
{
    static TxtJubilados() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static Encoding Ansi => Encoding.GetEncoding(1252);
    public static Encoding Oem => Encoding.GetEncoding(850);

    private static string C(string valor, int largo) => valor.PadRight(largo)[..largo];

    // JubiladosTxt: CUIL titular(11) CUIL jubilado(11) DNI(8) nombre(30) parentesco(2) RNOS(6)
    // importe(7) fecha nac. AAAAMMDD(8) marcas(1)(1)(1).
    public static string Capita(string cuilTitular, string cuilJubilado, string dni, string nombre,
        string parentesco, string importe, string fechaNac, string rnos = "123456", string marcas = "   ")
        => C(cuilTitular, 11) + C(cuilJubilado, 11) + C(dni, 8) + C(nombre, 30) + C(parentesco, 2)
           + C(rnos, 6) + C(importe, 7) + C(fechaNac, 8) + C(marcas, 3);

    // JUBILADOS2: beneficio(11) nombre(24) tipo doc(1) nro doc(8) concepto(6) suma haberes(11)
    // importe concepto(11) fecha impago(4) CUIL(11) fecha nac.(20) sexo(1).
    public static string Judicial(string beneficio, string nombre, string nroDoc, string importe,
        string cuil, string fechaNac, string tipoDoc = "4", string concepto = "322953",
        string sumaHaberes = "00084652651", string fechaImpago = "0226", string sexo = "M")
        => C(beneficio, 11) + C(nombre, 24) + C(tipoDoc, 1) + C(nroDoc, 8) + C(concepto, 6)
           + C(sumaHaberes, 11) + C(importe, 11) + C(fechaImpago, 4) + C(cuil, 11) + C(fechaNac, 20)
           + C(sexo, 1);

    public static byte[] Archivo(Encoding enc, string separador, params string[] renglones)
        => enc.GetBytes(string.Join(separador, renglones) + separador);
}

public class LeerCapitasTests
{
    private static readonly Dictionary<decimal, int> SinVinculos = new();

    [Fact]
    public void Titular_LeeCadaCampoDeSuPosicion()
    {
        // Sin este test, el usuario vería cápitas, DNI, fechas o nombres corridos de columna.
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n",
            TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEREZ JUAN CARLOS", "  ",
                "0012345", "19500315"));
        var filiales = new Dictionary<decimal, int> { [20111222339m] = 1203 };

        var r = LectorJubilados.LeerCapitas(txt, filiales);

        var f = Assert.Single(r.Filas);
        Assert.Empty(r.Avisos);
        Assert.Equal(0m, f.Beneficio);
        Assert.Equal(0, f.Parentesco);                       // parentesco en blanco = 0
        Assert.Equal(11122233m, f.NroDocumento);
        Assert.Equal("PEREZ JUAN CARLOS", f.ApellidoNombre); // sin espacios al final
        Assert.Equal(20111222339m, f.Cuil);
        Assert.Equal(123.45m, f.Capita);                     // importe / 100
        Assert.Equal(1203, f.Filial);
        Assert.False(f.Judicial);
    }

    [Fact]
    public void Familiar_LlevaElCuilDelTitular()
    {
        // Sin este test, el familiar quedaría con su propio CUIL y no se lo podría asociar al titular
        // (el Clarion graba jub:nCuil = JUB1:nCuilT en todos los renglones).
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n",
            TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEREZ JUAN", "00", "0010000", "19500315"),
            TxtJubilados.Capita("20111222339", "27444555666", "44455566", "GARCIA MARIA", "01", "0005000", "19520720"));

        var r = LectorJubilados.LeerCapitas(txt, SinVinculos);

        Assert.Equal(2, r.Filas.Count);
        var familiar = Assert.Single(r.Filas, f => f.Parentesco == 1);
        Assert.Equal(20111222339m, familiar.Cuil);
        Assert.Equal(44455566m, familiar.NroDocumento);
        Assert.Equal(50m, familiar.Capita);
    }

    [Fact]
    public void SinVinculoConJubilados_VaALaFilial100()
    {
        // Sin este test, el jubilado sin vínculo primario con el CUIT 99000000082 quedaría sin filial
        // y desaparecería de la distribución por filial (el Clarion usa 100 por defecto).
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n",
            TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEREZ JUAN", "00", "0010000", "19500315"));
        var filiales = new Dictionary<decimal, int> { [20999888777m] = 501 };

        var r = LectorJubilados.LeerCapitas(txt, filiales);

        Assert.Equal(100, Assert.Single(r.Filas).Filial);
    }

    [Fact]
    public void NulosYRenglonesVacios_SeIgnoranSinAviso()
    {
        // Sin este test, el relleno con \0 o las líneas en blanco del txt generarían filas basura o avisos falsos.
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\n",
            TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEREZ JUAN", "00", "0010000", "19500315") + "\0\0\0\0",
            "",
            "      ",
            "\0\0\0",
            TxtJubilados.Capita("20333444559", "20333444559", "33344455", "LOPEZ PEDRO", "00", "0020000", "19480101"));

        var r = LectorJubilados.LeerCapitas(txt, SinVinculos);

        Assert.Equal(2, r.Filas.Count);
        Assert.Empty(r.Avisos);
        Assert.Equal(100m, r.Filas.Single(f => f.Cuil == 20111222339m).Capita);
        Assert.Equal(200m, r.Filas.Single(f => f.Cuil == 20333444559m).Capita);
    }

    [Fact]
    public void RenglonCorto_SeCompletaConEspacios()
    {
        // Sin este test, un renglón al que le cortaron los blancos finales (sin fecha ni marcas)
        // haría fallar la carga o se perdería el jubilado.
        var corto = TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEREZ JUAN", "00", "0010000", "")[..75];
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n", corto);

        var r = LectorJubilados.LeerCapitas(txt, SinVinculos);

        var f = Assert.Single(r.Filas);
        Assert.Equal(100m, f.Capita);
        Assert.Null(f.FechaNacimiento);
    }

    [Fact]
    public void CuilTitularNoNumerico_AvisaYSaltea()
    {
        // Sin este test, un renglón con el CUIL roto entraría con CUIL 0 o cortaría la carga del resto.
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n",
            TxtJubilados.Capita("2011122233X", "20111222339", "11122233", "PEREZ JUAN", "00", "0010000", "19500315"),
            TxtJubilados.Capita("20333444559", "20333444559", "33344455", "LOPEZ PEDRO", "00", "0020000", "19480101"));

        var r = LectorJubilados.LeerCapitas(txt, SinVinculos);

        Assert.Equal(20333444559m, Assert.Single(r.Filas).Cuil);
        Assert.Single(r.Avisos);
    }

    [Fact]
    public void MismoParentescoYDni_TomaElPrimeroYAvisa()
    {
        // Sin este test, una cápita duplicada se cobraría dos veces en el total de la filial
        // (el Clarion rechazaba el segundo por clave duplicada con "Error Insertando" y seguía).
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n",
            TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEREZ JUAN", "00", "0010000", "19500315"),
            TxtJubilados.Capita("20999888777", "20999888777", "11122233", "PEREZ JUAN", "00", "0030000", "19500315"),
            TxtJubilados.Capita("20333444559", "20333444559", "33344455", "LOPEZ PEDRO", "00", "0020000", "19480101"));

        var r = LectorJubilados.LeerCapitas(txt, SinVinculos);

        Assert.Equal(2, r.Filas.Count);
        var primero = Assert.Single(r.Filas, f => f.NroDocumento == 11122233m);
        Assert.Equal(20111222339m, primero.Cuil);
        Assert.Equal(100m, primero.Capita);
        Assert.Single(r.Avisos);
    }

    [Fact]
    public void MismoParentescoDistintoDni_NoEsDuplicado()
    {
        // Sin este test, el segundo hijo de un titular se perdería por tomar como clave solo CUIL y parentesco.
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n",
            TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEREZ JUAN", "00", "0010000", "19500315"),
            TxtJubilados.Capita("20111222339", "20555666778", "55566677", "PEREZ HIJO UNO", "03", "0005000", "19800101"),
            TxtJubilados.Capita("20111222339", "20666777889", "66677788", "PEREZ HIJO DOS", "03", "0005000", "19820101"));

        var r = LectorJubilados.LeerCapitas(txt, SinVinculos);

        Assert.Equal(3, r.Filas.Count);
        Assert.Empty(r.Avisos);
    }

    [Fact]
    public void FechaNacimientoYEdad_SiempreNulasAunqueVengaFechaValida()
    {
        // Sin este test, la tabla de jubilados quedaría con fechas de nacimiento y edades que el Clarion
        // nunca grabó en las cápitas: hace Format(JUB1:FecNac, @d6) y en WebDB.jubilados todas las filas
        // de cápitas tienen dFechaNacimiento NULL (SELECT del 22/12/2026); la edad basura del Clarion
        // (199 en 2026) se decidió no copiarla (Aldo, 22/12/2026).
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n",
            TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEREZ JUAN", "00", "0010000", "19500315"));

        var r = LectorJubilados.LeerCapitas(txt, SinVinculos);

        var f = Assert.Single(r.Filas);
        Assert.Null(f.FechaNacimiento);
        Assert.Null(f.Edad);
        Assert.Empty(r.Avisos);
    }

    [Fact]
    public void ImporteNoNumerico_EsCero()
    {
        // Sin este test, un importe ilegible cortaría la carga en vez de dejar la cápita en 0.
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n",
            TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEREZ JUAN", "00", "12A45  ", "19500315"));

        var r = LectorJubilados.LeerCapitas(txt, SinVinculos);

        Assert.Equal(0m, Assert.Single(r.Filas).Capita);
    }

    [Fact]
    public void EnieYAcentos_SeLeenEnWindows1252()
    {
        // Sin este test, los apellidos con Ñ o acentos saldrían deformados en los listados.
        var txt = TxtJubilados.Archivo(TxtJubilados.Ansi, "\r\n",
            TxtJubilados.Capita("20111222339", "20111222339", "11122233", "PEÑALOZA JOSÉ MARÍA", "00", "0010000", "19500315"));

        var r = LectorJubilados.LeerCapitas(txt, SinVinculos);

        Assert.Equal("PEÑALOZA JOSÉ MARÍA", Assert.Single(r.Filas).ApellidoNombre);
    }
}

public class LeerJudicializadosTests
{
    private static readonly Dictionary<decimal, int> SinVinculos = new();
    private const string Periodo = "202612"; // período de la cápita, AAAAMM

    [Fact]
    public void LeeCadaCampoDeSuPosicion()
    {
        // Sin este test, el usuario vería beneficio, documento, cápita o fecha corridos de columna.
        var txt = TxtJubilados.Archivo(TxtJubilados.Oem, "\r\n",
            TxtJubilados.Judicial("14000000017", "GOMEZ ANA BEATRIZ", "11222333", "00004001396",
                "27112223334", "09.08.1955"));
        var filiales = new Dictionary<decimal, int> { [27112223334m] = 501 };

        var r = LectorJubilados.LeerJudicializados(txt, Periodo, filiales);

        var f = Assert.Single(r.Filas);
        Assert.Empty(r.Avisos);
        Assert.Equal(14000000017m, f.Beneficio);
        Assert.Equal(0, f.Parentesco);
        Assert.Equal(11222333m, f.NroDocumento);
        Assert.Equal(new DateTime(1955, 8, 9), f.FechaNacimiento); // dd.mm.aaaa
        Assert.Equal("GOMEZ ANA BEATRIZ", f.ApellidoNombre);
        Assert.Equal(27112223334m, f.Cuil);
        Assert.Equal(40013.96m, f.Capita);                         // importe concepto / 100
        Assert.Equal(501, f.Filial);
        Assert.True(f.Judicial);
    }

    [Fact]
    public void SinVinculoConJubilados_VaALaFilial100()
    {
        // Sin este test, el judicializado sin vínculo quedaría fuera de la distribución por filial.
        var txt = TxtJubilados.Archivo(TxtJubilados.Oem, "\r\n",
            TxtJubilados.Judicial("14000000017", "GOMEZ ANA", "11222333", "00004001396", "27112223334", "09.08.1955"));

        var r = LectorJubilados.LeerJudicializados(txt, Periodo, SinVinculos);

        Assert.Equal(100, Assert.Single(r.Filas).Filial);
    }

    [Fact]
    public void FormatoDelTxtReal_RellenoConNulosYCrLf()
    {
        // Sin este test, el txt tal como lo manda el organismo (renglones rellenos con \0 y sexo
        // pegado a la fecha) no se podría cargar.
        static string Real(string beneficio, string doc, string cuil, string fecha)
        {
            var hastaCuil = TxtJubilados.Judicial(beneficio, "APELLIDO INVENTADO", doc, "00004001396", cuil, "")[..87];
            return hastaCuil + fecha + "M  BBU" + new string('\0', 29);
        }
        var txt = TxtJubilados.Archivo(TxtJubilados.Oem, "\r\n",
            Real("14000000017", "11222333", "27112223334", "09.08.1955"),
            Real("14000000025", "22333444", "20223334445", "01.07.1974"),
            new string('\0', 10));

        var r = LectorJubilados.LeerJudicializados(txt, Periodo, SinVinculos);

        Assert.Equal(2, r.Filas.Count);
        Assert.Empty(r.Avisos);
        var segundo = Assert.Single(r.Filas, f => f.Cuil == 20223334445m);
        Assert.Equal(new DateTime(1974, 7, 1), segundo.FechaNacimiento);
        Assert.Equal("APELLIDO INVENTADO", segundo.ApellidoNombre);
        Assert.Equal(40013.96m, segundo.Capita);
    }

    [Fact]
    public void CuilNoNumerico_AvisaYSaltea()
    {
        // Sin este test, un judicializado con el CUIL roto entraría con CUIL 0 o cortaría la carga.
        var txt = TxtJubilados.Archivo(TxtJubilados.Oem, "\r\n",
            TxtJubilados.Judicial("14000000017", "GOMEZ ANA", "11222333", "00004001396", "           ", "09.08.1955"),
            TxtJubilados.Judicial("14000000025", "RUIZ PABLO", "22333444", "00000010000", "20223334445", "01.07.1974"));

        var r = LectorJubilados.LeerJudicializados(txt, Periodo, SinVinculos);

        Assert.Equal(20223334445m, Assert.Single(r.Filas).Cuil);
        Assert.Single(r.Avisos);
    }

    [Fact]
    public void CuilRepetido_TomaElPrimeroAvisaCadaRepetidoYSigue()
    {
        // Sin este test, el usuario perdería a los judicializados que vienen después de un CUIL repetido
        // (el Clarion cortaba con "Registros existentes"; el área decidió seguir e informar)
        // o cobraría dos veces la misma cápita.
        var txt = TxtJubilados.Archivo(TxtJubilados.Oem, "\r\n",
            TxtJubilados.Judicial("14000000017", "GOMEZ ANA", "11222333", "00000010000", "27112223334", "09.08.1955"),
            TxtJubilados.Judicial("14000000033", "GOMEZ ANA", "11222333", "00000020000", "27112223334", "09.08.1955"),
            TxtJubilados.Judicial("14000000041", "GOMEZ ANA", "11222333", "00000030000", "27112223334", "09.08.1955"),
            TxtJubilados.Judicial("14000000025", "RUIZ PABLO", "22333444", "00000040000", "20223334445", "01.07.1974"));

        var r = LectorJubilados.LeerJudicializados(txt, Periodo, SinVinculos);

        Assert.Equal(2, r.Filas.Count);
        var gomez = Assert.Single(r.Filas, f => f.Cuil == 27112223334m);
        Assert.Equal(14000000017m, gomez.Beneficio);
        Assert.Equal(100m, gomez.Capita);
        Assert.Contains(r.Filas, f => f.Cuil == 20223334445m);
        Assert.Equal(2, r.Avisos.Count);
    }

    [Theory]
    [InlineData("31.02.1955")] // 31 de febrero
    [InlineData("09.13.1955")] // mes 13
    [InlineData("          ")]
    [InlineData("XX.YY.ZZZZ")]
    public void FechaInvalida_FechaYEdadQuedanNulas(string fecha)
    {
        // Sin este test, una fecha de nacimiento mal informada cortaría la carga o inventaría
        // una fecha o una edad.
        var txt = TxtJubilados.Archivo(TxtJubilados.Oem, "\r\n",
            TxtJubilados.Judicial("14000000017", "GOMEZ ANA", "11222333", "00004001396", "27112223334", fecha));

        var r = LectorJubilados.LeerJudicializados(txt, Periodo, SinVinculos);

        var f = Assert.Single(r.Filas);
        Assert.Null(f.FechaNacimiento);
        Assert.Null(f.Edad);
    }

    [Theory]
    [InlineData("202612", "26.08.1957", 68)]
    [InlineData("202612", "23.04.1962", 63)]
    [InlineData("202601", "24.10.1950", 75)]
    [InlineData("202612", "01.01.2025", 0)]    // borde inferior del rango
    [InlineData("202612", "15.06.1770", 255)]  // borde superior del rango
    public void Edad_AnioDelPeriodoMenosAnioDeNacimientoMenosUno(string periodo, string fecha, int esperada)
    {
        // Sin este test, la tabla de jubilados quedaría con una edad distinta de la que graba hoy el Clarion
        // (jubilados009 compara el mes como texto contra número y siempre resta 1, sin mirar el mes de
        // nacimiento; 336 de 336 filas reales de WebDB.jubilados cumplen esta fórmula).
        var txt = TxtJubilados.Archivo(TxtJubilados.Oem, "\r\n",
            TxtJubilados.Judicial("14000000017", "GOMEZ ANA", "11222333", "00004001396", "27112223334", fecha));

        var r = LectorJubilados.LeerJudicializados(txt, periodo, SinVinculos);

        Assert.Equal(esperada, Assert.Single(r.Filas).Edad);
    }

    [Theory]
    [InlineData("01.01.2026")] // 2026 - 2026 - 1 = -1
    [InlineData("31.12.2030")] // nacimiento posterior al período
    [InlineData("15.06.1769")] // 2026 - 1769 - 1 = 256
    public void EdadFueraDe0A255_QuedaNula(string fecha)
    {
        // Sin este test, una fecha de nacimiento absurda grabaría una edad negativa o que no entra en el
        // campo nEdad (BYTE en el Clarion), o haría fallar la carga.
        var txt = TxtJubilados.Archivo(TxtJubilados.Oem, "\r\n",
            TxtJubilados.Judicial("14000000017", "GOMEZ ANA", "11222333", "00004001396", "27112223334", fecha));

        var r = LectorJubilados.LeerJudicializados(txt, Periodo, SinVinculos);

        var f = Assert.Single(r.Filas);
        Assert.Null(f.Edad);
        Assert.Equal(14000000017m, f.Beneficio); // el judicializado se carga igual
    }

    [Fact]
    public void EnieYAcentos_SeLeenEnOem850()
    {
        // Sin este test, los apellidos con Ñ o acentos del txt de judicializados (OEM) saldrían deformados.
        var txt = TxtJubilados.Archivo(TxtJubilados.Oem, "\r\n",
            TxtJubilados.Judicial("14000000017", "MUÑOZ JOSÉ", "11222333", "00004001396", "27112223334", "09.08.1955"));

        var r = LectorJubilados.LeerJudicializados(txt, Periodo, SinVinculos);

        Assert.Equal("MUÑOZ JOSÉ", Assert.Single(r.Filas).ApellidoNombre);
    }
}

public class ListadoJubiladosTests
{
    private static FilaJubilado Fila(decimal cuil, int parentesco, decimal capita, int filial, bool judicial = false)
        => new(judicial ? 14000000017m : 0m, parentesco, cuil % 100000000m, null, "INVENTADO", cuil, capita, filial, judicial);

    private static ListadoJubilados Listado(IReadOnlyList<FilaJubilado> filas, Dictionary<int, string>? desc = null)
        => new()
        {
            Periodo = "202612",
            Filas = filas,
            DescripcionFilial = desc ?? new Dictionary<int, string>(),
        };

    [Fact]
    public void PorFilial_OrdenaPorFilialCuilYParentescoYTotaliza()
    {
        // Sin este test, la distribución por filial saldría desordenada o con totales que no cierran
        // contra el total de la rendición (Clarion: índice Ix_Filial = filial, CUIL, parentesco).
        var filas = new[]
        {
            Fila(20300000003m, 1, 10m, 1203),
            Fila(20300000003m, 0, 20m, 1203),
            Fila(20100000001m, 0, 30m, 1203, judicial: true),
            Fila(20200000002m, 0, 40m, 100),
            Fila(20400000004m, 0, 50m, 501),
            Fila(20100000001m, 2, 5m, 501),
        };

        var grupos = Listado(filas).PorFilial();

        Assert.Equal(new[] { 100, 501, 1203 }, grupos.Select(g => g.Filial));
        var g1203 = grupos[2];
        Assert.Equal(
            new[] { (20100000001m, 0), (20300000003m, 0), (20300000003m, 1) },
            g1203.Filas.Select(f => (f.Cuil, f.Parentesco)));
        Assert.Equal(60m, g1203.Total);
        Assert.Equal(40m, grupos[0].Total);
        Assert.Equal(55m, grupos[1].Total);
        Assert.Equal(new[] { 20100000001m, 20400000004m }, grupos[1].Filas.Select(f => f.Cuil));
    }

    [Fact]
    public void Total_SumaCapitasYJudicializados()
    {
        // Sin este test, el "Total Rendición" no incluiría alguna de las dos cargas.
        var filas = new[]
        {
            Fila(20100000001m, 0, 100.25m, 1203),
            Fila(20100000001m, 1, 50.50m, 1203),
            Fila(20200000002m, 0, 40013.96m, 100, judicial: true),
        };

        Assert.Equal(40164.71m, Listado(filas).Total);
    }

    [Fact]
    public void PorFilial_DescripcionPorLosDosPrimerosDigitos()
    {
        // Sin este test, el encabezado de cada filial mostraría otra filial o fallaría cuando no está en la tabla
        // (el Clarion busca Filial con los 2 primeros dígitos y, si no la encuentra, la deja en blanco).
        var filas = new[]
        {
            Fila(20100000001m, 0, 1m, 1203),
            Fila(20200000002m, 0, 1m, 501),
            Fila(20300000003m, 0, 1m, 100),
        };
        var desc = new Dictionary<int, string> { [12] = "FILIAL DOCE", [5] = "FILIAL CINCO" };

        var grupos = Listado(filas, desc).PorFilial();

        Assert.Equal("", grupos.Single(g => g.Filial == 100).Descripcion);
        Assert.Equal("FILIAL CINCO", grupos.Single(g => g.Filial == 501).Descripcion);
        Assert.Equal("FILIAL DOCE", grupos.Single(g => g.Filial == 1203).Descripcion);
    }

    [Fact]
    public void Titulo_LlevaElPeriodoComoAnioBarraMes()
    {
        // Sin este test, el listado saldría sin el período o con un formato distinto al del Clarion.
        Assert.Equal("LIQUIDACION DE CAPITAS DE JUBILADOS 2026/12", Listado([]).Titulo);
    }
}

public class TitularesDelArchivoTests
{
    [Fact]
    public void SoloParentesco0_EnOrdenRecibido_ConCapitaComoMarca()
    {
        // Sin este test, un familiar se trataría como titular en el 017, o un titular con cápita 0
        // quedaría como si tuviera aportes.
        var filas = new[]
        {
            new FilaJubilado(0m, 0, 33344455m, null, "C", 20333444559m, 100m, 100, false),
            new FilaJubilado(0m, 1, 44455566m, null, "C FAM", 20333444559m, 50m, 100, false),
            new FilaJubilado(0m, 0, 11122233m, null, "A", 20111222339m, 0m, 1203, false),
            new FilaJubilado(14000000017m, 0, 22233344m, null, "B", 27222333444m, 40013.96m, 501, true),
        };

        var titulares = ReglasJubilados.TitularesDelArchivo(filas);

        Assert.Equal(
            new[] { (20333444559m, true), (20111222339m, false), (27222333444m, true) },
            titulares.Select(t => (t.Cuil, t.Capita)));
    }
}
