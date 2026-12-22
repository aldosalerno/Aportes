# Proceso 002: afiliados con aportes al día que cambian de situación

Actualización de Aportes · 12/11/2026

## Resumen

- La simulación del **proceso 002 (Actualización de Aportes)** cambiaba de situación a afiliados con un aporte de **09/2026**: a dos los pasaba de **1 a 20**, y a dos de Swiss Medical, de **61 a 1** y de **61 a 20**.
- **La causa:** el proceso revisa los empleadores de cada persona de a uno, y un empleador de hace 15 o 20 años sin aportes podía pisar el aporte de este mes. El control "aporta por otro empleador" no lo frenaba, porque usaba el archivo UltApo.tps, congelado en 10/2020.
- **Se hicieron cuatro cambios en la simulación.** Con ellos, los cuatro afiliados quedan en su situación actual.
- **El área tiene que confirmar** dos de esos cambios, un caso puntual y una pregunta sobre datos (ver "Qué tiene que confirmar el área").
- La aplicación sigue en modo prueba: **simula y no modifica la base**.

## Casos revisados

| CUIL | Situación hoy | Empleador principal | Aporte vigente | Simulación anterior | Simulación nueva |
|---|---|---|---|---|---|
| 20119169934 | 1 | 30635815201 | 09/2026, del principal | Pasa de 1 a 20 | Queda en 1 |
| 20120165209 | 1 | 30635815201 | 09/2026, del principal | Pasa de 1 a 20 | Queda en 1 |
| 20163993423 | 61 (Swiss) | 30654855168 (clase 11) | 09/2026, del principal | Pasa de 61 a 1 | Queda en 61 |
| 20337178570 | 61 (Swiss) | 30654855168 (clase 11) | 09/2026, de 30681617783 (*) | Pasa de 61 a 20 | Queda en 61 |

(*) Empleador que no está cargado en el padrón de empresas. Su empleador principal no aporta desde 03/2025.

## Por qué pasaba

Para cada persona, el proceso lee sus empleadores en orden de CUIT y con cada uno cambia la situación en ese momento. **El último que lee es el que decide.** Los empleadores pueden ser de dos tipos:

- Los **cargados en el padrón de la persona**, incluidos empleadores anteriores que nunca se borraron.
- Los que **informa AFIP y no están cargados** ("empleador nuevo").

### 20119169934 y 20120165209: empleadores anteriores que informa AFIP

Además del principal (30635815201, aporte de 09/2026), AFIP informa aportes de empleadores anteriores que no están cargados para la persona:

| CUIL | CUIT del empleador anterior | Último período informado |
|---|---|---|
| 20119169934 | 30646776844 | 04/2006 |
| 20119169934 | 30687299929 | 12/2006 |
| 20119169934 | 30698358129 | 03/2001 |
| 20119169934 | 33612054199 | 09/2006 |
| 20120165209 | 30685898957 | 10/2002 |

1. Lee el principal (09/2026, vigente): queda en 1.
2. Lee cada empleador anterior como **empleador nuevo** y aplica la regla del 06/11/2026: "con empleador principal, aporte vencido pasa a 20". Con aportes de 2001 a 2006, pasa a 20, y sus familiares también.
3. Un empleador nuevo con aporte vencido no se carga, así que **el mes siguiente pasaba lo mismo**.

### 20163993423: Swiss Medical que pasaba a 1

| CUIT | Tipo de vínculo | Clase | Último aporte |
|---|---|---|---|
| 30522428163 | No principal | 5 | 05/2011 |
| 30654855168 | Principal | 11 | 09/2026 |
| 30654855168 | No principal (otra sucursal) | 7 | 09/2026 |

1. Lee 30522428163 (05/2011, vencido): "sin aportes". Toma la clase de ese vínculo (5) y no la del principal, así que pasa de 61 a 20.
2. Lee la sucursal no principal clase 7 (09/2026, vigente): pasa de 20 a 1.
3. Lee la sucursal principal clase 11: su aporte está vigente y no hace nada. Termina en 1. Si hubiera leído primero la sucursal principal, habría vuelto a 61: el resultado dependía del orden de lectura, que no estaba definido.

### 20337178570: Swiss Medical que pasaba a 20

| CUIT | Tipo de vínculo | Clase | Último aporte |
|---|---|---|---|
| 30522428163 a 30610845335 (6 empleadores) | No principales | 5 y 7 | 2009 a 2021 |
| 30654855168 | Principal | 11 | 03/2025 |
| 30654855168 | No principal (otra sucursal) | 5 | 03/2025 |
| 30681617783 | No cargado (sin alta en el padrón de empresas) | — | 09/2026 |
| 30707625356 | No principal | 7 | 03/2009 |
| 33561330609 | No principal | 7 | 09/2016 |

1. Los seis empleadores anteriores: "sin aportes" con su propia clase (5 o 7), así que pasa de 61 a 20.
2. El principal clase 11 (03/2025, vencido) lo pasa a 60, y 30681617783 (09/2026, vigente) lo devuelve a 61, por la excepción del 06/11/2026 para empleadores no cargados.
3. Los dos últimos empleadores viejos (2009 y 2016) lo pasan otra vez a 20, sin tener en cuenta el aporte de 09/2026 que acababa de leer.

## Qué se cambió en la simulación

