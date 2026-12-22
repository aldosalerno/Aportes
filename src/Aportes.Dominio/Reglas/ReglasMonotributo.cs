namespace Aportes.Dominio.Reglas;

public enum MarcaPagoMono
{
    Desconocida = 0,
    Correctos = 1,
    InsuficienteGrupo = 2,
    SinAportes = 3
}

public sealed record DecisionMonotributo(
    int? SrTitular,
    int SrFamiliar,
    bool Hueco,
    bool Tocar);

public static class ReglasMonotributo
{
    public static MarcaPagoMono ParsearMarca(string? estado)
    {
        var t = (estado ?? "").Trim();
        if (t == "1")
        {
            return MarcaPagoMono.Correctos;
        }

        if (t == "2")
        {
            return MarcaPagoMono.InsuficienteGrupo;
        }

        if (t == "3")
        {
            return MarcaPagoMono.SinAportes;
        }

        return MarcaPagoMono.Desconocida;
    }

    public static bool HayHueco(Periodo alta, Periodo corte, IReadOnlyList<Periodo> pagos)
    {
        var set = pagos.Select(p => p.Aaaamm).ToHashSet();
        var cursor = alta;
        while (cursor <= corte)
        {
            if (!set.Contains(cursor.Aaaamm))
            {
                return true;
            }

            cursor = cursor.Siguiente();
        }

        return pagos.Count == 0;
    }

    public static DecisionMonotributo Decidir(
        int srActual,
        DateTime fechaIngresoVinculo,
        Periodo alta,
        Periodo corte,
        IReadOnlyList<(Periodo Periodo, string? Estado)> pagos,
        bool hayAporteSeo,
        DateTime hoy)
    {
        var periodos = pagos.Select(p => p.Periodo).ToList();
        var hueco = HayHueco(alta, corte, periodos) || periodos.Count == 0;
        var ultimo = pagos.OrderBy(p => p.Periodo).LastOrDefault();
        var marca = ParsearMarca(ultimo.Estado);

        if (hueco || marca == MarcaPagoMono.SinAportes)
        {
            return new DecisionMonotributo(Sr.MonotributoSinCobertura, Sr.MonotributoSinCobertura, true, true);
        }

        if (marca == MarcaPagoMono.Desconocida)
        {
            return new DecisionMonotributo(null, srActual, false, false);
        }

        var srTitular = srActual;
        if (srActual == Sr.MonotributoExAdherente)
        {
            var seisMeses = fechaIngresoVinculo.Date.AddMonths(6);
            srTitular = hoy.Date >= seisMeses ? Sr.MonotributoCubierto : Sr.MonotributoExAdherente;
        }
        else
        {
            srTitular = Sr.MonotributoCubierto;
        }

        if (marca == MarcaPagoMono.InsuficienteGrupo && !hayAporteSeo)
        {
            return new DecisionMonotributo(srTitular, Sr.MonotributoSinCobertura, false, true);
        }

        return new DecisionMonotributo(srTitular, srTitular, false, true);
    }

    /// <summary>
    /// Regla general (06/11/2026). El Clarion, al pasar a 41 por hueco o marca 3, pisaba también los
    /// familiares en 30, 32, 50 y 52 y los dados de baja.
    /// </summary>
    public static bool TocarFamiliar(int srFamiliar) => Sr.EsModificable(srFamiliar);
}
