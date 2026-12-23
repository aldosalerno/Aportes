# Proyecto Aportes

Migración a .NET / SQL Server 2008 R2 de los procesos Clarion del sistema de Aportes. Este proyecto agrupa los dos menús de abajo. Nada fuera de esa lista entra en el alcance hasta que se pida.

La aplicación web en `D:\Sistemas.Plataforma\Aportes` (`Aportes.Web`) **replica el Clarion tal cual**, salvo lo decidido abajo.

**Decisiones tomadas:**
- **002 nuevo, desde la consigna del área (02/12/2026 y 04/12/2026, Aldo):** el 002 se rehace desde cero con la consigna del área; de lo existente solo se toman las definiciones de tablas. Se llama **Actualización de Aportes** y **reemplaza al 002 y al 015 anteriores**: el 015 se dio de baja. Plan para el área: `docs/plan-002-nuevo.pdf` y `docs/plan-002-diagrama.pdf`, con las consultas C1 a C13. **Respuestas del área (04/12/2026):** C2, C3, C4, C6 y C9 a C13 confirman lo entendido. Cambian tres: **C5**, los familiares heredan la SR y la tope del titular salvo los que están en 30, 32, 50 y 52 (los de 16 a 19 y 40 a 45 también heredan; "nunca se tocan" vale solo para titulares); **C7**, en "1C1 solo monotributo" el 21 pasa a 20 solo con la fecha tope vencida, si no queda en 21 (igual que en 1A); **C8**, la fecha tope se borra siempre que el titular queda en 1, 2, 20 o 25, aunque el caso diga "queda igual", y a los familiares solo cuando heredan esa SR (un familiar en 30 conserva su tope). **C1 (14/12/2026):** queda como lo pide la consigna: no agrega empleadores nuevos ni cambia el principal; solo cambian SR y fecha tope. Usa `Salida` en lugar de DGIAA. Domésticas = par CUIL/CUIT con concepto O02 en `DgiDB.dbo.Aportes`. De varios empleadores vigentes manda el que está en Padron (si no, el más nuevo). Vigente = último aporte + 3 meses alcanza o supera el mes en curso. 60 o 61 con clase distinta de 11 sale siempre para verificar a mano. Solo simula. Salida se respalda y depura a 10 años con `sql/002_Salida_backup_y_depuracion.sql` (lo corre Aldo). Pendiente: códigos `sCodSistProceso`/`sCodUsuario` por proceso. **Las decisiones del 002 que siguen en esta lista quedan como historia: no se aplican al 002 nuevo.** Respaldo de la versión anterior (002 réplica fiel y 015): `D:\Sistemas.Plataforma\Aportes_respaldo_2026-12-04`.
- **002, réplica fiel (25/11/2026, Aldo):** por ahora el 002 se migra fiel al Clarion (`aportes002.clw`), **sin** las decisiones del 002 que siguen en esta lista (quedan registradas, no aplicadas). Lee `dbo.Salida` (el `DgiAA` del Clarion), arranca siempre desde el principio (sin `ur.tps`), pide `UltApo.tps` y lo actualiza solo en memoria. Al terminarse `Salida` el Clarion queda en un ciclo sin fin (línea 216): la simulación termina ahí. Respaldo de la versión anterior: `D:\Sistemas.Plataforma\Aportes_respaldo_2026-11-25`.
- **002, punto 6.1 (15/10/2026): opción B, corregir.** El último aporte + 3 meses se compara como fecha en todos los caminos (el Clarion lo comparaba como texto contra `Loc:Hoy` y esas bajas no corrían). Se suma el control del último aporte por CUIL dentro de `SinAportes` (desde el 12/11/2026 calculado desde `DgiAA`, ver más abajo).
- **Respuesta al informe de casos del 002 (06/11/2026),** ver `docs/casos/002_jubilados_domestica/`:
  - **Regla general, todos los procesos:** solo se cambia la SR de afiliados activos (titulares y familiares) con SR distinta de 30, 32, 50 y 52 (`Sr.EsModificable`).
  - **002, afiliados protegidos (opción B):** no se modifica a quien tiene la afiliación principal en 99000000082, 99000000098, 99000000034, 99000000058 o 33637617449, ni a quien tiene SR 30, 32, 50 o 52. Provisorios (99000000066) no es protegido: cubre a quien trabaja en un establecimiento que todavía no se inscribió. Aclaración del 11/11/2026: es un código interno por el que nunca entran aportes; con aportes vigentes por otro CUIT pasa a 1 y si no a 20 (se quitó la exclusión del Clarion en `SinAportes`).
  - **002, monotributo vigente:** pago del mes anterior o posterior (el Clarion usaba último pago + 4 meses).
  - **002, altas:** no se da ninguna, ni nueva ni recuperada de `TitularB`/`FamiliarB`.
  - **002, empleador no cargado:** queda como en el Clarion, con la excepción del CUIL que ya tiene vínculos y aporte vigente.
  - **27961010700:** el paso a 45 le corresponde al 029.
