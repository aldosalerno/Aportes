using System.Data.Odbc;
using Aportes.Datos;
using Aportes.Dominio;
using Aportes.Dominio.Reglas;
using Microsoft.Extensions.Logging;

namespace Aportes.Aplicacion.Procesos;

/// <summary>
/// 002 · Actualización de Aportes, armado desde la consigna del área (02/12/2026); reemplaza al 002 y
/// al 015 anteriores. De lo existente solo se tomaron las definiciones de tablas. Solo simula: los
/// cambios van al listado. Las reglas están en <see cref="ReglasActualizacionAportes"/>.
/// </summary>
public sealed class Proceso002ActualizacionAportes : ProcesoBase
{
    public Proceso002ActualizacionAportes(AfiliacionesDb db, ILogger<Proceso002ActualizacionAportes> logger) : base(db, logger) { }

    public override DefinicionProceso Definicion => CatalogoProcesos.PorCodigo("002");

    protected override async Task EjecutarCuerpoAsync(ResultadoProceso r, ContextoEjecucion ctx)
    {
        if (!ctx.Simular)
        {
            r.Errores++;
            r.Info("El 002 solo simula: todavía no tiene escritura.");
            return;
        }

        var ct = ctx.CancellationToken;
        var meses = Db.Opt.MesesVigenciaAportes;
        var desde = Periodo.De(ctx.Hoy).MasMeses(-meses);
        r.Info("Aporte vigente: período + " + meses + " meses alcanza o supera " + Periodo.De(ctx.Hoy)
            + ". Se leen de " + Db.Opt.Tablas.Salida + " los períodos desde " + desde + ".");

        await using var cn = Db.AbrirAfiliaciones();
        await cn.OpenAsync(ct).ConfigureAwait(false);

        var art = await Db.PadronArtAsync(cn, ct).ConfigureAwait(false);
        var padron = await LeerNumerosAsync(cn, "SELECT DISTINCT nCUIT FROM Padron", ct).ConfigureAwait(false);
        var intocables = await LeerNumerosAsync(cn, "SELECT DISTINCT nCuil FROM Intocables", ct).ConfigureAwait(false);
        var domesticas = await LeerDomesticasAsync(desde, ct).ConfigureAwait(false);
        r.Info("PadronART " + art.Count.ToString("N0") + " CUIT · Padron " + padron.Count.ToString("N0") + " CUIT · Intocables "
            + intocables.Count.ToString("N0") + " CUIL · pares CUIL/CUIT con concepto O02 desde " + desde + ": " + domesticas.Count.ToString("N0") + ".");

        var vigentes = await LeerVigentesAsync(cn, desde, art, domesticas, ctx.Hoy, meses, r, ct).ConfigureAwait(false);
        var corrida = new Corrida(r, ctx.Hoy, padron.Contains, vigentes);

        await ParteUnoAsync(cn, corrida, intocables, ct).ConfigureAwait(false);
        await ParteDosAsync(cn, corrida, intocables, ct).ConfigureAwait(false);

        if (corrida.Cambiados.Count > 0)
        {
            var familiares = await LeerFamiliaresAsync(cn, ct).ConfigureAwait(false);
            corrida.Familiares(familiares);
        }

        await ControlBajasAsync(cn, r, ct).ConfigureAwait(false);
        corrida.Resumen();
    }

    // ---------------------------------------------------------------- recorridos

