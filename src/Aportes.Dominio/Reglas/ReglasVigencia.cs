namespace Aportes.Dominio.Reglas;

public static class ReglasVigencia
{
    public const int MesesSwiss033 = 3;

    public static DateTime PrimerDiaMes(DateTime hoy) => new(hoy.Year, hoy.Month, 1);

    public static DateTime UltimoDiaMes(DateTime hoy)
        => new(hoy.Year, hoy.Month, DateTime.DaysInMonth(hoy.Year, hoy.Month));

    public static bool AporteVigente(Periodo? periodo, DateTime hoy, int meses)
    {
        if (periodo is null)
        {
            return false;
        }

        var vencimiento = periodo.Value.MasMeses(meses).PrimerDia;
        return vencimiento >= PrimerDiaMes(hoy);
    }

    /// <summary>029: DATE(mes+5, 1, año) contra el último día del mes en curso.</summary>
    public static bool DomesticoVigente(Periodo? periodo, DateTime hoy)
    {
        if (periodo is null)
        {
            return false;
        }

        var masCinco = periodo.Value.MasMeses(5).PrimerDia;
        return masCinco >= UltimoDiaMes(hoy);
    }

    /// <summary>027: corte = (hoy menos 30 días), mes de esa fecha.</summary>
    public static Periodo CorteMonotributo(DateTime hoy) => Periodo.De(hoy.Date.AddDays(-30));
}