- **023, último aporte en TitularPadron (16/11/2026, decisión del área):** completa `sUltAporte` nulo, en blanco o 000000 con el período más nuevo de `DGIAA` del vínculo (hallazgo 6.1), y no lo pisa con un período más viejo. Una sola lectura de `DGIAA` (el Clarion releía `DgiCompleto`, que es el mismo `dbo.DGIAA`); se actualiza por sucursal.
- **Archivos TPS (27/10/2026):** `UltApo.tps` no se migra a SQL mientras el 002 de Clarion siga en producción. En cada proceso queda el texto de revisión: va a haber cambios. No se usan flechas; se escribe “pasa de X a Y”.
- **002, último aporte por CUIL (12/11/2026, Aldo),** ver `docs/casos/002_cuit_nuevo_aporte_viejo/`: la web ya no pide `UltApo.tps` (congelado en 10/2020). El último aporte de cada CUIL, de cualquier empleador, se calcula desde `DgiAA` antes de recorrer, sin ART ni CUIL igual a CUIT (`UltimoAportePorCuil`). Frena "Sin aportes" y también "CUIT nuevo" con aporte vencido. `TitularPadron` se lee en orden de sucursal, como `Tpa:PK`. En "Sin aportes" decide la clase del vínculo principal (`ReglasActualizacionAportes.SrSinAportes`): Swiss pasa a 60 aunque se lea un vínculo de otra clase; el Clarion usaba `tpa:nClase`. Pendiente con el área: confirmar estos cambios y las sucursales del mismo empleador con distinta clase.
- **Respuesta al informe de los seis casos del 002 (18/11/2026),** ver `docs/casos/002_sr1_a_20_con_aportes/`:
  - **Período de gracia:** "CUIT nuevo" con aporte vencido no toca a quien está en 21 con fecha tope vigente, igual que "Sin aportes" (`ReglasActualizacionAportes.EnPeriodoDeGracia`). El Clarion (`ActSitRevista`) pasaba de 21 a 20.
  - **Desempleo sin vínculo cargado** (cobran cápita pero el primario es otro CUIT): por ahora no se cambia nada; el área lo consulta.
  - **Ventana de 3 meses:** se sigue contando desde el mes en curso, como hasta ahora.
- **Respuesta al informe completo del 002 (20/11/2026),** ver `docs/informe-002-completo.md`:
  - **Desempleo sin vínculo cargado:** opción A, se carga el vínculo de desempleo (ANSES, 33637617449) como principal y el 025 lo pasa a 1. Al cargarlo hay que elegir la sucursal de ANSES con la **misma filial** que el principal actual: cambiar el principal no puede cambiar la filial del afiliado. Pendiente: quién lo carga (a mano o un proceso).
  - **DDJJ como evidencia de trabajo:** no; queda como está.
  - **Situación 1 con fecha tope vigente:** no es período de gracia; queda como está (solo protege la 21).
  - **Carga de aportes de AFIP:** la procesa `dgi2019.exe`. El 002 se corre después.
  - **Confirmado:** no pasar a sin aportes a quien aporta por otro empleador, y Swiss decide por la clase de su principal (cambios del 12/11/2026).
  - **Pendiente:** empleadores en dos sucursales con distinta clase (sin respuesta) y la excepción de empleador nuevo que depende del número de CUIT (se le explicó al área).
- **Respuesta a "respuesta a las consultas del informe completo" (20/11/2026),** ver `docs/respuesta-consultas-002.md`:
  - **Punto 1, desempleo:** armar un proceso que cargue el vínculo de ANSES como principal a quien cobra desempleo y no lo tiene, respetando la filial del afiliado y solo si la cápita es del mes en curso. Ese proceso no cambia la SR: la pasa a 1 el 025. Falta definir el diseño (ver la propuesta a Aldo).
  - **Punto 6:** es correcto que un empleador figure en dos sucursales con distinta clase. Manda la clase de la sucursal con `sPrimario = '1'`.
  - **Punto 7:** comparar números de CUIT no tiene sentido. El área pidió probar la propuesta con un listado: `docs/casos/002_cuit_mayor/` (A: 27 casos cambian; B: 26.116 vínculos con aporte vencido). Se espera su respuesta.