| Cambio | Antes | Ahora |
|---|---|---|
| **1. Último aporte de cada persona** | Se tomaba del archivo UltApo.tps, que había que elegir en la pantalla y está congelado en 10/2020. En la práctica no protegía a nadie. | Se calcula al empezar con **todos** los aportes que informa AFIP, de cualquier empleador. No cuentan los de ART ni los de monotributo (CUIL igual a CUIT), igual que en el proceso 015. **Ya no se pide el archivo.** |
| **2. Empleador nuevo con aporte vencido** | Pasaba a 20 a la persona aunque aportara por otro empleador. | Si la persona tiene un aporte vigente por cualquier empleador, **no se la modifica**. Queda una línea en el registro. |
| **3. Swiss Medical sin aportes** | Usaba la clase del empleador que estaba leyendo: un afiliado Swiss podía pasar a 20. | Usa la clase del **empleador principal**: un afiliado Swiss pasa a **60**. |
| **4. Sucursales de un mismo empleador** | Se leían sin un orden fijo: el resultado podía cambiar de una corrida a otra. | Se leen **en orden de sucursal**, igual que el programa anterior. |

El cambio 1 completa la decisión del 15/10/2026 (punto 6.1). Esa corrección de la comparación de fechas es correcta, pero sin un último aporte actualizado daba bajas a quien aporta por otro empleador.

> **Diferencias con el programa anterior.** El proceso 002 del programa anterior no recorre el padrón desde noviembre de 2020 (informe del 02/11/2026), así que hoy no cambia a nadie. Si se normalizara esa corrida:
>
> - **20119169934 y 20120165209:** los pasaría a 20. Con el cambio 2, la aplicación nueva ya no lo hace.
> - **20163993423 y 20337178570:** los dejaría en 61, pero por un error de comparación de fechas que deja de dar casi todas las bajas por empleadores anteriores. Ese error se corrigió por decisión del área el 15/10/2026. La aplicación nueva los deja en 61 por los cambios 1 y 3.

## Qué tiene que confirmar el área

1. **Aporte vigente por cualquier empleador (cambios 1 y 2).** ¿Se confirma que no se pasa a "sin aportes" a quien tiene un aporte vigente por cualquier empleador, sin contar ART ni monotributo?
2. **Swiss Medical sin aportes (cambio 3).** ¿Se confirma que decide la clase del empleador principal, de modo que un afiliado Swiss sin aportes pasa a 60 y no a 20?
3. **Caso 20337178570.** Su empleador Swiss no aporta desde 03/2025. El aporte vigente (09/2026) es de un empleador que no está cargado en el padrón de empresas. Con la excepción del 06/11/2026 queda en 61. ¿Es lo que corresponde?
4. **Mismo empleador en dos sucursales con distinta clase.** Los dos afiliados Swiss tienen el mismo empleador cargado en dos sucursales: una principal clase 11 y otra no principal clase 7 o 5. ¿Es correcto, o tiene que quedar una sola? Se puede sacar un listado de las personas en esa situación.

## Próximos pasos

| Paso | Estado |
|---|---|
| Cambios 1 a 4 en la simulación, con controles automáticos sobre estos cuatro CUIL | Hecho |
| Publicar en el entorno de prueba y correr la simulación completa del 002: los cuatro CUIL tienen que quedar sin cambios | Pendiente |
| Comparar el total de afiliados que cambian de situación antes y después de los cambios | Pendiente, con la simulación |
| Listado de personas con el mismo empleador en dos sucursales y distinta clase | Pendiente, si el área lo pide |
| Respuesta del área a los cuatro puntos anteriores | Pendiente |

## Anexo para Sistemas

- **Fuente Clarion:** `D:\LAR\App10\Aportes10\aportes002.clw` (`UpAportes`) y `aportes.clw`.
- **Clave de TitularPadron:** `Tpa:PK = (nCuil, nCUIT, nSucursal)` (`aportes.clw:1429`). La web ordenaba por `nCuil, nCuit`; ahora ordena por `nCuil, nCuit, nSucursal` (`Proceso002ActualizacionAportes.cs`).
- **Comparación texto contra fecha:** `aportes002.clw` 500, 613, 629, 730 y 746 (`Periodo < Loc:Hoy`, con `Periodo` como texto `AAAAMM`). Si el CUIL no está en UltApo.tps, cae en `Loc:PeriodoTp6 < Loc:Hoy`, que sí compara fechas y da la baja.
- **Salto de vínculos repetidos** (`aportes002.clw` 165-176): `Anterior` se guarda solo cuando cambia el CUIL, así que saltea únicamente las sucursales extra del **primer** CUIT de cada CUIL. La web no lo replica; en estos cuatro casos no cambia el resultado.
- **CUIT nuevo** (`ComparaCuiles` 339-355 y `ActSitRevista` 807-874): el Clarion pasa a 20 o 60 sin mirar si otro vínculo del CUIL tiene aporte vigente. La web, desde el 12/11/2026, no modifica al titular si el último aporte del CUIL está vigente (`ActSitRevistaAsync`).
- **Último aporte por CUIL en la web:** `UltimoAportePorCuil` (Aportes.Dominio), cargado desde `DgiAA` al empezar la corrida, sin `PadronART` ni CUIL igual a CUIT. Lo usan `SinAportesAsync` y `ActSitRevistaAsync`. La pantalla del 002 ya no pide UltApo.tps. Tests en `UltimoAportePorCuilTests`, con las filas de DgiAA de los cuatro CUIL.
- **Swiss en SinAportes** (`aportes002.clw` 1221-1223): el Clarion usa `If tpa:nClase = 11 Then 60`, con la clase del vínculo leído. La web usa la del vínculo principal (`ReglasActualizacionAportes.SrSinAportes`, tests en `SinAportesClasePrincipalTests`).
- **Sin uso desde el 12/11/2026:** `Aportes.Datos/UltApoTps.cs` y `Aportes.Datos/LectorTps.cs`. No se borraron (el repositorio no tiene commits).
