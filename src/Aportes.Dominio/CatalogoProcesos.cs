namespace Aportes.Dominio;

public enum MenuAportes
{
    Actualizaciones = 1,
    Procesos = 2
}

public sealed record DefinicionProceso(
    string Codigo,
    string Nombre,
    MenuAportes Menu,
    string FuenteClarion,
    string TextoRevision);

public static class CatalogoProcesos
{
    public static readonly IReadOnlyList<DefinicionProceso> Todos =
    [
        new(
            "002",
            "Actualización de Aportes",
            MenuAportes.Actualizaciones,
            "(nuevo; reemplaza a aportes002 y aportes015)",
            "PROCESO NUEVO armado desde la consigna del área (02/12/2026); reemplaza al 002 y al 015 anteriores. HAY QUE REVISAR: el área respondió las consultas C1 a C13 (04/12/2026 y 14/12/2026; docs/plan-002-nuevo.pdf); falta probar la simulación contra la base. Técnico: lee de Salida los aportes vigentes (período + 3 meses alcanza o supera el mes en curso), sin ART (PadronArt) ni domésticas (concepto O02 en DgiDB.Aportes). Parte 1, titulares con empleador principal en 1, 2, 3, 20, 21, 25, 27, 60, 61, casos 1A a 1C2; Parte 2, sin empleador principal en 2, 3, 25, 27, casos 2A y 2B. Saltea Intocables y los cinco CUIT protegidos. Borra la fecha tope siempre que el titular queda en 1, 2, 20 o 25, aunque la SR no cambie; los familiares heredan SR y tope, salvo los que están en 30, 32, 50, 52 o más de 100. 60 o 61 sin clase 11 sale siempre para verificar a mano. Solo cambia SR y fecha tope: no da altas. En simple: según quién le aporta hoy a cada titular, lo deja con o sin cobertura, a él y a su familia."),
        new(
            "009",
            "Actualización Adherentes",
            MenuAportes.Actualizaciones,
            "aportes009",
            "HAY QUE REVISAR; habrá cambios. Un pago posterior al corte deja al adherente en 19 (al día) aunque deba meses. ¿Replicar o contar sólo hasta el corte? Replica Clarion: el relleno mira la última cuota de todo el historial; si es posterior al corte, no rellena y el titular pasa de 16 (o de otra SR) a 19."),
        new(
            "029",
            "Actualización Personal Doméstico",
            MenuAportes.Actualizaciones,
            "aportes029",
            "HAY QUE REVISAR; habrá cambios. Max(sPeriodo) sin filtrar concepto deja en 44. ¿Replicar o mirar el último O02? Replica Clarion: un período más nuevo que no es O02 apaga la cobertura; el titular pasa de 45 a 44 aunque el O02 anterior todavía cubriera el mes."),
        new(
            "027",
            "Monotributistas",
            MenuAportes.Actualizaciones,
            "aportes027",
            "HAY QUE REVISAR; habrá cambios. Baja a 41 al primer mes faltante; los comentarios dicen 3 seguidos / 5 totales. ¿Replicar o alinear a los comentarios? Replica Clarion: falta un mes y el titular pasa de 40 (o de 43) a 41."),
        new(
            "034",
            "Afiliados con ART",
            MenuAportes.Procesos,
            "aportes034",
            "HAY QUE REVISAR; habrá cambios. Cualquier último período ART manda a 20, sin vigencia. ¿Replicar o exigir una ventana? Replica Clarion: un ART de 2018 también hace que el titular pase de 1, 2 o 3 a 20. CAMBIO DEL 24/11/2026 (decisión del área): si en el mismo período también le aporta un empleador, no se toca."),
        new(
            "033",
            "Swiss Medical",
            MenuAportes.Procesos,
            "aportes033",
            "HAY QUE REVISAR; habrá cambios. Lee Salida, no DGIAA. Sólo toca 60/61; no incorpora clase 11 que aún está en otra SR. Replica Clarion: sin aporte en la ventana de 3 meses el titular pasa de 61 a 60; con aporte pasa de 60 a 61."),
        // Jubilados en pasos separados, como el Clarion (pedido de Aldo, 23/12/2026): las dos cargas del
        // Jubilados.exe, la actualización (aportes017) y los listados del menú Reportes.
        new(
            "017C",
            "Jubilados: carga de cápitas",
            MenuAportes.Procesos,
            "Jubilados.exe (jubilados002)",
            "HAY QUE REVISAR; habrá cambios. Texto del 23/12/2026. Como la opción Carga, Cápitas del programa anterior: lee el archivo de cápitas que manda ANSES para el período. Cada renglón queda con la filial de la afiliación de jubilados del titular, o la 01.00 si no la tiene. Al grabar, reemplaza las cápitas del período. Por ahora solo simula: lee el archivo y muestra cuántos renglones cargaría, sin grabar. Los renglones con CUIL inválido o repetidos no se toman y quedan anotados en el registro."),
        new(
            "017J",
            "Jubilados: carga de judicializados",
            MenuAportes.Procesos,
            "Jubilados.exe (jubilados009)",
            "HAY QUE REVISAR; habrá cambios. Texto del 23/12/2026. Como la opción Carga, Judicializados del programa anterior: se corre solo cuando ANSES manda el archivo. Lee el archivo de judicializados del período; cada renglón es un titular. Al grabar, reemplaza los judicializados del período. Por ahora solo simula: lee el archivo y muestra cuántos renglones cargaría, sin grabar. Cambio respecto del programa anterior: si un CUIL se repite, toma el primero y sigue (antes se detenía la carga)."),
        new(
            "017",
            "Jubilados: actualización",
            MenuAportes.Procesos,
            "aportes017",
            "HAY QUE REVISAR; habrá cambios. Texto del 23/12/2026. Actualiza la situación de los jubilados con lo cargado en la tabla de jubilados para el período que se indica: las cápitas y los judicializados, si se cargaron. Si el período no tiene cápitas cargadas, avisa y no hace nada. Queda en 1 (activo) quien figura con cápita. Queda en 20 (sin aportes) quien figura con cápita cero, y también quien tiene como afiliación principal la de jubilados y no figura en lo cargado. La familia recibe la misma situación. No se toca a los dados de baja ni a los que están en 30, 32, 50 o 52. A cada titular que figura le anota el período como último aporte de su afiliación como jubilado; si no la tiene, se la crea. Igual que el programa anterior, salvo: el período se indica en pantalla (antes tomaba el último cargado) y el último aporte de la afiliación que se crea es el período (antes, el mes en que se corría el proceso)."),
        new(
            "017L",
            "Jubilados: listados",
            MenuAportes.Procesos,
            "Jubilados.exe (jubilados004 y jubilados005)",
            "HAY QUE REVISAR; habrá cambios. Texto del 23/12/2026. Como el menú Reportes del programa anterior: saca en PDF los listados Distribución filiales y Totales por filial con lo cargado en la tabla de jubilados para el período que se indica (cápitas y judicializados). No cambia nada en la base."),
        new(
            "036",
            "Vínculo de desempleo",
            MenuAportes.Procesos,
            "(nuevo, no existe en Clarion)",
            "PROCESO NUEVO (decisión del área, 24/11/2026). Se corre antes del 025. Técnico: titulares con cápita de desempleo del mes en curso o del anterior y vínculo principal que no es ANSES. El principal actual pasa a vínculo común y ANSES (33637617449) queda principal, clase 5, en la sucursal de la misma filial que el principal actual, con último aporte igual al período de la cápita. Si ya tenía ANSES de esa filial, se lo marca principal; si lo tenía de otra filial, ese queda como vínculo común. Sin vínculo principal, o sin sucursal de ANSES en la filial, no se carga y se informa. No cambia la situación de revista. En simple: a quien cobra desempleo ahora se le pone ANSES como empleador principal, sin cambiarle la filial, para que el 025 lo pase a 1."),
        new(
            "025",
            "Desempleados",
            MenuAportes.Procesos,
            "aportes025",
            "HAY QUE REVISAR; habrá cambios. Titular sin cápita: el familiar pasa de 1 a 20 sin baja. Titular con cápita y familiar sin: se da de baja (motivo 11). Replica Clarion: no unifica los dos caminos."),
        new(
            "023",
            "Actualiza ULT_Periodo Aporte",
            MenuAportes.Procesos,
            "aportes023",
            "CAMBIOS DEL 16/11/2026 (decisión del área). Técnico: por vínculo (CUIL, CUIT, sucursal) se toma el período más nuevo de DGIAA; completa sUltAporte nulo, en blanco o 000000 (el Clarion los dejaba afuera por el <> de SQL) y no pisa con un período más viejo (el Clarion lo pisaba siempre). Destino: TitularPadron.sUltAporte, no UltApo.tps. En simple: se completa el último aporte de quien no lo tenía y nunca se lo reemplaza por uno más viejo."),
    ];

    public static DefinicionProceso PorCodigo(string codigo)
        => Todos.First(p => p.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase));

    public static IEnumerable<DefinicionProceso> DelMenu(MenuAportes menu)
        => Todos.Where(p => p.Menu == menu);

    /// <summary>
    /// Jubilados: una sola entrada "Jubilados" en el menú y los cuatro pasos se eligen en la pantalla
    /// (pedido de Aldo, 23/12/2026). En el orden en que se corren.
    /// </summary>
    public static readonly IReadOnlyList<(string Codigo, string Paso)> PasosJubilados =
    [
        ("017C", "1. Carga de cápitas"),
        ("017J", "2. Carga de judicializados"),
        ("017", "3. Actualización"),
        ("017L", "4. Listados")
    ];

    public static bool EsPasoJubilados(string codigo)
        => PasosJubilados.Any(p => p.Codigo.Equals(codigo, StringComparison.OrdinalIgnoreCase));
}
