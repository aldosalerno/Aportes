namespace Aportes.Dominio.Reglas;

public static class ReglasAfiliadosConArt
{
    public static bool EntraAlUniverso(int sr) => sr <= 3;

    public static bool RequiereConfirmacion(int sr, bool primarioNoEspecial)
        => sr == Sr.Activo && primarioNoEspecial;

    /// <summary>Regla general (06/11/2026). El Clarion no excluía a los dados de baja.</summary>
    public static bool TocarFamiliar(int srFamiliar) => Sr.EsModificable(srFamiliar);
}

public static class ReglasSwissMedical
{
    public static bool Entra(int sr) => sr is Sr.SwissSinAportes or Sr.SwissConAportes;

    public static int Destino(bool aporteVigente)
        => aporteVigente ? Sr.SwissConAportes : Sr.SwissSinAportes;

    /// <summary>Regla general (06/11/2026). El Clarion no excluía 30, 32, 50 ni 52.</summary>
    public static bool TocarFamiliar(int srFamiliar) => Sr.EsModificable(srFamiliar);
}

public static class ReglasJubilados
{
    public static int DestinoEstaEnArchivo(bool tieneCapita)
        => tieneCapita ? Sr.Activo : Sr.SinAportes;

    public static int DestinoSalioDelArchivo() => Sr.SinAportes;

    /// <summary>
    /// Regla general (06/11/2026), en las dos pasadas. El Clarion, en la primera (vínculo de jubilados
    /// que salió del archivo), tocaba también familiares dados de baja.
    /// </summary>
    public static bool TocarFamiliar(int srFamiliar) => Sr.EsModificable(srFamiliar);

    /// <summary>Titulares de la carga (parentesco 0, cápitas y judicializados), como el WHERE nParentesco = 0 del Clarion.</summary>
    public static IReadOnlyList<(decimal Cuil, bool Capita)> TitularesDelArchivo(IEnumerable<FilaJubilado> filas)
        => filas.Where(f => f.Parentesco == 0).Select(f => (f.Cuil, f.Capita != 0m)).ToList();
}

public static class ReglasDesempleados
{
    public static int DestinoTitular(bool tieneCapita)
        => tieneCapita ? Sr.Activo : Sr.SinAportes;

    /// <summary>Regla general (06/11/2026). El Clarion no excluía a los dados de baja.</summary>
    public static bool TocarFamiliar(int srFamiliar) => Sr.EsModificable(srFamiliar);

    public static bool DarDeBajaFamiliar(bool titularConCapita, bool familiarConCapita)
        => titularConCapita && !familiarConCapita;
}

public static class ReglasUltPeriodo
{
    /// <summary>
    /// Decisión del área (16/11/2026). Padrón vacío (nulo, en blanco, 000000 o un valor que no es
    /// período): se completa con el período de AFIP. Padrón con período: solo si AFIP trae uno más
    /// nuevo. El Clarion dejaba afuera los nulos (el &lt;&gt; de SQL) y pisaba aunque AFIP fuera más viejo.
    /// </summary>
    public static string? PeriodoAGrabar(string? periodoAfip, string? sUltAportePadron)
    {
        var afip = Periodo.Parsear(periodoAfip);
        if (afip is null)
        {
            return null;
        }

        var padron = Periodo.Parsear(sUltAportePadron);
        return padron is null || afip.Value > padron.Value ? afip.Value.Aaaamm : null;
    }
}
