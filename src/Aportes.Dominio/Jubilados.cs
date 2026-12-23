using System.Globalization;
using System.Text;

namespace Aportes.Dominio;

/// <summary>
/// Un renglón de la carga de cápitas o de judicializados: lo que el Clarion <c>Jubilados.exe</c>
/// insertaba en <c>WebDB.Jubilados</c>. La web no graba: queda en memoria (decisión 22/12/2026).
/// </summary>
public sealed record FilaJubilado(
    decimal Beneficio,
    int Parentesco,
    decimal NroDocumento,
    DateTime? FechaNacimiento,
    string ApellidoNombre,
    decimal Cuil,
    decimal Capita,
    int Filial,
    bool Judicial,
    int? Edad = null);

/// <summary>
/// Lo que piden las pantallas de jubilados (pasos separados, como el Clarion): período AAAAMM y, en las
/// dos cargas, el txt (cápitas o judicializados). La actualización y los listados solo piden el período.
/// </summary>
public sealed record EntradaJubilados(string Periodo, byte[]? Txt);

public sealed class LecturaJubilados
{
    public List<FilaJubilado> Filas { get; } = [];
    public List<string> Avisos { get; } = [];
}

/// <summary>
/// Lee los dos txt del Clarion <c>Jubilados.exe</c>: cápitas (<c>jubilados002.clw</c>, archivo
/// <c>JubiladosTxt</c>, ANSI) y judicializados (<c>jubilados009.clw</c>, archivo <c>JUBILADOS2</c>, OEM).
/// Ancho fijo, un registro por renglón.
/// </summary>
public static class LectorJubilados
{
    /// <summary>Filial 01, centro 00: la que pone el Clarion si el CUIL no tiene vínculo primario con jubilados.</summary>
    public const int FilialSinVinculo = 100;

    static LectorJubilados() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static LecturaJubilados LeerCapitas(byte[] archivo, IReadOnlyDictionary<decimal, int> filialPorCuil)
    {
        var r = new LecturaJubilados();
        var claves = new HashSet<(int, decimal)>();
        var nro = 0;
        foreach (var l in Renglones(archivo, Encoding.GetEncoding(1252), 86))
        {
            nro++;
            if (l is null)
            {
                continue;
            }

            if (Numero(l.Substring(0, 11)) is not { } cuil)
            {
                r.Avisos.Add("Cápitas, renglón " + nro + ": CUIL del titular inválido (" + l.Substring(0, 11).Trim() + "). Se saltea.");
                continue;
            }

            var parentesco = (int)(Numero(l.Substring(60, 2)) ?? 0);
            var dni = Numero(l.Substring(22, 8)) ?? 0;
            if (!claves.Add((parentesco, dni)))
            {
                r.Avisos.Add("Cápitas, renglón " + nro + ": parentesco " + parentesco + " y documento " + dni.ToString("0")
                    + " repetidos (CUIL " + cuil.ToString("0") + "). Se toma el primero.");
                continue;
            }

            r.Filas.Add(new FilaJubilado(
                Beneficio: 0,
                Parentesco: parentesco,
                NroDocumento: dni,
                // El Clarion hace Format(FecNac, @d6) y en la tabla queda NULL (verificado el 22/12/2026).
                // La edad que graba es un valor fijo sin sentido (199 en 2026): no se copia.
                FechaNacimiento: null,
                ApellidoNombre: l.Substring(30, 30).TrimEnd(),
                Cuil: cuil,
                Capita: (Numero(l.Substring(68, 7)) ?? 0) / 100m,
                Filial: Filial(filialPorCuil, cuil),
                Judicial: false));
        }

        return r;
    }

