using Aportes.Dominio;
using ClosedXML.Excel;

namespace Aportes.Web;

/// <summary>
/// Listado de una simulación para el área: hoja "Casos" (una fila por CUIL y dato, filtrable)
/// y hoja "Registro" (el mismo texto que se ve en pantalla). Si el proceso anota filas por persona
/// (el 002), la hoja "Casos" muestra SR Actual, Tope Actual, SR Nueva y Tope Nueva.
/// </summary>
public static class ListadoExcel
{
    private const int FilaTitulos = 6;

    public static byte[] Generar(ResultadoProceso r, DateTime inicio, string? periodoCorte)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.Worksheets.Add("Casos");
        var porPersona = r.Casos.Any(c => c.Situacion is not null);

        hoja.Cell(1, 1).Value = r.Nombre + " — simulación (no se escribió en la base)";
        hoja.Cell(1, 1).Style.Font.Bold = true;
        hoja.Cell(1, 1).Style.Font.FontSize = 13;
        hoja.Cell(2, 1).Value = "Corrida: " + inicio.ToString("dd/MM/yyyy HH:mm")
            + (string.IsNullOrWhiteSpace(periodoCorte) ? "" : " · Período de corte: " + periodoCorte);
        hoja.Cell(3, 1).Value = $"Leídos {r.Leidos:N0} · Modificados {r.Modificados:N0} · Familiares {r.Familiares:N0} · "
            + $"Altas {r.Altas:N0} · Omitidos {r.Omitidos:N0} · Errores {r.Errores:N0} · Casos en el listado {r.Casos.Count:N0}";
        hoja.Cell(4, 1).Value = porPersona
            ? "Una fila por persona: el titular y cada familiar que cambia. Actual: cómo está hoy. Nueva: cómo quedaría. "
                + "Tope vacía: sin fecha tope."
            : "Evaluaciones mayor que 1: el CUIL apareció más de una vez en la corrida (por ejemplo, varios CUIT). "
                + "La fila muestra cómo queda al final de la corrida: Actual es el valor de antes de correr y Nuevo el de la última evaluación.";
        hoja.Range(2, 1, 4, 1).Style.Font.FontColor = XLColor.FromHtml("#5c6b7a");

        var (titulos, ultimaFila) = porPersona ? FilasPorPersona(hoja, r) : FilasPorDato(hoja, r);

        var encabezado = hoja.Range(FilaTitulos, 1, FilaTitulos, titulos);
        encabezado.Style.Font.Bold = true;
        encabezado.Style.Font.FontColor = XLColor.White;
        encabezado.Style.Fill.BackgroundColor = XLColor.FromHtml("#005596");

        hoja.Range(FilaTitulos, 1, ultimaFila, titulos).SetAutoFilter();
        hoja.Columns(1, titulos).AdjustToContents(FilaTitulos, ultimaFila);
        hoja.SheetView.FreezeRows(FilaTitulos);

        var registro = libro.Worksheets.Add("Registro");
        for (var i = 0; i < r.Lineas.Count; i++)
            registro.Cell(i + 1, 1).Value = r.Lineas[i];
        registro.Column(1).Width = 140;

        using var ms = new MemoryStream();
        libro.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>Formato general: una fila por CUIL y dato, con Actual y Nuevo.</summary>
    private static (int Titulos, int UltimaFila) FilasPorDato(IXLWorksheet hoja, ResultadoProceso r)
    {
        var conCuit = r.Casos.Any(c => c.Cuit is not null);
        var titulos = new List<string> { "CUIL" };
        if (conCuit)
            titulos.Add("CUIT");
        titulos.AddRange(["Dato", "Actual", "Nuevo", "Cambia", "Motivo", "Evaluaciones"]);
        EscribirTitulos(hoja, titulos);

        var fila = FilaTitulos + 1;
        foreach (var c in r.Casos)
        {
            var col = 1;
            hoja.Cell(fila, col++).Value = c.Cuil;
            if (conCuit)
                hoja.Cell(fila, col++).Value = c.Cuit is { } cuit ? cuit : Blank.Value;
            hoja.Cell(fila, col++).Value = c.Dato;
            hoja.Cell(fila, col++).Value = Valor(c.Actual);
            hoja.Cell(fila, col++).Value = Valor(c.Nuevo);
            hoja.Cell(fila, col++).Value = c.Cambia ? "Sí" : "No";
            hoja.Cell(fila, col++).Value = c.Motivo;
            hoja.Cell(fila, col).Value = c.Evaluaciones;
            fila++;
        }

        var ultimaFila = Math.Max(fila - 1, FilaTitulos);
        hoja.Range(FilaTitulos + 1, 1, ultimaFila, conCuit ? 2 : 1).Style.NumberFormat.Format = "0";
        return (titulos.Count, ultimaFila);
    }

    /// <summary>Formato por persona (002): titular primero y después sus familiares, por CUIL.</summary>
    private static (int Titulos, int UltimaFila) FilasPorPersona(IXLWorksheet hoja, ResultadoProceso r)
    {
        string[] titulos = ["CUIL", "CUIT", "Persona", "SR Actual", "Tope Actual", "SR Nueva", "Tope Nueva", "Verificar a mano", "Motivo"];
        EscribirTitulos(hoja, titulos);

        var fila = FilaTitulos + 1;
        foreach (var c in r.Casos
                     .Where(c => c.Situacion is not null)
                     .OrderBy(c => c.Cuil)
                     .ThenBy(c => c.Dato == "Titular" ? 0 : 1)
                     .ThenBy(c => c.Dato, StringComparer.Ordinal))
        {
            var s = c.Situacion!;
            hoja.Cell(fila, 1).Value = c.Cuil;
            hoja.Cell(fila, 2).Value = c.Cuit is { } cuit ? cuit : Blank.Value;
            hoja.Cell(fila, 3).Value = c.Dato;
            hoja.Cell(fila, 4).Value = s.SrActual;
            hoja.Cell(fila, 5).Value = s.TopeActual is { } ta ? ta.Date : Blank.Value;
            hoja.Cell(fila, 6).Value = s.SrNueva;
            hoja.Cell(fila, 7).Value = s.TopeNueva is { } tn ? tn.Date : Blank.Value;
            hoja.Cell(fila, 8).Value = s.VerificarAMano ? "Sí" : "No";
            hoja.Cell(fila, 9).Value = c.Motivo;
            fila++;
        }

        var ultimaFila = Math.Max(fila - 1, FilaTitulos);
        hoja.Range(FilaTitulos + 1, 1, ultimaFila, 2).Style.NumberFormat.Format = "0";
        hoja.Range(FilaTitulos + 1, 5, ultimaFila, 5).Style.DateFormat.Format = "dd/mm/yyyy";
        hoja.Range(FilaTitulos + 1, 7, ultimaFila, 7).Style.DateFormat.Format = "dd/mm/yyyy";
        return (titulos.Length, ultimaFila);
    }

    private static void EscribirTitulos(IXLWorksheet hoja, IReadOnlyList<string> titulos)
    {
        for (var i = 0; i < titulos.Count; i++)
            hoja.Cell(FilaTitulos, i + 1).Value = titulos[i];
    }

    // Situaciones y períodos como número (se filtran y ordenan bien); el resto como texto.
    private static XLCellValue Valor(string texto) =>
        long.TryParse(texto, out var n) ? n : texto;
}
