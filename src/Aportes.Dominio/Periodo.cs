namespace Aportes.Dominio;

/// <summary>
/// Período AAAAMM y aritmética compatible con Date() de Clarion (normaliza mes &gt; 12).
/// </summary>
public readonly struct Periodo : IEquatable<Periodo>, IComparable<Periodo>
{
    public int Anio { get; }
    public int Mes { get; }

    public Periodo(int anio, int mes)
    {
        if (anio < 1900 || anio > 2999)
        {
            throw new ArgumentOutOfRangeException(nameof(anio));
        }

        if (mes < 1 || mes > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(mes));
        }

        Anio = anio;
        Mes = mes;
    }

    public string Aaaamm => Anio.ToString("0000") + Mes.ToString("00");

    public DateTime PrimerDia => new(Anio, Mes, 1);

    public static Periodo De(DateTime fecha) => new(fecha.Year, fecha.Month);

    public static Periodo? Parsear(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        var digits = new string(texto.Where(char.IsDigit).ToArray());
        if (digits.Length < 6)
        {
            return null;
        }

        var p = digits[..6];
        if (!int.TryParse(p[..4], out var anio) || !int.TryParse(p.Substring(4, 2), out var mes))
        {
            return null;
        }

        if (mes < 1 || mes > 12 || anio < 1900 || anio > 2999)
        {
            return null;
        }

        return new Periodo(anio, mes);
    }

    public static bool EsVacio(string? texto)
        => string.IsNullOrWhiteSpace(texto) || texto.Trim() is "000000";

    /// <summary>Clarion Date(Month(x) + n, 1, Year(x)): el motor normaliza meses 13+.</summary>
    public Periodo MasMeses(int meses) => De(PrimerDia.AddMonths(meses));

    public Periodo Siguiente() => MasMeses(1);

    public bool Equals(Periodo other) => Anio == other.Anio && Mes == other.Mes;

    public override bool Equals(object? obj) => obj is Periodo other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Anio, Mes);

    public int CompareTo(Periodo other) => Aaaamm.CompareTo(other.Aaaamm);

    public static bool operator ==(Periodo a, Periodo b) => a.Equals(b);
    public static bool operator !=(Periodo a, Periodo b) => !a.Equals(b);
    public static bool operator <(Periodo a, Periodo b) => a.CompareTo(b) < 0;
    public static bool operator >(Periodo a, Periodo b) => a.CompareTo(b) > 0;
    public static bool operator <=(Periodo a, Periodo b) => a.CompareTo(b) <= 0;
    public static bool operator >=(Periodo a, Periodo b) => a.CompareTo(b) >= 0;

    public override string ToString() => Aaaamm;
}
