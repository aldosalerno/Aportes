namespace Aportes.Datos;

public sealed class AportesOptions
{
    public int CommandTimeoutSeconds { get; set; } = 600;
    public string CodSistProceso { get; set; } = "03AA01";
    public string CodUsuario { get; set; } = "aldos";
    public string Sr1ConPrimarioArt { get; set; } = "RechazarSiempre";
    public int MesesVigenciaAportes { get; set; } = 3;
    public TablasOptions Tablas { get; set; } = new();
}

public sealed class TablasOptions
{
    public string DgiAA { get; set; } = "DgiAA";
    public string Salida { get; set; } = "Salida";
    public string Aportes { get; set; } = "Aportes";
    public string PagosMonotributo { get; set; } = "PagosMonotributo";
    public string PagosAdherentes { get; set; } = "PagosAdh";
    public string Jubilados { get; set; } = "Jubilados";
    public string Capitas { get; set; } = "Capitas";
    public string PadronART { get; set; } = "PadronART";
}