    /// <summary>Parte 1: titulares con empleador principal (sPrimario = '1').</summary>
    private async Task ParteUnoAsync(OdbcConnection cn, Corrida c, HashSet<decimal> intocables, CancellationToken ct)
    {
        const string sql = """
            SELECT tp.nCuil, tp.nCUIT, tp.nClase, t.nSituacionRevista, t.dFechaTope
            FROM   TitularPadron tp
            JOIN   Titular t ON t.nCuil = tp.nCuil AND t.nOrden = 0
            WHERE  tp.sPrimario = '1'
            ORDER BY tp.nCuil
            """;
        var filas = new List<(decimal Cuil, decimal Cuit, int Clase, int Sr, DateTime? Tope)>();
        await using (var cmd = Db.Cmd(cn, sql))
        await using (var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false))
        {
            while (await rd.ReadAsync(ct).ConfigureAwait(false))
            {
                filas.Add((rd.GetDecimal(0), rd.GetDecimal(1), Entero(rd.GetValue(2)), Entero(rd.GetValue(3)),
                    rd.IsDBNull(4) ? null : rd.GetDateTime(4)));
            }
        }

        foreach (var grupo in filas.GroupBy(f => f.Cuil))
        {
            ct.ThrowIfCancellationRequested();
            var t = grupo.First();
            if (!ReglasActualizacionAportes.SrParte1.Contains(t.Sr))
            {
                continue;
            }

            c.R.Leidos++;
            if (intocables.Contains(t.Cuil))
            {
                c.Intocables++;
                continue;
            }

            if (grupo.Count() > 1)
            {
                // C10: con dos empleadores principales no se sabe cuál mirar.
                c.DosPrincipales++;
                c.R.CasoPersona(t.Cuil, "Titular", new SituacionPersona(t.Sr, t.Tope, t.Sr, t.Tope, VerificarAMano: true),
                    "Tiene " + grupo.Count() + " vínculos principales (CUIT " + string.Join(", ", grupo.Select(g => g.Cuit.ToString("0")))
                    + "): no se toca (consulta C10).");
                continue;
            }

            if (ReglasActualizacionAportes.PrincipalProtegido(t.Cuit))
            {
                c.Protegidos++;
                continue;
            }

            c.ParteUno(t.Cuil, t.Cuit, t.Clase, t.Sr, t.Tope);
        }
    }

    /// <summary>Parte 2: titulares sin empleador principal, en 2, 3, 25 o 27.</summary>
    private async Task ParteDosAsync(OdbcConnection cn, Corrida c, HashSet<decimal> intocables, CancellationToken ct)
    {
        const string sql = """
            SELECT t.nCuil, t.nSituacionRevista, t.dFechaTope
            FROM   Titular t
            WHERE  t.nOrden = 0
              AND  t.nSituacionRevista IN (2, 3, 25, 27)
              AND  NOT EXISTS (SELECT 1 FROM TitularPadron tp WHERE tp.nCuil = t.nCuil AND tp.sPrimario = '1')
            """;
        await using var cmd = Db.Cmd(cn, sql);
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            var cuil = rd.GetDecimal(0);
            c.R.Leidos++;
            if (intocables.Contains(cuil))
            {
                c.Intocables++;
                continue;
            }

            c.ParteDos(cuil, Entero(rd.GetValue(1)), rd.IsDBNull(2) ? null : rd.GetDateTime(2));
        }
    }

    // ---------------------------------------------------------------- lecturas

    /// <summary>Salida desde el primer período vigente, agrupada por CUIL y CUIT, sin ART ni domésticas.</summary>
    private async Task<Dictionary<decimal, List<AporteVigente>>> LeerVigentesAsync(
        OdbcConnection cn, Periodo desde, HashSet<decimal> art, HashSet<(decimal, decimal)> domesticas,
        DateTime hoy, int meses, ResultadoProceso r, CancellationToken ct)
    {
        var sql = "SELECT nCuil, nCUIT, MAX(sPeriodo) FROM " + Db.Opt.Tablas.Salida
            + " WHERE sPeriodo >= ? AND sPeriodo LIKE '[12][0-9][0-9][0-9][01][0-9]' GROUP BY nCuil, nCUIT";
        var vigentes = new Dictionary<decimal, List<AporteVigente>>();
        int leidos = 0, conArt = 0, conDomestica = 0;
        await using var cmd = Db.Cmd(cn, sql);
        AfiliacionesDb.AddStr(cmd, "@desde", desde.Aaaamm);
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            leidos++;
            var cuil = rd.GetDecimal(0);
            var cuit = rd.GetDecimal(1);
            if (Periodo.Parsear(rd.IsDBNull(2) ? null : rd.GetString(2)) is not { } periodo)
            {
                continue;
            }

            var esArt = art.Contains(cuit);
            var esDomestica = domesticas.Contains((cuil, cuit));
            conArt += esArt ? 1 : 0;
            conDomestica += esDomestica && !esArt ? 1 : 0;
            if (!ReglasActualizacionAportes.AporteCuenta(periodo, hoy, meses, esArt, esDomestica))
            {
                continue;
            }

            if (!vigentes.TryGetValue(cuil, out var lista))
            {
                vigentes[cuil] = lista = [];
            }

            lista.Add(new AporteVigente(cuit, periodo));
        }

        r.Info("Salida: " + leidos.ToString("N0") + " pares CUIL/CUIT desde " + desde + "; descartados por ART " + conArt.ToString("N0")
            + " y por doméstica (O02) " + conDomestica.ToString("N0") + ". CUIL con algún aporte vigente: " + vigentes.Count.ToString("N0") + ".");
        return vigentes;
    }

    /// <summary>Pares CUIL/CUIT con concepto O02 (personal doméstico) en DgiDB.Aportes dentro de la ventana.</summary>
    private async Task<HashSet<(decimal, decimal)>> LeerDomesticasAsync(Periodo desde, CancellationToken ct)
    {
        await using var cn = Db.AbrirDgi();
        await cn.OpenAsync(ct).ConfigureAwait(false);
        var sql = "SELECT DISTINCT nCuil, nCuit FROM " + Db.Opt.Tablas.Aportes + " WHERE sConcepto = 'O02' AND sPeriodo >= ?";
        var pares = new HashSet<(decimal, decimal)>();
        await using var cmd = Db.Cmd(cn, sql);
        AfiliacionesDb.AddStr(cmd, "@desde", desde.Aaaamm);
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            pares.Add((rd.GetDecimal(0), rd.GetDecimal(1)));
        }

        return pares;
    }

    private async Task<HashSet<decimal>> LeerNumerosAsync(OdbcConnection cn, string sql, CancellationToken ct)
    {
        var set = new HashSet<decimal>();
        await using var cmd = Db.Cmd(cn, sql);
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            if (!rd.IsDBNull(0))
            {
                set.Add(rd.GetDecimal(0));
            }
        }

        return set;
    }

    private async Task<Dictionary<decimal, List<Familiar>>> LeerFamiliaresAsync(OdbcConnection cn, CancellationToken ct)
    {
        const string sql = "SELECT nCuil, nOrden, nSituacionRevista, dFechaTope FROM Familiar ORDER BY nCuil, nOrden";
        var familiares = new Dictionary<decimal, List<Familiar>>();
        await using var cmd = Db.Cmd(cn, sql);
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            var cuil = rd.GetDecimal(0);
            if (!familiares.TryGetValue(cuil, out var lista))
            {
                familiares[cuil] = lista = [];
            }

            lista.Add(new Familiar(Entero(rd.GetValue(1)), Entero(rd.GetValue(2)), rd.IsDBNull(3) ? null : rd.GetDateTime(3)));
        }

        return familiares;
    }

    /// <summary>La consigna dice que no debería haber titulares ni familiares con SR mayor a 100: se cuentan.</summary>
    private async Task ControlBajasAsync(OdbcConnection cn, ResultadoProceso r, CancellationToken ct)
    {
        await using var cmd = Db.Cmd(cn, """
            SELECT (SELECT COUNT(*) FROM Titular WHERE nSituacionRevista > 100),
                   (SELECT COUNT(*) FROM Familiar WHERE nSituacionRevista > 100)
            """);
        await using var rd = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (await rd.ReadAsync(ct).ConfigureAwait(false))
        {
            r.Info("Control: titulares con SR mayor a 100: " + Entero(rd.GetValue(0)).ToString("N0")
                + " · familiares con SR mayor a 100: " + Entero(rd.GetValue(1)).ToString("N0") + " (no se tocan; no debería haber).");
        }
    }

    private static int Entero(object valor) => valor is DBNull ? 0 : Convert.ToInt32(valor);

    private sealed record Familiar(int Orden, int Sr, DateTime? Tope);

    // ---------------------------------------------------------------- decisiones y listado

    /// <summary>Estado de una corrida: decide cada titular y lo anota en el listado.</summary>
    private sealed class Corrida(ResultadoProceso r, DateTime hoy, Func<decimal, bool> estaEnPadron, Dictionary<decimal, List<AporteVigente>> vigentes)
    {
        private readonly Dictionary<Caso002, (int Evaluados, int Cambian)> _porCaso = new();

        public ResultadoProceso R { get; } = r;
        public int Intocables { get; set; }
        public int Protegidos { get; set; }
        public int DosPrincipales { get; set; }
        public int Verificar { get; private set; }

        /// <summary>Titulares que cambian: SR anterior, SR y fecha tope nuevas, para decidir los familiares.</summary>
        public Dictionary<decimal, (int SrAntes, int Sr, DateTime? Tope, string Motivo)> Cambiados { get; } = new();

        public void ParteUno(decimal cuil, decimal cuitPrincipal, int clase, int sr, DateTime? tope)
        {
            var aportes = Vigentes(cuil);
            var clasificacion = ReglasActualizacionAportes.ClasificarParte1(cuil, aportes, estaEnPadron);
            var res = ReglasActualizacionAportes.DecidirParte1(clasificacion.Caso, sr, tope, clase, hoy);
            var motivo = Motivo(clasificacion.Caso, cuil, aportes, clasificacion.Elegido)
                + " Principal CUIT " + cuitPrincipal.ToString("0") + ", clase " + clase + ".";

            if (res.VerificarAMano)
            {
                Verificar++;
                motivo = "SR " + sr + " con clase " + clase + " en el principal (no es 11): no debería pasar. " + motivo;
            }

            Anotar(clasificacion.Caso, cuil, sr, tope, res, motivo, clasificacion.Elegido?.Cuit);
        }

        public void ParteDos(decimal cuil, int sr, DateTime? tope)
        {
            var aportes = Vigentes(cuil);
            var conEmpleador = ReglasActualizacionAportes.TieneEmpleadorVigente(cuil, aportes);
            var caso = conEmpleador ? Caso002.Caso2A : Caso002.Caso2B;
            var empleador = aportes.Where(a => a.Cuit != cuil).OrderByDescending(a => a.Periodo).Select(a => (AporteVigente?)a).FirstOrDefault();
            var res = ReglasActualizacionAportes.DecidirParte2(conEmpleador, sr, tope);
            Anotar(caso, cuil, sr, tope, res, Motivo(caso, cuil, aportes, empleador) + " Sin empleador principal.", empleador?.Cuit);
        }

        /// <summary>
        /// Familiares de los titulares que cambiaron. Si cambió la SR del titular heredan SR y fecha tope;
        /// si solo se le borró la tope, solo se les borra a los que tienen su misma SR (consigna y C8).
        /// </summary>
        public void Familiares(Dictionary<decimal, List<Familiar>> familiares)
        {
            foreach (var (cuil, titular) in Cambiados)
            {
                if (!familiares.TryGetValue(cuil, out var lista))
                {
                    continue;
                }

                foreach (var f in lista)
                {
                    var (sr, tope) = ReglasActualizacionAportes.DecidirFamiliar(titular.SrAntes, titular.Sr, titular.Tope, f.Sr, f.Tope);
                    var cambiaSr = f.Sr != sr;
                    var cambiaTope = f.Tope?.Date != tope?.Date;
                    if (!cambiaSr && !cambiaTope)
                    {
                        continue;
                    }

                    R.Familiares++;
                    var motivo = (titular.SrAntes != titular.Sr
                        ? "Hereda del titular. "
                        : "El titular queda en " + titular.Sr + " y se le borra la fecha tope; el familiar tiene la misma situación. ")
                        + titular.Motivo;
                    R.CasoPersona(cuil, "Familiar orden " + f.Orden, new SituacionPersona(f.Sr, f.Tope, sr, tope, VerificarAMano: false), motivo);
                }
            }
        }

        public void Resumen()
        {
            R.Omitidos = Intocables + Protegidos + DosPrincipales;
            R.Info("");
            R.Info("Salteados: Intocables " + Intocables.ToString("N0") + " · empleador principal protegido " + Protegidos.ToString("N0")
                + " · dos o más principales " + DosPrincipales.ToString("N0") + " (van al listado como Verificar a mano).");
            foreach (var caso in Enum.GetValues<Caso002>())
            {
                var (evaluados, cambian) = _porCaso.GetValueOrDefault(caso);
                R.Info(Nombre(caso) + ": " + evaluados.ToString("N0") + " titulares, cambian " + cambian.ToString("N0") + ".");
            }

            R.Info("60 o 61 sin clase 11 (Verificar a mano): " + Verificar.ToString("N0") + ".");
        }

        private void Anotar(Caso002 caso, decimal cuil, int sr, DateTime? tope, Resultado002 res, string motivo, decimal? cuit)
        {
            var cambiaSr = res.Sr != sr;
            var cambiaTope = res.FechaTope?.Date != tope?.Date;
            var (evaluados, cambian) = _porCaso.GetValueOrDefault(caso);
            _porCaso[caso] = (evaluados + 1, cambian + (cambiaSr || cambiaTope ? 1 : 0));
            if (!cambiaSr && !cambiaTope && !res.VerificarAMano)
            {
                return;
            }

            // Una fila por titular: también si no cambia pero sale para verificar a mano.
            R.CasoPersona(cuil, "Titular", new SituacionPersona(sr, tope, res.Sr, res.FechaTope, res.VerificarAMano), motivo, cuit);
            if (!cambiaSr && !cambiaTope)
            {
                return;
            }

            R.Modificados++;
            Cambiados[cuil] = (sr, res.Sr, res.FechaTope, motivo);
        }

        private List<AporteVigente> Vigentes(decimal cuil) => vigentes.TryGetValue(cuil, out var lista) ? lista : [];

        private static string Motivo(Caso002 caso, decimal cuil, List<AporteVigente> aportes, AporteVigente? elegido)
        {
            var mono = aportes.Where(a => a.Cuit == cuil).Select(a => (Periodo?)a.Periodo).Max();
            var texto = Nombre(caso) + ".";
            if (elegido is { } e)
            {
                texto += " Aporte vigente de CUIT " + e.Cuit.ToString("0") + ", período " + e.Periodo + ".";
            }

            if (mono is { } m)
            {
                texto += " Monotributo vigente, período " + m + ".";
            }

            return texto;
        }

        private static string Nombre(Caso002 caso) => caso switch
        {
            Caso002.Caso1A => "Caso 1A, sin aporte vigente",
            Caso002.Caso1B1 => "Caso 1B1, empleador en el padrón",
            Caso002.Caso1B2 => "Caso 1B2, empleador fuera del padrón",
            Caso002.Caso1C1SinOtro => "Caso 1C1, solo monotributo",
            Caso002.Caso1C1ConOtro => "Caso 1C1, monotributo y empleador en el padrón",
            Caso002.Caso1C2 => "Caso 1C2, monotributo y empleador fuera del padrón",
            Caso002.Caso2A => "Caso 2A, con aporte vigente de un empleador",
            _ => "Caso 2B, sin aporte vigente de un empleador"
        };
    }
}
