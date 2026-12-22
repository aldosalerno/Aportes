namespace Aportes.Datos;

public sealed class TitularFila
{
    public decimal NCuil { get; init; }
    public int NOrden { get; init; }
    public int NSituacionRevista { get; init; }
    public DateTime? DFechaTope { get; init; }
    public DateTime? DFechaNacimiento { get; init; }
    public DateTime? DFechaAltaOs { get; init; }
}

public sealed class FamiliarFila
{
    public decimal NCuil { get; init; }
    public int NOrden { get; init; }
    public int NSituacionRevista { get; init; }
    public int NTipoDoc { get; init; }
    public decimal NNroDoc { get; init; }
    public DateTime? DFechaAltaOs { get; init; }
}

public sealed class PadronFila
{
    public decimal NCuil { get; init; }
    public decimal NCuit { get; init; }
    public int NSucursal { get; init; }
    public int NClase { get; init; }
    public string SPrimario { get; init; } = "";
    public string? SUltAporte { get; init; }
    public DateTime? DFechaIngreso { get; init; }
}

public sealed class AporteFila
{
    public decimal NCuil { get; init; }
    public decimal NCuit { get; init; }
    public string SPeriodo { get; init; } = "";
    public string? SSexo { get; init; }
    public string? SConcepto { get; init; }
}