- **Respuesta al informe del 20/11/2026 (24/11/2026),** ver `docs/informe-002-respuestas-20-11.md`. Aplicado en v0.1.4:
  - **002, ART:** los aportes que `DgiAA` informa por una ART no cuentan (el Clarion los tomaba como CUIT nuevo y pasaba de 20 a 1). Ver `docs/casos/002_art_pasa_a_1/`.
  - **002, punto 6:** si un empleador está en dos sucursales, manda la clase de la sucursal principal.
  - **002, punto 7:** la excepción del empleador no inscripto se aplica con cualquier empleador cargado (A). El vínculo nuevo se graba solo con aporte vigente (B2). Sin vínculo principal pasa a 2, como hasta ahora.
  - **034:** si en el mismo período también aporta un empleador, no pasa a 20.
  - **Desempleo (proceso nuevo, armado en v0.1.5 como 036 · Vínculo de desempleo):** se corre antes del 025. Universo: cápita de desempleo (`WebDB.dbo.Capitas`) del mes en curso o del anterior (las cápitas llegan después del 002) y principal que no es ANSES; con una cápita más vieja no entra (aclaración del 24/11/2026); hoy el 002 los deja en 20. El principal actual pasa a vínculo común. Se carga ANSES como principal, clase 5, con la sucursal de ANSES de la misma filial que el principal actual (nFilial y nCentro de `Padron`); si no hay, no se carga y se informa. Último aporte: el período de la cápita. Si ya tiene ANSES no principal de la misma filial, se lo marca principal; si es de otra filial, se busca en `Padron` la que coincide. "Lo deja en SR 20 titular y familiares".
- **Respuesta a "qué quedó resuelto y qué falta" (24/11/2026),** ver `docs/informe-002-estado-24-11.md`. Aplicado en v0.1.5:
  - **036, situación de revista:** no la cambia. Según el área, con cápita vigente no debería entrar aporte de otro empleador ni estar en 1.
  - **036, sin vínculo principal:** se saltea y se informa.
  - **036, ANSES cargado en otra filial:** se agrega ANSES de la filial que corresponde como principal y el otro queda como vínculo común.
  - **036, filiales 8 y 32** (ANSES tiene dos sucursales, centro 0 y 1): se toma la del mismo centro que el principal (decisión técnica; hoy todos los casos son centro 0).
  - **Situación 66:** no se usa.
