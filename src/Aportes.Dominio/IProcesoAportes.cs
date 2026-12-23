namespace Aportes.Dominio;

public sealed class ResultadoProceso
{
    public required string Codigo { get; init; }
    public required string Nombre { get; init; }
    public bool Simulado { get; init; } = true;
    public int Leidos { get; set; }
    public int Modificados { get; set; }
    public int Familiares { get; set; }
    public int Omitidos { get; set; }
    public int Errores { get; set; }
    public int Altas { get; set; }
    public List<string> Lineas { get; } = [];
    public List<CasoProceso> Casos { get; } = [];

    /// <summary>017L: lo cargado del período para los dos listados por filial.</summary>
    public ListadoJubilados? Jubilados { get; set; }

    private readonly Dictionary<(decimal Cuil, decimal? Cuit, string Dato), CasoProceso> _casosPorClave = new();

    public void Info(string texto) => Lineas.Add(texto);

    /// <summary>
    /// Registra un caso para el listado. Si el mismo CUIL (y CUIT) ya tuvo un caso de ese dato en
    /// la corrida, el listado muestra cómo queda al final, como en una corrida real: conserva el
    /// valor actual del primero y toma el nuevo valor y el motivo del último.
    /// </summary>
    public void Caso(decimal cuil, string dato, object? actual, object? nuevo, string motivo, decimal? cuit = null)
    {
        if (_casosPorClave.TryGetValue((cuil, cuit, dato), out var existente))
        {
            existente.Evaluaciones++;
            existente.Nuevo = Convert.ToString(nuevo, System.Globalization.CultureInfo.InvariantCulture) ?? "";
            existente.Motivo = motivo;
            return;
        }

        var caso = new CasoProceso
        {
            Cuil = cuil,
            Cuit = cuit,
            Dato = dato,
            Actual = Convert.ToString(actual, System.Globalization.CultureInfo.InvariantCulture) ?? "",
            Nuevo = Convert.ToString(nuevo, System.Globalization.CultureInfo.InvariantCulture) ?? "",
            Motivo = motivo
        };
        _casosPorClave.Add((cuil, cuit, dato), caso);
        Casos.Add(caso);
    }

    /// <summary>
    /// Fila por persona (titular o familiar) con SR y fecha tope de antes y de después. La usa el 002
    /// (pedido de Aldo, 15/12/2026): el Excel muestra SR Actual, Tope Actual, SR Nueva y Tope Nueva.
    /// </summary>
    public void CasoPersona(decimal cuil, string persona, SituacionPersona situacion, string motivo, decimal? cuit = null)
        => Casos.Add(new CasoProceso
        {
            Cuil = cuil,
            Cuit = cuit,
            Dato = persona,
            Actual = Texto(situacion.SrActual, situacion.TopeActual),
            Nuevo = Texto(situacion.SrNueva, situacion.TopeNueva),
            Motivo = motivo,
            Situacion = situacion
        });

    private static string Texto(int sr, DateTime? tope)
        => "SR " + sr + (tope is { } t ? " · tope " + t.ToString("dd/MM/yyyy") : "");
}

/// <summary>SR y fecha tope de una persona antes y después del proceso; y si sale para verificar a mano.</summary>
public sealed record SituacionPersona(int SrActual, DateTime? TopeActual, int SrNueva, DateTime? TopeNueva, bool VerificarAMano);

/// <summary>Una fila del listado: qué haría el proceso con un CUIL.</summary>
public sealed class CasoProceso
{
    public required decimal Cuil { get; init; }
    public decimal? Cuit { get; init; }
    public required string Dato { get; init; }
    public required string Actual { get; init; }
    public required string Nuevo { get; set; }
    public required string Motivo { get; set; }

    /// <summary>Veces que el proceso evaluó este CUIL y dato en la corrida.</summary>
    public int Evaluaciones { get; set; } = 1;

    /// <summary>Solo en las filas por persona (<see cref="ResultadoProceso.CasoPersona"/>).</summary>
    public SituacionPersona? Situacion { get; init; }

    public bool Cambia => !string.Equals(Actual, Nuevo, StringComparison.Ordinal);
}

public sealed class ContextoEjecucion
{
    public required DateTime Hoy { get; init; }
    public bool Simular { get; init; } = true;
    public string? PeriodoCorte { get; init; }
    public bool AplicarSr1ConPrimario { get; init; }

    /// <summary>Jubilados (017C, 017J, 017, 017L): período y, en las cargas, el txt.</summary>
    public EntradaJubilados? Jubilados { get; init; }

    /// <summary>Usuario logueado que corre el proceso (017: sCodUsuario del vínculo que se crea).</summary>
    public string? Usuario { get; init; }

    public CancellationToken CancellationToken { get; init; }
}

public interface IProcesoAportes
{
    DefinicionProceso Definicion { get; }

    Task<ResultadoProceso> EjecutarAsync(ContextoEjecucion contexto);
}
