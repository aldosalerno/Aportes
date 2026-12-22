namespace Aportes.Dominio.Reglas;

public sealed record RecuentoAdherente(int CuotasPagas, int Impagas, string? UltPagoHistorial, string? UltPagoEnVentana);

public static class ReglasAdherentes
{
    public static RecuentoAdherente Contar(Periodo alta, Periodo corte, IReadOnlyList<Periodo> cuotas)
    {
        var ordenadas = cuotas.OrderBy(c => c).ToList();
        var pagadasEnVentana = new HashSet<string>(
            ordenadas.Where(c => c >= alta && c <= corte).Select(c => c.Aaaamm));

        var esperadas = 0;
        var pagas = 0;
        var cursor = alta;
        while (cursor <= corte)
        {
            esperadas++;
            if (pagadasEnVentana.Contains(cursor.Aaaamm))
            {
                pagas++;
            }

            cursor = cursor.Siguiente();
        }

        var ultHistorial = ordenadas.Count == 0 ? null : ordenadas[^1].Aaaamm;
        var ultVentana = ordenadas.LastOrDefault(c => c <= corte);
        var ultVentanaTxt = ordenadas.Any(c => c <= corte) ? ultVentana.Aaaamm : null;

        // Réplica del bug: el relleno mira la última cuota de TODO el historial.
        // Si esa última es posterior al corte, no rellena los huecos hasta el corte.
        var impagas = esperadas - pagas;
        var ultimaEsPosterior = ultHistorial is not null
            && Periodo.Parsear(ultHistorial) is { } u
            && u > corte;

        if (ultimaEsPosterior)
        {
            impagas = 0;
        }

        return new RecuentoAdherente(pagas, impagas, ultHistorial, ultVentanaTxt);
    }

    public static int SituacionDestino(int srActual, RecuentoAdherente recuento, out bool poneFechaTope)
    {
        poneFechaTope = false;
        if (recuento.CuotasPagas >= 1 && recuento.Impagas == 0)
        {
            return Sr.AdherenteAlDia;
        }

        if (recuento.CuotasPagas >= 1 && recuento.Impagas is 1 or 2)
        {
            if (srActual == Sr.AdherenteDeudaLeveAlt)
            {
                poneFechaTope = true;
                return Sr.AdherenteDeudaLeveAlt;
            }

            if (srActual == Sr.AdherenteAlDia || srActual == Sr.AdherenteDeudaLeve)
            {
                poneFechaTope = true;
            }

            return Sr.AdherenteDeudaLeve;
        }

        return Sr.AdherenteSinCobertura;
    }

    /// <summary>Regla general (06/11/2026). El Clarion no excluía 50 ni 52.</summary>
    public static bool TocarFamiliar(int srFamiliar) => Sr.EsModificable(srFamiliar);
}