- **017, Jubilados en pasos separados, como el Clarion (23/12/2026, Aldo: "tiene que ser como clarion. Cuando estén disponibles los archivos se procesan"):** reemplaza al "un solo proceso" de abajo. Una sola entrada "Jubilados" en el menú Procesos (ruta `jubilados`) y los cuatro pasos se eligen con botones en la pantalla (pedido de Aldo, 23/12/2026): `017C` carga de cápitas y `017J` carga de judicializados (período + txt; **solo simulan**: leen y validan, no graban), `017` actualización (aportes017) y `017L` listados en PDF (solo período; leen `WebDB.Jubilados`, es decir, lo que hoy carga el área con el Clarion). El período de la actualización **se pide en pantalla** (el Clarion tomaba `MAX(sPeriodo)`); si no hay cápitas cargadas para ese período, avisa y no hace nada. Siguen valiendo las decisiones de abajo (sUltAporte, CUIL repetido, usuario, vínculo, dFUM, formato de la tabla).
- **017, Jubilados en un solo proceso (22/12/2026, Aldo; reemplazado el 23/12/2026 por los pasos separados de arriba):** el 017 hacía lo mismo que el Clarion aparte `Jubilados.exe` (`D:\LAR\App10\Jubilados\`) más el `aportes017`, en este orden: carga de cápitas en `WebDB.Jubilados`, carga de judicializados **solo si ANSES mandó el txt** (si no, no se toma ningún judicializado, ni de la tabla: cambio del 23/12/2026, Aldo: "si no se ingresa no se asume NADA con los judicializados"), listados Distribución filiales y Totales por filial **en PDF**, y actualización de SR. Por ahora la web solo simula: la grabación queda armada detrás de `Simular`. Única diferencia pedida con el Clarion: `sUltAporte` es **siempre el período de la cápita** (C3; el Clarion ponía el mes de hoy al crear el vínculo). Otras decisiones del mismo día:
  - CUIL repetido en judicializados: se toma el primero y se informa (el Clarion cortaba la carga).
  - `sCodUsuario` del vínculo que se crea: el usuario logueado (el Clarion grababa `'luis'`).
  - El vínculo que se crea va como en el Clarion: filial 1, centro 0, clase 5, `dFechaIngreso` = alta en la obra social del titular, `dFUM` = hoy (la migración anterior no grababa filial, centro ni clase y ponía hoy como ingreso).
  - Vínculo de jubilados que ya existe: se actualiza siempre (`sUltAporte` y `dFUM`), aunque el período sea el mismo, como el Clarion (comparación con el fuente, 23/12/2026).
  - Al cambiar la SR, el 017 graba `dFUM` = hoy en `Titular` y en los familiares que toca, como el Clarion (solo en el 017; sin las marcas de transmisión del método común).
  - Formato de la tabla, verificado con SELECT el 22/12/2026: en cápitas el Clarion graba `dFechaNacimiento` NULL y una edad fija sin sentido (199 en 2026); la web graba NULL en las dos. En judicializados la edad es año del período − año de nacimiento − 1 (336 de 336 filas).
  - El Clarion nuevo graba `Judicial = ''` en cápitas pero al recargar el período borra solo `Judicial IS NULL`, así que no borraba lo anterior. La web borra los dos y graba NULL. Todo en una transacción.

## Menú Actualizaciones

| Proceso | Informe | Fuente Clarion |
|---|---|---|
| Actualización de Aportes (002 nuevo; reemplaza al 002 y al 015) | [Plan 002 nuevo](plan-002-nuevo.pdf) · [Diagrama](plan-002-diagrama.pdf) | Nuevo, desde la consigna del área (antes `aport002` / `aportes002` y `aportes015`) |
| Actualización Adherentes | [Informe 009](aportes009-informe-usuario.pdf) · [Análisis 009](aportes009-analisis-funcional.pdf) | `aportes009` |
| Actualización Personal Doméstico | [Informe 029](aportes029-informe-usuario.pdf) · [Análisis 029](aportes029-analisis-funcional.pdf) | `aportes029` |
| Monotributistas | [Informe 027](aportes027-informe-usuario.pdf) · [Análisis 027](aportes027-analisis-funcional.pdf) | `aportes027` |

## Menú Procesos

| Proceso | Informe | Fuente Clarion |
|---|---|---|
| Afiliados con ART | [Informe 034](aportes034-informe-usuario.pdf) · [Análisis 034](aportes034-analisis-funcional.pdf) | `aportes034` |
| Swiss Medical | [Informe 033](aportes033-informe-usuario.pdf) · [Análisis 033](aportes033-analisis-funcional.pdf) | `aportes033` |
| Jubilados: carga de cápitas, carga de judicializados, actualización y listados (017C, 017J, 017, 017L) | [Informe 017](aportes017-informe-usuario.pdf) · [Análisis 017](aportes017-analisis-funcional.pdf) | `aportes017` + `Jubilados.exe` (`jubilados002`, `jubilados009`, `jubilados004`, `jubilados005`) |
| Vínculo de desempleo | Proceso nuevo (24/11/2026), ver `docs/simulacion-procesos.md` | No existe en Clarion |
| Desempleados | [Informe 025](aportes025-informe-usuario.pdf) · [Análisis 025](aportes025-analisis-funcional.pdf) | `aportes025` |
| Actualiza ULT_Periodo Aporte | [Informe 023](aportes023-informe-usuario.pdf) · [Análisis 023](aportes023-analisis-funcional.pdf) | `aportes023` |

## Bases y archivos

- SQL: **AfiliacionesDB**, **DgiDB**, **WebDB**. Ninguna tabla apunta a DesarrolloDB.
- `PagosMonotributo` (DgiDB): el paquete Aportes solo la lee. Quién la carga está fuera de alcance.
- Archivo local `UltApo.tps` (`UltAporte`): solo lo usa y actualiza el 002. El 023 escribe `TitularPadron.sUltAporte`, no ese TPS. Estructura: `nCuil DECIMAL(11)` + `sUltAporte STRING(6)`, clave `PK_Cuil` con `DUP`, sin cifrar. La copia revisada el 27/10/2026 (modificada el 28/09/2026) tiene 428.381 CUIL y su último período es 202010: no es la que usa hoy el Clarion o el control dejó de actualizarse. Pendiente confirmar.
- Inventario de archivos no SQL: [PDF](archivos-no-sql.pdf). Falta sumar `Afiliado.dat`.

## Restricciones

- T-SQL compatible con SQL Server 2008 R2.
- Informes de presentación y análisis: siempre PDF, además del Markdown.
- Respuestas al área: consulta etiquetada, nombre del informe, sin flechas (escribir “pasa de 43 a 40”).