    public static LecturaJubilados LeerJudicializados(byte[] archivo, string periodo, IReadOnlyDictionary<decimal, int> filialPorCuil)
    {
        var r = new LecturaJubilados();
        var cuiles = new HashSet<decimal>();
        var nro = 0;
        foreach (var l in Renglones(archivo, Encoding.GetEncoding(850), 110))
        {
            nro++;
            if (l is null)
            {
                continue;
            }

            if (Numero(l.Substring(76, 11)) is not { } cuil)
            {
                r.Avisos.Add("Judicializados, renglón " + nro + ": CUIL inválido (" + l.Substring(76, 11).Trim() + "). Se saltea.");
                continue;
            }

            if (!cuiles.Add(cuil))
            {
                r.Avisos.Add("Judicializados, renglón " + nro + ": CUIL " + cuil.ToString("0") + " repetido. Se toma el primero.");
                continue;
            }

            var f = l.Substring(87, 10);
            var nacimiento = Fecha(f.Substring(0, 2) + f.Substring(3, 2) + f.Substring(6, 4), "ddMMyyyy");
            r.Filas.Add(new FilaJubilado(
                Beneficio: Numero(l.Substring(0, 11)) ?? 0,
                Parentesco: 0,
                NroDocumento: Numero(l.Substring(36, 8)) ?? 0,
                FechaNacimiento: nacimiento,
                ApellidoNombre: l.Substring(11, 24).TrimEnd(),
                Cuil: cuil,
                Capita: (Numero(l.Substring(61, 11)) ?? 0) / 100m,
                Filial: Filial(filialPorCuil, cuil),
                Judicial: true,
                Edad: Edad(periodo, nacimiento)));
        }

        return r;
    }

    /// <summary>Renglones completados con espacios hasta <paramref name="largo"/>; null si está vacío.</summary>
    private static IEnumerable<string?> Renglones(byte[] archivo, Encoding codificacion, int largo)
    {
        var texto = codificacion.GetString(archivo).Replace("\0", "");
        foreach (var crudo in texto.Split('\n'))
        {
            var l = crudo.TrimEnd('\r');
            yield return string.IsNullOrWhiteSpace(l) ? null : l.PadRight(largo);
        }
    }

    private static decimal? Numero(string texto)
        => decimal.TryParse(texto.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;

    private static DateTime? Fecha(string texto, string formato)
        => DateTime.TryParseExact(texto, formato, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    /// <summary>
    /// Edad que graba el Clarion en judicializados: año del período - año de nacimiento - 1. El Clarion
    /// compara el mes del período como texto ("12" &gt;= 6 da falso) y por eso siempre resta 1, sin mirar
    /// el mes de nacimiento (336 de 336 filas reales cumplen la fórmula, 22/12/2026). Columna tinyint.
    /// </summary>
    private static int? Edad(string periodo, DateTime? nacimiento)
    {
        if (nacimiento is not { } n || periodo.Length < 4 || !int.TryParse(periodo[..4], out var anio))
        {
            return null;
        }

        var edad = anio - n.Year - 1;
        return edad is >= 0 and <= 255 ? edad : null;
    }

    private static int Filial(IReadOnlyDictionary<decimal, int> filialPorCuil, decimal cuil)
        => filialPorCuil.TryGetValue(cuil, out var f) ? f : FilialSinVinculo;
}

public sealed record GrupoFilial(int Filial, string Descripcion, IReadOnlyList<FilaJubilado> Filas, decimal Total);

/// <summary>
/// Datos de los dos listados del Clarion (<c>jubilados004.clw</c> Distribución Filiales y
/// <c>jubilados005.clw</c> Totales Por Filial): cápitas y judicializados juntos, por filial.
/// </summary>
public sealed class ListadoJubilados
{
    public required string Periodo { get; init; }
    public required IReadOnlyList<FilaJubilado> Filas { get; init; }

    /// <summary>Clave: número de filial de 2 dígitos. El Clarion busca la filial con centro 0.</summary>
    public required IReadOnlyDictionary<int, string> DescripcionFilial { get; init; }

    public string Titulo => "LIQUIDACION DE CAPITAS DE JUBILADOS " + Periodo[..4] + "/" + Periodo[4..];

    public decimal Total => Filas.Sum(f => f.Capita);

    public IReadOnlyList<GrupoFilial> PorFilial()
        => Filas
            .GroupBy(f => f.Filial)
            .OrderBy(g => g.Key)
            .Select(g => new GrupoFilial(
                g.Key,
                DescripcionFilial.TryGetValue(g.Key / 100, out var d) ? d : "",
                g.OrderBy(f => f.Cuil).ThenBy(f => f.Parentesco).ToList(),
                g.Sum(f => f.Capita)))
            .ToList();
}
