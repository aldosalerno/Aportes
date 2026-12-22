namespace Aportes.Dominio.Reglas;

public sealed record DecisionDomestico(int SrTitular, int SrFamiliar, bool TitularPaga, int FamiliaresPagos);

public static class ReglasPersonalDomestico
{
    public static DecisionDomestico Decidir(
        string? maxPeriodoTodosLosConceptos,
        IReadOnlyList<(string Periodo, string Concepto)> aportesDelMax,
        int cantidadFamiliares,
        DateTime hoy)
    {
        var periodo = Periodo.Parsear(maxPeriodoTodosLosConceptos);
        var vigente = ReglasVigencia.DomesticoVigente(periodo, hoy);
        var fTitular = false;
        var cFamiliar = 0;

        if (vigente)
        {
            foreach (var ap in aportesDelMax)
            {
                var c = (ap.Concepto ?? "").Trim().ToUpperInvariant();
                if (c == "O02")
                {
                    fTitular = true;
                }
                else if (c == "O16")
                {
                    cFamiliar++;
                }
            }
        }

        if (!fTitular)
        {
            return new DecisionDomestico(Sr.DomesticoSinCobertura, Sr.DomesticoSinCobertura, false, cFamiliar);
        }

        var pagaTodos = cFamiliar >= cantidadFamiliares;
        if (pagaTodos)
        {
            return new DecisionDomestico(Sr.DomesticoCubierto, Sr.DomesticoCubierto, true, cFamiliar);
        }

        return new DecisionDomestico(Sr.DomesticoCubierto, Sr.DomesticoSinCobertura, true, cFamiliar);
    }

    /// <summary>
    /// Regla general (06/11/2026). El Clarion, al dejar familiares en 44, pisaba también los que
    /// estaban en 30, 32, 50 y 52 y los dados de baja.
    /// </summary>
    public static bool TocarFamiliar(int srFamiliar) => Sr.EsModificable(srFamiliar);
}
