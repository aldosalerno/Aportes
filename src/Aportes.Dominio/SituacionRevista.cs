namespace Aportes.Dominio;

public static class Sr
{
    public const int Activo = 1;
    public const int ActivoSinFechaNac = 2;
    public const int ActivoConFechaNac = 3;
    public const int AdherenteSinCobertura = 16;
    public const int AdherenteDeudaLeve = 17;
    public const int AdherenteDeudaLeveAlt = 18;
    public const int AdherenteAlDia = 19;
    public const int SinAportes = 20;
    public const int SinAportesGracia = 21;
    public const int SinAportesConvenio = 22;
    public const int SinAportesPar2 = 25;
    public const int SinAportesPar3 = 27;
    public const int SinAportesConvenioPar = 28;
    public const int FamiliarEspecial30 = 30;
    public const int FamiliarEspecial32 = 32;
    public const int MonotributoCubierto = 40;
    public const int MonotributoSinCobertura = 41;
    public const int MonotributoExAdherente = 43;
    public const int DomesticoSinCobertura = 44;
    public const int DomesticoCubierto = 45;
    public const int FamiliarEspecial50 = 50;
    public const int FamiliarEspecial52 = 52;
    public const int SwissSinAportes = 60;
    public const int SwissConAportes = 61;
    public const int BajaDesde = 100;

    public static readonly int[] FamiliaresEspeciales = [30, 32, 50, 52];

    public static bool EsFamiliarEspecial(int sr) => sr is 30 or 32 or 50 or 52;

    public static bool EsBaja(int sr) => sr >= BajaDesde;

    /// <summary>
    /// Regla general de los procesos de aportes (decisión del área, 06/11/2026): solo se cambia la
    /// situación de afiliados activos (titulares y familiares) cuya SR no sea 30, 32, 50 ni 52.
    /// </summary>
    public static bool EsModificable(int sr) => !EsBaja(sr) && !EsFamiliarEspecial(sr);

    public static bool EnRangoAfiliadosConAportes(int sr) => sr is >= 20 and <= 29;

    public static bool EnRangoArt(int sr) => sr <= 3;
}

public static class CodigosProceso
{
    public const string Sistema = "03AA01";
    public const string UsuarioDefault = "aldos";
    public const string UsuarioBajaDesempleados = "Fasys";
    public const int MotivoBajaDesempleado = 11;
    public const int TipoDocDni = 3;
}
