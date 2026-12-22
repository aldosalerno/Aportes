using System.Globalization;
using Aportes.Dominio;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Aportes.Web;

/// <summary>
/// Los dos listados del Clarion Jubilados.exe, en PDF: Distribución Filiales (jubilados004.clw, oficio,
/// una hoja por filial con su total y el Total Rendición al final) y Totales Por Filial (jubilados005.clw, carta).
/// </summary>
public static class ListadoJubiladosPdf
{
    private static readonly CultureInfo Ar = CultureInfo.GetCultureInfo("es-AR");

    static ListadoJubiladosPdf() => QuestPDF.Settings.License = LicenseType.Community;

    public static byte[] DistribucionFiliales(ListadoJubilados listado, bool simulado)
    {
        var grupos = listado.PorFilial();
        return Document.Create(doc =>
        {
            for (var i = 0; i < grupos.Count; i++)
            {
                var g = grupos[i];
                var ultimo = i == grupos.Count - 1;
                doc.Page(page =>
                {
                    page.Size(PageSizes.Legal);
                    page.Margin(36);
                    page.DefaultTextStyle(x => x.FontSize(8));

                    page.Header().Column(h =>
                    {
                        h.Item().AlignCenter().Text(listado.Titulo).Bold().FontSize(16);
                        if (simulado)
                            h.Item().AlignCenter().Text("Simulación: no se grabó en la base.").FontSize(9).FontColor("#b7791f");
                        h.Item().PaddingTop(6).Text(t =>
                        {
                            t.Span("Filial: ").FontSize(12);
                            t.Span(TextoFilial(g.Filial) + "   " + g.Descripcion).FontSize(12);
                        });
                    });

                    page.Content().PaddingTop(6).Column(contenido =>
                    {
                    contenido.Item().Table(tabla =>
                    {
                        tabla.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(80);
                            c.ConstantColumn(80);
                            c.ConstantColumn(40);
                            c.RelativeColumn();
                            c.ConstantColumn(60);
                            c.ConstantColumn(70);
                        });

                        tabla.Header(e =>
                        {
                            Titulo(e.Cell(), "Beneficio", derecha: true);
                            Titulo(e.Cell(), "Cuil", derecha: true);
                            Titulo(e.Cell(), "Parent.", derecha: true);
                            Titulo(e.Cell(), "Nombre", derecha: false);
                            Titulo(e.Cell(), "Fec. Nac.", derecha: true);
                            Titulo(e.Cell(), "Cápita", derecha: true);
                        });

                        foreach (var f in g.Filas)
                        {
                            tabla.Cell().AlignRight().Text(f.Beneficio.ToString("0"));
                            tabla.Cell().AlignRight().Text(TextoCuil(f.Cuil));
                            tabla.Cell().AlignRight().Text(f.Parentesco.ToString());
                            tabla.Cell().PaddingLeft(6).Text(f.ApellidoNombre);
                            tabla.Cell().AlignRight().Text(f.FechaNacimiento?.ToString("dd/MM/yyyy") ?? "");
                            tabla.Cell().AlignRight().Text(f.Capita.ToString("N2", Ar));
                        }
                    });

                    // Pie del grupo, una sola vez al terminar la filial (no en cada hoja).
                    contenido.Item().PaddingTop(4).LineHorizontal(1);
                    contenido.Item().AlignRight().Text(t =>
                    {
                        t.Span("Total Filial:  ").FontSize(12).Bold();
                        t.Span(Moneda(g.Total)).FontSize(12).Bold();
                    });
                    if (ultimo)
                    {
                        contenido.Item().PaddingTop(6).AlignRight().Text(t =>
                        {
                            t.Span("Total Rendición:  ").FontSize(12);
                            t.Span(Moneda(listado.Total)).FontSize(12);
                        });
                    }
                    });
                });
            }
        }).GeneratePdf();
    }

    public static byte[] TotalesPorFilial(ListadoJubilados listado, bool simulado)
        => Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.Letter);
            page.Margin(40);
            page.DefaultTextStyle(x => x.FontSize(12));

            page.Header().Column(h =>
            {
                h.Item().AlignCenter().Text(listado.Titulo).Bold().Underline().FontSize(14);
                if (simulado)
                    h.Item().AlignCenter().Text("Simulación: no se grabó en la base.").FontSize(9).FontColor("#b7791f");
                h.Item().PaddingTop(8).Text("TOTALES POR FILIAL").Bold();
                h.Item().PaddingTop(4).LineHorizontal(1);
            });

            page.Content().PaddingTop(4).Table(tabla =>
            {
                tabla.ColumnsDefinition(c =>
                {
                    c.ConstantColumn(90);
                    c.RelativeColumn();
                    c.ConstantColumn(130);
                });

                foreach (var g in listado.PorFilial())
                {
                    tabla.Cell().Text("Filial: " + TextoFilial(g.Filial)).Bold();
                    tabla.Cell().Text(g.Descripcion);
                    tabla.Cell().AlignRight().Text(Moneda(g.Total)).Bold();
                }

                tabla.Cell().ColumnSpan(3).PaddingTop(4).LineHorizontal(1);
                tabla.Cell();
                tabla.Cell().AlignRight().PaddingRight(10).Text("Total:").Bold();
                tabla.Cell().AlignRight().Text(Moneda(listado.Total)).Bold();
            });
        })).GeneratePdf();

    private static void Titulo(IContainer celda, string texto, bool derecha)
    {
        var c = celda.BorderBottom(1).PaddingBottom(2);
        (derecha ? c.AlignRight() : c.PaddingLeft(6)).Text(texto).FontSize(10);
    }

    // Filial y centro como en el Clarion (@p##.##p): 801 se muestra 08.01.
    private static string TextoFilial(int filial) => (filial / 100).ToString("00") + "." + (filial % 100).ToString("00");

    private static string TextoCuil(decimal cuil)
    {
        var t = cuil.ToString("00000000000");
        return t.Length == 11 ? t[..2] + "-" + t[2..10] + "-" + t[10..] : t;
    }

    private static string Moneda(decimal valor) => "$ " + valor.ToString("N2", Ar);
}
