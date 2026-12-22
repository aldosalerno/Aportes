using Aportes.Datos;
using Aportes.Dominio;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion;

public abstract class ProcesoBase : IProcesoAportes
{
    protected ProcesoBase(AfiliacionesDb db, ILogger logger)
    {
        Db = db;
        Log = logger;
    }

    public abstract DefinicionProceso Definicion { get; }

    protected AfiliacionesDb Db { get; }
    protected ILogger Log { get; }

    public async Task<ResultadoProceso> EjecutarAsync(ContextoEjecucion contexto)
    {
        var r = new ResultadoProceso
        {
            Codigo = Definicion.Codigo,
            Nombre = Definicion.Nombre,
            Simulado = contexto.Simular
        };

        r.Info("==== " + Definicion.Nombre + " ====");
        r.Info("Menú: " + (Definicion.Menu == MenuAportes.Actualizaciones ? "Actualizaciones" : "Procesos"));
        r.Info("");
        r.Info("TEXTO DE REVISIÓN (va a haber cambios):");
        r.Info(Definicion.TextoRevision);
        r.Info("");
        r.Info(contexto.Simular
            ? "Modo seco: no se escribe."
            : "Modo aplicar: se van a escribir cambios (réplica Clarion, sin corregir hallazgos).");
        r.Info("Fecha de evaluación: " + contexto.Hoy.ToString("dd/MM/yyyy"));

        if (!Db.PuedeConectar)
        {
            r.Info("Conexión PLACEHOLDER o sin credencial: no se abre SQL.");
            r.Omitidos = 1;
            return r;
        }

        try
        {
            await EjecutarCuerpoAsync(r, contexto).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            r.Errores++;
            r.Info("Error: " + ex.Message);
            Log.LogError(ex, "Proceso {Codigo}", Definicion.Codigo);
        }

        r.Info("");
        r.Info("Resumen: leídos=" + r.Leidos
            + " modificados=" + r.Modificados
            + " familiares=" + r.Familiares
            + " altas=" + r.Altas
            + " omitidos=" + r.Omitidos
            + " errores=" + r.Errores
            + (r.Simulado ? " (simulado)" : ""));
        return r;
    }

    protected abstract Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx);

    /// <summary>
    /// Regla general (06/11/2026): titular dado de baja o en 30, 32, 50 o 52 no se toca. Deja el aviso
    /// en el registro; el que llama suma el omitido.
    /// </summary>
    protected static bool NoModificable(TitularFila tit, ResultadoProceso r)
    {
        if (Sr.EsModificable(tit.NSituacionRevista))
        {
            return false;
        }

        r.Info("CUIL " + tit.NCuil.ToString("0") + ": situación " + tit.NSituacionRevista + " (baja o 30, 32, 50, 52). No se modifica.");
        return true;
    }
}
