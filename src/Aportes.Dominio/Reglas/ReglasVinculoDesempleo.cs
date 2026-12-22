namespace Aportes.Dominio.Reglas;

/// <summary>
/// Proceso 036, nuevo (decisión del área, 24/11/2026): carga ANSES como vínculo principal a quien cobra
/// desempleo y tiene otro principal. No existe en el Clarion.
/// </summary>
public static class ReglasVinculoDesempleo
{
    public const int ClaseAnses = 5;

    /// <summary>
    /// Cápita vigente: del mes en curso o del anterior (las cápitas llegan después del 002). Con una
    /// cápita más vieja no entra.
    /// </summary>
    public static (string Actual, string Anterior) PeriodosVigentes(DateTime hoy)
    {
        var actual = Periodo.De(hoy);
        return (actual.Aaaamm, actual.MasMeses(-1).Aaaamm);
    }

    /// <summary>
    /// Sucursal de ANSES de la misma filial que el principal actual. En las filiales con dos sucursales
    /// (centro 0 y 1) se toma la del mismo centro; si ninguna coincide, la de número menor. Null: ANSES
    /// no tiene sucursal en esa filial (no se carga y se informa).
    /// </summary>
    public static SucursalAnses? Sucursal(IEnumerable<SucursalAnses> sucursales, int filial, int centro)
        => sucursales
            .Where(s => s.Filial == filial)
            .OrderBy(s => s.Centro == centro ? 0 : 1)
            .ThenBy(s => s.Sucursal)
            .FirstOrDefault();
}

public sealed record SucursalAnses(int Sucursal, int Filial, int Centro);
