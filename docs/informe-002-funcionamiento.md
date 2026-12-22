# Proceso 002 · Actualización de Aportes: qué hace realmente

Sistemas · 25/11/2026

Fuente analizado: `D:\LAR\App10\Aportes10\aportes002.clw`, procedimiento `UpAportes`, fecha 15/11/2021. Funciones auxiliares: `Inicializacion` (`aportes030.clw`) y `EsMonotributista` (`aportes036.clw`). Diccionario: `aportes.clw`.

## Para qué es este informe

El proceso 002 no tiene documentación y quien lo programó ya no está. Este informe describe lo que hace el fuente Clarion **tal como está escrito**, incluidos sus errores. No propone cambios: los hallazgos se juntan al final.

Desde el 25/11/2026 la aplicación web de Aportes simula el 002 replicando este mismo fuente, sin grabar nada. Cada afirmación de este informe se puede comprobar con el Excel de esa simulación.

Cada sección tiene primero la explicación técnica y después un recuadro **En simple** para quien no es de sistemas. Los números entre paréntesis, como (216), son líneas de `aportes002.clw`.

> **Ojo con la versión.** El ejecutable de producción (`aportes.exe`) es del 06/01/2025 y el fuente del 15/11/2021. Se verificó que el ejecutable usa los mismos archivos, pero no que su lógica sea idéntica.

## 1. Resumen

- El 002 cruza dos listas ordenadas por CUIL y CUIT: los vínculos afiliado-empleador (`TitularPadron`) y el último aporte informado por AFIP para cada vínculo (`dbo.Salida`).
- Según encuentre o no aporte, y según la antigüedad del aporte, cambia la **situación de revista** (SR) del titular y de sus familiares.
- Además: da de alta titulares nuevos o recuperados de las tablas de bajas, agrega vínculos nuevos con empleadores, anota el último aporte de cada CUIL en el archivo `UltApo.tps` y registra errores en `DGIAAER`.
- Un aporte cuenta como **vigente** si es de alguno de los últimos tres meses antes del mes en curso, o posterior.
- El programa **no termina solo**: al llegar al final de `Salida` queda en un ciclo sin fin (sección 8).

> **En simple.** Una vez por mes, el 002 mira para cada afiliado si su empleador hizo aportes en los últimos tres meses. Si los hizo, lo deja (o lo vuelve a poner) como activo con cobertura. Si no, lo pasa a "sin aportes". De paso da de alta a gente que aparece aportando y no estaba afiliada, y anota los empleadores nuevos. Tiene varios errores, y uno muy importante: nunca termina solo y hay que cerrarlo.

## 2. Antes de correrlo: los "Pasos previos"

Al abrir el 002 aparece la ventana "Pasos Previos" (`Inicializacion`). Si se cancela, el proceso no corre (72).

| Paso | Texto de la pantalla | Qué implica |
|---|---|---|
| 1 | Copiar el salida al sql. Programa SALWEB | La información de AFIP llega a la tabla `Salida` con otro programa. |
| 2 | En SQLFATSA, AfiliacionesDB. Copiar la tabla SALIDA a DGIAA, y borrar períodos viejos (6 meses) de la tabla SALIDA | Es manual. El 002 lee `Salida` después de este paso. |
| 3 | Borrar la tabla ur.tps | Es manual. Si no se hace, el proceso sigue desde donde quedó la vez anterior (sección "El archivo ur.tps"). |

> **En simple.** Antes de apretar "Aceptar", alguien tiene que haber hecho tres tareas a mano. El programa no controla si se hicieron.

## 3. Qué lee y qué escribe

| Tabla o archivo | Dónde está | Qué hace el 002 |
|---|---|---|
| `TitularPadron` | AfiliacionesDB | Lo recorre entero (vínculos CUIL-CUIT). **No lo modifica**, salvo agregar vínculos nuevos. |
| `Salida` (en el diccionario se llama `DgiAA`) | AfiliacionesDB | Lo recorre entero. Un registro por CUIL y CUIT con el último período de aporte. |
| `Titular` | AfiliacionesDB | Lee y cambia la SR. Da altas. |
| `Familiar` | AfiliacionesDB | Lee y cambia la SR. |
| `Padron` | AfiliacionesDB | Lee la sucursal 0 de cada empleador (filial, centro, provincia, "conversación de pagos"). |
| `Intocables` | AfiliacionesDB | Lee. Saltea a los marcados con `sAportes = 'S'`. |
| `PadronART` | AfiliacionesDB | Lee. Saltea vínculos con una ART. |
| `AfiSituacion`, `TitularB`, `FamiliarB` | AfiliacionesDB | Lee, para decidir altas. |
| `SituacionRevista` | AfiliacionesDB | Lee los días (`nDias`) para calcular la fecha tope en las altas. |
| `AfiAcumulador` | AfiliacionesDB | Toma y suma el número interno para un alta nueva. |
| `PagosMonotributo` | DgiDB | Lee el último pago de monotributo. |
| `DGIAAER` | AfiliacionesDB | Graba los errores. |
| `R:\Archivos\UltApo.tps` | Archivo local | Lee y graba el último período con aporte de cada CUIL. |
| `R:\Archivos\ur.tps` | Archivo local | Lee y graba el último registro procesado. |
| `R:\Archivos\tpt.dat` | Archivo local | Guarda los vínculos nuevos hasta volcarlos a `TitularPadron`. |
| `R:\Archivos\Nombres.dat` | Archivo local | Lee el apellido y nombre para un alta nueva. |
| `R:\Archivos\log.txt` | Archivo local | Lo borra al empezar y anota los intocables. |

> **En simple.** El 002 trabaja sobre la ficha del afiliado y sus familiares, y usa varias listas de apoyo. Cuatro de esas listas son archivos sueltos en el disco `R:`, fuera de la base de datos.

## 4. Conceptos que usa

**Vínculo.** Cada fila de `TitularPadron`: un CUIL (afiliado) con un CUIT (empleador) y una sucursal. Un afiliado puede tener varios.

**Vínculo principal.** El que tiene `sPrimario = 1`. El resto son vínculos comunes.

**Clase del vínculo** (`nClase`). El fuente trata distinto a estas clases. El significado de cada número no está en el código.

| Clase | Qué hace el 002 |
|---|---|
| 11 | Swiss Medical (comentario de la línea 388): pasa a 61 o 60 en lugar de 1 o 20. |
| 7 | Es la que les pone a los vínculos nuevos. Si no es principal, tiene su propia regla. |
| 5 | Si no es principal, tiene su propia regla. |
| 1, 2, 3, 4, 9 | Nunca pasan a "sin aportes". |
| Otras | Si no son principales, el aporte no cambia nada. |

**Período vigente.** Al período del aporte se le suman tres meses y se compara con el primer día del mes en curso (89, 268-270). Ejemplo con una corrida en noviembre de 2026:

| Período del aporte | Más tres meses | ¿Vigente? |
|---|---|---|
| 09/2026 | 01/12/2026 | Sí |
| 08/2026 | 01/11/2026 | Sí (es igual al 01/11/2026) |
| 07/2026 | 01/10/2026 | No |

Los comentarios del fuente muestran que la ventana cambió: de 3 a 2 meses el 22/06/2016 y de vuelta a 3 meses en 06/2020 (72, 269-270).

**Situación de revista (SR).** La descripción oficial de cada código está en la tabla `SituacionRevista` y no se transcribe aquí. Lo que el 002 hace con cada código:

| SR | Uso en el 002 |
|---|---|
| 1 | Con aportes por el vínculo principal. |
| 2 y 3 | Con aportes por un vínculo no principal, sin principal, o alta reciente. Elige 2 cuando la fecha de nacimiento es 01/01/1900. |
| 20 | Sin aportes (vínculo principal). |
| 21 | Si la fecha tope no venció, "sin aportes" no lo toca. |
| 22 y 28 | Sin aportes cuando la empresa tiene marcada "conversación de pagos" (`Padron.lConversacionPagos`). |
| 25 y 27 | Sin aportes, vienen de 2 y de 3. |
| 60 y 61 | Swiss Medical sin aportes y con aportes. |
| 40 a 45 | Solo aparecen en un control que nunca se ejecuta (365-375). |
| 30, 32, 50, 52 | En casi todos los caminos los familiares con estas SR no se tocan (ver "Familiares"). |
| 100 o más | Dado de baja. |

> **En simple.** Cada afiliado puede estar "atado" a uno o más empleadores, y uno de ellos es el principal. Un aporte cuenta si es de los últimos tres meses: en noviembre valen los de agosto en adelante. La "situación de revista" es el número que dice si la persona tiene cobertura y por qué.

## 5. Cómo recorre los datos

El 002 abre `TitularPadron` y `Salida`, las dos ordenadas por CUIL y después por CUIT, y las avanza a la par como dos mazos de cartas ordenados (139-294). En cada vuelta compara el vínculo actual con el aporte actual:

| Comparación | Qué significa | Qué hace |
|---|---|---|
| Mismo CUIL y mismo CUIT | El vínculo tiene aporte | "Empleador con aporte" y avanzan las dos listas. |
| El vínculo va antes que el aporte | El vínculo no tiene aporte en `Salida` | "Sin aportes" y avanza `TitularPadron`. |
| El aporte va antes que el vínculo | El aporte es de un empleador que el afiliado no tiene cargado | "Empleador nuevo" o "CUIL sin vínculos" y avanza `Salida`. |

Antes de comparar, el programa saltea algunos registros:

| Se saltea | Cuándo | Línea |
|---|---|---|
| Vínculos con CUIT especial | 99000000058, 99000000034, 33637617449, 99000000066, 99000000082, 99000000098 (comentario: jubilados, provisorios, jubilados traspasados, monotributistas, desocupados, personal doméstico) | 180-188 |
| Vínculos con una ART | El CUIT está en `PadronART` | 190-198 |
| Otras sucursales del primer empleador del CUIL | Mismo CUIL y mismo CUIT que el primer vínculo leído del CUIL | 165-176 |
| Aportes con CUIL igual a CUIT | Van al control de monotributo (sección 7) y no se usan para nada más | 216-249 |
| Intocables | CUIL del vínculo actual en `Intocables` con `sAportes = 'S'` | 256-266 |

**Importante:** los CUIT especiales, las ART y los intocables se saltean **solo del lado de `TitularPadron`**. Si ese afiliado tiene un aporte en `Salida`, el aporte se procesa igual, como un empleador nuevo (hallazgos H5 y H6).

> **En simple.** El programa pone una al lado de la otra la lista de "a quién tenemos atado a qué empresa" y la de "qué empresa aportó por quién", y las recorre juntas. Si coinciden, hay aporte. Si falta el aporte, no hay. Si sobra un aporte, aparece un empleador que no conocíamos. Algunas personas se saltean, pero solo cuando se mira la primera lista.

## 6. Lógica paso a paso

Esta sección es el algoritmo completo del fuente, escrito en castellano y en el mismo orden de decisiones. Convenciones:

- **"Pedir otro vínculo"** quiere decir que en la vuelta siguiente se lee el próximo registro de `TitularPadron` (variable `Loc:LeerTp`). **"Pedir otro aporte"**, el próximo de `Salida` (`Loc:LeerDgi`). Lo que no se pide se mantiene: el mismo vínculo o el mismo aporte se compara de nuevo en la vuelta siguiente.
- **Vigente** = período del aporte más 3 meses igual o posterior al primer día del mes en curso (`Loc:PeriodoDgi6 >= Loc:Hoy`).
- **Último aporte del vínculo vacío** = `sUltAporte` nulo, en blanco o 000000.
- **Marca "con aportes"** (`Loc:ConAportes`): se borra cada vez que cambia el CUIL y la encienden o apagan las rutinas que se indican.
- **Vínculo pendiente** (`PendienteTP`): copia del vínculo actual. Cuando está marcado, la próxima vez que se pide otro vínculo se vuelve a tomar esa copia en lugar de leer el siguiente.

### Inicio (71-137)

1. Muestra "Pasos Previos". Con "Cancelar", termina.
2. Calcula `Loc:Hoy` = primer día del mes en curso.
3. Borra `log.txt`.
4. Vuelca `tpt.dat` (vínculos nuevos que quedaron de la corrida anterior) a `TitularPadron`: un `Add` por registro. Si falla, graba el error "7 Act. TitularPadron". Borra cada registro de `tpt.dat`.
5. Lee `ur.tps`. Si no existe, lo crea con todo en cero.
6. Se posiciona en `TitularPadron` en el CUIL y CUIT de `ur.tps`, y en `Salida` en el CUIL y CUIT de `ur.tps`. Con `ur.tps` en cero, empieza desde el principio de las dos.
7. Arranca pidiendo otro vínculo y otro aporte.

### Ciclo principal (139-294)

Cada vuelta hace, en orden:

1. **Leer vínculo** (solo si se pidió otro vínculo):
   1. Si hay un vínculo pendiente, lo vuelve a tomar y desmarca el pendiente. Si no, lee el siguiente de `TitularPadron`. Si no quedan, marca fin de `TitularPadron` y pone el CUIT en 99999999999 (el CUIL queda el del último registro).
   2. Si el CUIL es distinto del que guardó como "primer vínculo del CUIL": apaga la marca "con aportes" y guarda este vínculo como primero del CUIL.
   3. Si el CUIL es el mismo y el CUIT también es el del primer vínculo del CUIL (otra sucursal del mismo empleador) y no terminó la lista: pide otro vínculo y vuelve al paso 1.
2. Si el CUIT del vínculo es uno de los seis especiales: pide otro vínculo y vuelve al paso 1.
3. Si el CUIT del vínculo está en `PadronART`: pide otro vínculo y vuelve al paso 1.
4. **Leer aporte** (solo si se pidió otro aporte):
   1. Lee el siguiente de `Salida`. Si no quedan, marca fin de `Salida` y pone CUIL y CUIT en 99999999999.
   2. Si el CUIL del aporte es igual a su CUIT: ejecuta "Monotributo", pide otro aporte y vuelve al paso 1 sin comparar. Con `Salida` terminada esto se repite para siempre (sección 8).
5. Si terminaron las dos listas, termina. Esta línea no se alcanza nunca (sección 8).
6. Si el CUIL del vínculo está en `Intocables` con orden 0 y `sAportes = 'S'`: lo anota en `log.txt`, pide otro vínculo y vuelve al paso 1.
7. Calcula el período del aporte como fecha, ese período más 3 meses y el último aporte del vínculo más 3 meses (0 si está vacío).
8. Ejecuta `ComparaCuiles`.
9. Graba en `ur.tps` el CUIL y CUIT del vínculo y del aporte actuales.

### `ComparaCuiles` (313-363)

1. Si el CUIL del vínculo es igual al del aporte: ejecuta `CuilesIguales` y termina.
2. Si el CUIL del vínculo es menor: ejecuta `SinAportes` y termina.
3. Si el CUIL del vínculo es mayor (el aporte es de un CUIL sin vínculos, o de un empleador con CUIT mayor que todos los del afiliado):
   1. Busca el CUIT del aporte en `Padron` con sucursal 0. Si no está: graba el error "2. No existe el establecimiento" y salta al punto 3.3.
   2. Busca el titular del CUIL del aporte:
      - No existe: ejecuta `AltaTitular`.
      - Existe: ejecuta `ActSitRevista`. Guarda el vínculo actual como pendiente. Si la marca "con aportes" quedó encendida (aporte vigente), ejecuta `GrabaTitularPadron` y apaga la marca.
   3. Pide otro aporte.

### `CuilesIguales` (364-796)

1. Si el CUIL del aporte es igual a su CUIT y el titular está entre 40 y 45: pide otro aporte y termina. No se da nunca, porque el paso 4.2 del ciclo ya saca esos aportes.
2. **Mismo CUIT en el vínculo y en el aporte.** Define "aporte nuevo" = período del aporte igual o posterior al último aporte del vínculo, o último aporte del vínculo vacío.
   1. **Vínculo principal** (`sPrimario = 1`):
      - Aporte nuevo y vigente: busca el titular, sin controlar si lo encontró.
        - SR 1, 2, 3, 20, 21, 22, 25, 27, 28 o 60: pasa a 61 si el vínculo es clase 11; si no, a 1. Enciende "con aportes". Familiares de orden 1 en adelante con SR menor que 100 y distinta de 30, 32, 50 y 52 pasan a la misma SR. Graba el titular y anota el período en `UltApo.tps`.
        - Si no, y la SR es 1 o 61 (en la práctica, 61): cambia en memoria el último aporte del vínculo y anota el período en `UltApo.tps`.
        - Otra SR: nada.
      - Aporte nuevo pero vencido: ejecuta `SinAportes`.
      - Aporte no nuevo: ejecuta "Camino UltApo".
   2. **Clase 7** (no principal):
      - Aporte nuevo y vigente: busca el titular, sin controlar.
        - SR 25, 27 o 28: pasa a 2 si la fecha de nacimiento es 01/01/1900; si no, a 3. Enciende "con aportes". Los familiares no cambian.
        - SR 20, 21, 22 o 60: pasa a 61 si era 60; si no, a 1. Familiares de orden 1 en adelante: los de 30, 32, 50 y 52 se saltean, y los de 2, 3, 20, 21, 22, 25, 27, 28 o 60 pasan a la SR del titular.
        - Siempre, cambie o no la SR: graba el titular, cambia en memoria el último aporte del vínculo y anota el período en `UltApo.tps`.
      - Aporte nuevo pero vencido, o aporte no nuevo: ejecuta "Camino UltApo".
   3. **Clase 5** (no principal):
      - Aporte nuevo y vigente: busca el titular, sin controlar.
        - SR 2, 3, 20, 21, 25, 27 o 28: pasa a 1. Familiares de orden 1 en adelante: los de 30, 32, 50 y 52 se saltean, y los de 2, 3, 20, 21, 22, 25, 27 o 28 pasan a 1. Graba el titular, cambia en memoria el último aporte del vínculo y anota el período en `UltApo.tps`.
        - Otra SR: nada.
      - Aporte nuevo pero vencido, o aporte no nuevo: ejecuta "Camino UltApo".
   4. **Otra clase no principal:** nada.
   5. Pide otro vínculo y otro aporte.
3. **CUIT del vínculo menor que el del aporte:** ejecuta `SinAportes`. El aporte se mantiene para el vínculo siguiente.
4. **CUIT del vínculo mayor que el del aporte** (empleador nuevo para el afiliado):
   1. Busca el CUIT del aporte en `Padron` con sucursal 0.
      - Está: busca el titular. Si no existe, ejecuta `AltaTitular`. Si existe, ejecuta `ActSitRevista`, guarda el vínculo actual como pendiente y ejecuta `GrabaTitularPadron`, sea el aporte vigente o no.
      - No está: si el período del aporte más 3 meses es **posterior** al primer día del mes y el titular existe, ejecuta `ActSitRevista`. Graba el error "1. No existe el establecimiento".
   2. Pide otro aporte. El vínculo se mantiene.

### Camino UltApo (494-507, 607-620, 623-636, 724-737 y 740-753)

1. Busca el CUIL en `UltApo.tps`.
   - **Está:** arma el texto AAAAMM del período anotado más 3 meses y lo compara con `Loc:Hoy`. Clarion lo compara como números (por ejemplo 202611 contra unos 82.000), así que nunca da menor y **no ejecuta `SinAportes`** (H4).
   - **No está:** si el último aporte del vínculo más 3 meses es anterior al primer día del mes (o está vacío, porque entonces vale 0), ejecuta `SinAportes`.

### `SinAportes` (1152-1370)

1. Recalcula el último aporte del vínculo más 3 meses.
2. Si no es anterior al primer día del mes y no está vacío: pide otro vínculo y termina.
3. Si la clase del vínculo es 1, 2, 3, 4 o 9: pide otro vínculo y termina.
4. Busca el titular. Si no lo encuentra, muestra "No se encuentra el titular… No debería ocurrir" y **sigue con los datos del titular anterior** (H11).
5. Si la SR es 21 y la fecha tope es de hoy en adelante: pide otro vínculo y termina.
6. Si el CUIL está en `UltApo.tps` y ese período más 3 meses es igual o posterior al primer día del mes: enciende "con aportes".
7. Si "con aportes" sigue apagada: busca el vínculo principal del CUIL. Si su CUIT es uno de los seis especiales, enciende "con aportes".
8. Según la SR del titular, y solo si "con aportes" está apagada:
   - **1, 61, 20 o 21:** busca la empresa del vínculo en `Padron` con sucursal 0.
     - No está: graba el error "3. No existe el establecimiento", con el CUIT del aporte.
     - Está: nueva SR 22 si la empresa tiene `lConversacionPagos`; si no, 20. Si el vínculo es clase 11, 60. Graba el titular. Familiares de orden 1 en adelante, salvo más de 100 y 30, 32, 50 y 52, pasan a la misma SR. Si el último aporte del vínculo más 3 meses es anterior al aporte actual más 3 meses (o está vacío), y el vínculo y el aporte son del mismo CUIL y CUIT: cambia en memoria el último aporte del vínculo y anota el período en `UltApo.tps`.
   - **2 o 3:** igual, con la nueva SR 28 si la empresa tiene `lConversacionPagos`; si no, 25 (desde 2) o 27 (desde 3). El error es "4. No existe el establecimiento".
   - **Otra SR:** nada.
9. Pide otro vínculo.

### `ActSitRevista` (807-874)

1. Enciende "con aportes".
2. Busca un vínculo principal del CUIL del aporte (`sPrimario = '1'`), de cualquier CUIT.
3. Si el aporte es vigente: nueva SR 61 si el principal es clase 11, 1 si hay otro principal, 2 si no hay principal. Enciende "con aportes".
4. Si está vencido: nueva SR 60 si el principal es clase 11, 20 si hay otro principal, 25 si no hay principal. Apaga "con aportes".
5. Graba el titular con la nueva SR, sin mirar la que tenía (H6).
6. Familiares (todos los órdenes), salvo más de 100 y 30, 32, 50 y 52: pasan a la misma SR.

### `AltaTitular` (875-1151)

1. Si el aporte no es vigente: termina.
2. Documento = dígitos 3 a 10 del CUIL.
3. Busca el documento (tipo 3) en `AfiSituacion`. Si aparece con SR menor que 100: suma un error, graba "Alta Titular. Documento Repetido" y termina.
4. Busca el CUIL como titular (orden 0) en `AfiSituacion`.
   - **No está:** vuelve a buscar el documento.
     - **Aparece:** si la SR es mayor que 100, termina. Si está dado de baja (`nEstado = 0`) y es familiar (orden mayor que 0): toma de `FamiliarB` el registro más nuevo de ese documento. Si lo encuentra, **o si encontró uno antes en esta corrida** (H10), da de alta al titular con esos datos: SR 3 si el período más 3 meses es posterior a hoy; si no, 27 con fecha tope = hoy + días de la SR 27. Guarda el vínculo como pendiente y ejecuta `GrabaTitularPadron`. En los otros casos no hace nada.
     - **No aparece:** alta nueva. Número interno = último de `AfiAcumulador` + 1. Apellido de `Nombres.dat` (o "Informado por DGI"), sexo del aporte, provincia de la empresa, fecha de nacimiento 01/01/1900, fecha de alta hoy, plan médico 1. SR 2 si el período más 3 meses es posterior a hoy; si no, 25. Fecha tope = hoy + días de la SR. Guarda una copia del vínculo, pero no lo marca pendiente. Ejecuta `GrabaTitularPadron`.
   - **Está:** si la SR es mayor que 100, termina. Toma el registro más nuevo de `TitularB` del CUIL. Si lo encuentra, da de alta al titular con esos datos: SR 3 o 27 (mismo criterio), fecha tope = hoy + días de la SR. Guarda el vínculo como pendiente y ejecuta `GrabaTitularPadron`.

### `GrabaTitularPadron` (1371-1402)

1. Agrega a `tpt.dat` el vínculo CUIL y CUIT del aporte: sucursal 0, filial y centro de la empresa, no principal, clase 7, último aporte = período del aporte, fecha de ingreso 01/01/1920.
2. Si ya estaba en `tpt.dat`: suma un error y graba "3 Agr. TitularPadron".

### Monotributo (216-249 y `EsMonotributista`)

1. Toma el período más alto de `PagosMonotributo` del CUIL. Si no hay pagos, termina.
2. Le suma 4 meses y lo compara como texto AAAAMM con el mes en curso. Si es anterior, termina.
3. Busca el titular. Si no existe, o si su SR no es 1, 2 ni 21, termina.
4. Pasa al titular a 20. Pasa a 20 a todos sus familiares con SR menor que 100.

## 7. Qué hace en cada caso

### Aporte con CUIL igual a CUIT: monotributo (216-249)

El aporte es de alguien que se paga a sí mismo. Se llama a `EsMonotributista`: busca el último período de `PagosMonotributo` del CUIL, le suma 4 meses y lo compara como texto AAAAMM con el mes en curso.

Si el resultado da igual o posterior al mes en curso, y el titular está en 1, 2 o 21:

- El titular pasa a 20.
- Todos sus familiares con SR menor que 100 pasan a 20, **incluidos** los de 30, 32, 50 y 52.

En noviembre de 2026 entra quien tiene un último pago de 07/2026 o posterior. Sin pagos, o con un pago más viejo, no hace nada.

> **En simple.** Si en la lista de AFIP aparece alguien que aporta como su propio empleador y está al día con el monotributo, el 002 le saca la cobertura de "activo" a él y a toda su familia. Es lo contrario de lo que uno esperaría; hay que preguntar por qué (H12).

### Empleador con aporte: mismo CUIL y CUIT (377-759)

Primero se decide si el aporte es **nuevo**: el período de `Salida` es igual o posterior al último aporte anotado en el vínculo (`TitularPadron.sUltAporte`), o ese dato está vacío o en 000000.

**Vínculo principal, aporte nuevo y vigente (381-489):**

| SR del titular | Pasa a | Familiares |
|---|---|---|
| 1, 2, 3, 20, 21, 22, 25, 27, 28, 60 | 1 (61 si el vínculo es clase 11) | Los de orden 1 en adelante, con SR menor que 100 y distinta de 30, 32, 50 y 52, pasan a la misma SR. |
| 61 | Queda en 61 | No cambian. |
| Cualquier otra | No cambia | No cambian. |

En los dos primeros casos se anota el período en `UltApo.tps`.

**Vínculo principal, aporte nuevo pero vencido:** va a "Sin aportes".

**Vínculo clase 7 no principal, aporte nuevo y vigente (513-605):**

| SR del titular | Pasa a | Familiares |
|---|---|---|
| 25, 27, 28 | 2 si la fecha de nacimiento es 01/01/1900; si no, 3 | No cambian. |
| 20, 21, 22 | 1 | Los que están en 2, 3, 20, 21, 22, 25, 27, 28 o 60 pasan a 1. |
| 60 | 61 | Los mismos pasan a 61. |
| Cualquier otra | No cambia, pero el titular **se regraba igual** (queda marcado como modificado y para transmitir) | No cambian. |

Siempre anota el período en `UltApo.tps`.

**Vínculo clase 5 no principal, aporte nuevo y vigente (642-722):**

| SR del titular | Pasa a | Familiares |
|---|---|---|
| 2, 3, 20, 21, 25, 27, 28 | 1 | Los que están en 2, 3, 20, 21, 22, 25, 27 o 28 pasan a 1. |
| Cualquier otra | No cambia | No cambian. |

Solo en el primer caso anota el período en `UltApo.tps` (H19).

**Vínculo no principal de otra clase:** no hace nada.

**Aporte que no es nuevo (cualquier clase), o clase 5 o 7 con aporte vencido:** el programa busca el CUIL en `UltApo.tps` (494-507 y equivalentes).

- **Si el CUIL está en `UltApo.tps`:** arma el período más tres meses como texto (por ejemplo, "202611") y lo compara con el primer día del mes, que Clarion guarda como número de días (unos 82.000). Clarion compara número contra número: 202.611 nunca es menor que 82.000, así que **por este camino nunca hay "sin aportes"**. Es el error llamado 6.1 en los informes anteriores (H4).
- **Si el CUIL no está:** si el último aporte del vínculo más tres meses es anterior al mes en curso (o está vacío), va a "Sin aportes".

> **En simple.** Si el empleador principal aportó hace poco, la persona y su familia quedan como activos. Si el que aportó es un empleador secundario, hay reglas parecidas con algunas diferencias. Cuando el aporte es viejo, un error del programa hace que, a la mayoría, no se le saque la cobertura.

### Vínculo sin aporte: "Sin aportes" (1152-1370)

Se llega aquí cuando el vínculo no tiene aporte en `Salida` o cuando lo derivan los casos anteriores. Todas estas condiciones tienen que cumplirse para que el titular cambie:

1. El último aporte del vínculo (`sUltAporte`) está vacío, en 000000, o más tres meses es anterior al mes en curso.
2. La clase del vínculo no es 1, 2, 3, 4 ni 9.
3. El titular no está en 21 con fecha tope de hoy en adelante.
4. El CUIL no tiene en `UltApo.tps` un período que, más tres meses, llegue al mes en curso. Esta vez la comparación es entre fechas y funciona bien.
5. El vínculo principal del CUIL no es uno de los seis CUIT especiales.
6. Ningún vínculo anterior del mismo CUIL, en esta misma corrida, dejó marcado que hay aportes (ver "El orden importa").
7. El empleador del vínculo existe en `Padron` con sucursal 0. Si no existe, no cambia nada y graba el error 3 o 4.

| SR del titular | Pasa a |
|---|---|
| 1, 61, 20, 21 | 22 si la empresa tiene "conversación de pagos"; si no, 20. Si el vínculo es clase 11, 60. |
| 2 | 28 si la empresa tiene "conversación de pagos"; si no, 25. |
| 3 | 28 si la empresa tiene "conversación de pagos"; si no, 27. |
| Cualquier otra | No cambia. |

Familiares de orden 1 en adelante, salvo los de más de 100 y los de 30, 32, 50 y 52, pasan a la misma SR. Un titular que ya está en 20 se regraba en 20.

> **En simple.** Si por ese empleador no llegó nada en los últimos tres meses, y la persona no aporta por otro lado según el archivo de últimos aportes, pasa a "sin aportes" junto con su familia. Hay excepciones: algunos tipos de vínculo, el período de gracia (21) y quienes tienen como principal un código especial (jubilados, doméstico, etc.).

### Empleador nuevo para un afiliado que ya tiene vínculos (763-794)

El aporte es de un CUIT que el CUIL no tiene en `TitularPadron`, y el afiliado **sí tiene otro vínculo con un número de CUIT mayor**.

| Situación | Qué hace |
|---|---|
| El empleador está en `Padron` (sucursal 0) y el titular existe | Cambia la SR según "Cambio por empleador nuevo" y **siempre** agrega el vínculo nuevo, aunque el aporte sea viejo. |
| El empleador está en `Padron` y el titular no existe | Intenta un alta (ver "Altas"). |
| El empleador no está en `Padron` | Si el aporte es del mes en curso menos 2 o posterior y el titular existe, cambia la SR igual. Graba el error 1. |

### CUIL sin vínculos, o empleador nuevo con número de CUIT mayor (322-361)

El aporte es de un CUIL que no tiene vínculos, o de un empleador nuevo cuyo CUIT es mayor que todos los del afiliado.

| Situación | Qué hace |
|---|---|
| El empleador está en `Padron` y el titular existe | Cambia la SR según "Cambio por empleador nuevo". Agrega el vínculo **solo si el aporte es vigente**. |
| El empleador está en `Padron` y el titular no existe | Intenta un alta. |
| El empleador no está en `Padron` | Graba el error 2. |

> **En simple.** Cuando aparece una empresa nueva para una persona, el programa la carga y actualiza la cobertura. Pero hace cosas distintas según el número de CUIT de la empresa nueva sea mayor o menor que el de las que ya tenía, algo que no tiene sentido para el negocio (H7).

### Cambio por empleador nuevo (807-874, rutina `ActSitRevista`)

Busca si el CUIL tiene un vínculo principal (cualquiera, incluidos los CUIT especiales):

| Aporte | Tiene principal | Pasa a |
|---|---|---|
| Vigente | Sí | 1 (61 si el principal es clase 11) |
| Vigente | No | 2 |
| Vencido | Sí | 20 (60 si el principal es clase 11) |
| Vencido | No | 25 |

**No mira la SR actual:** cambia la de cualquier titular, también jubilados, monotributistas, doméstico, Swiss o intocables (H6). Los familiares (todos los órdenes), salvo los de más de 100 y los de 30, 32, 50 y 52, pasan a la misma SR.

> **En simple.** Con una empresa nueva, la persona queda activa si el aporte es reciente y "sin aportes" si es viejo, sin importar qué cobertura tenía antes.

### Altas (875-1151, rutina `AltaTitular`)

Solo con aporte vigente. El número de documento es el CUIL sin los dos primeros dígitos ni el último.

1. Si el documento ya está en `AfiSituacion` con SR menor que 100: no da el alta y graba el error "Documento Repetido".
2. Si el CUIL nunca fue titular:
   - Si el documento no aparece en `AfiSituacion`: **alta nueva**. Número interno de `AfiAcumulador`, apellido de `Nombres.dat` (o "Informado por DGI"), sexo informado por AFIP, provincia de la empresa, fecha de nacimiento 01/01/1900, SR 2 y fecha tope igual a hoy más los días de la SR.
   - Si el documento es de un **familiar dado de baja** (SR exactamente 100): da de alta un titular con los datos del último registro de `FamiliarB` de ese documento, SR 3 o 27.
3. Si el CUIL fue titular y está dado de baja (SR hasta 100): da de alta con los datos del último registro de `TitularB`, SR 3 o 27, con fecha tope.

En todos los casos agrega el vínculo nuevo.

**SR del alta:** 2 o 3 si el período del aporte más tres meses es **posterior a hoy**; si no, 25 o 27. Acá compara con el día de hoy y no con el primero del mes. Un aporte de hace exactamente tres meses (agosto en una corrida de noviembre) da el alta directamente en 25 o 27, sin cobertura (H9).

> **En simple.** Si alguien aparece aportando y no está afiliado, el programa lo afilia. Si antes había sido afiliado o familiar, recupera sus datos. Si el aporte tiene justo tres meses, lo afilia ya sin cobertura.

### Vínculo nuevo (1371-1402 y 1403-1424)

Va a `tpt.dat` con sucursal 0, filial y centro de la empresa, no principal, clase 7 y como último aporte el período informado. Se vuelca a `TitularPadron` **al comenzar** la corrida (111) y, en teoría, al terminar (296). Como la corrida nunca termina (sección 8), en la práctica entran al mes siguiente.

### Familiares

| Caso | Qué familiares cambian |
|---|---|
| Monotributo | Todos con SR menor que 100, **incluidos** 30, 32, 50 y 52. |
| Principal con aporte | Orden 1 en adelante, SR menor que 100, salvo 30, 32, 50 y 52. |
| Clase 7 con aporte | Solo los que están en 2, 3, 20, 21, 22, 25, 27, 28 o 60. |
| Clase 5 con aporte | Solo los que están en 2, 3, 20, 21, 22, 25, 27 o 28. |
| Sin aportes | Orden 1 en adelante, salvo más de 100 y 30, 32, 50 y 52 (**la SR 100 se toca**). |
| Cambio por empleador nuevo | Todos los órdenes, salvo más de 100 y 30, 32, 50 y 52 (**la SR 100 se toca**). |

En los caminos de clase 5 y 7 hay un bloque que pasaría a los familiares de 30, 32, 50 y 52 con alta anterior al 25/09/1998. No se ejecuta nunca, porque una línea anterior ya los saltea (537 y 655).

### Errores (`DGIAAER`)

Copia el aporte de `Salida` con una observación (797-806):

| Observación | Cuándo |
|---|---|
| 1. No existe el establecimiento | Empleador nuevo (con CUIT mayor cargado) sin sucursal 0 en `Padron`. |
| 2. No existe el establecimiento | CUIL sin vínculos o CUIT mayor, sin sucursal 0 en `Padron`. |
| 3. y 4. No existe el establecimiento | "Sin aportes" con la empresa del vínculo fuera de `Padron`. **Muestra el CUIT del aporte, no el del vínculo** (H15). |
| Alta Titular. Documento Repetido | El documento ya es de un afiliado activo. |
| 3 Agr. TitularPadron | El vínculo nuevo ya estaba en `tpt.dat`. |
| 7 Act. TitularPadron | Al volcar `tpt.dat`, el vínculo ya existía. |
| Act. Titular / Act. Familiar / Agr. Titular | Falló la grabación. |

La tabla no se vacía. Si el CUIL y CUIT ya tienen una fila de otra corrida, el error nuevo no se graba y no hay aviso (H16).

### El archivo `UltApo.tps`

Guarda un período por CUIL: el último aporte visto de **cualquier** empleador.

- **Se graba** con aporte vigente del principal, de clase 7 o de clase 5 (solo si cambió la SR) y en "Sin aportes" cuando el vínculo coincide con el aporte. Si el CUIL no estaba, lo agrega; si estaba, solo lo reemplaza por un período más nuevo.
- **Se lee** en "Sin aportes" (la condición 4, que funciona) y en el camino del error 6.1 (que nunca da de baja).
- La copia de producción (`R:\Archivos\UltApo.tps`) tiene 428.381 CUIL y su último período es 10/2020: no se actualiza desde entonces (ver `informe-ur-ultapo.md`).

### El archivo `ur.tps`

Guarda el último vínculo y el último aporte procesados (284-291). Al empezar, el programa sigue desde ahí (113-137). **Nunca lo vuelve a cero:** depende del paso 3 manual. El de producción fue creado el 03/11/2020 y apunta al final del padrón, así que cada corrida empieza por el final (ver `informe-ur-ultapo.md`).

> **En simple.** El programa usa dos archivos de apoyo: uno con "la última vez que esta persona aportó" y otro con "por dónde iba". El segundo nunca se borra solo, y desde 2020 el programa arranca siempre desde el final.

### El orden importa

- **Marca "con aportes" del CUIL.** Mientras recorre los vínculos de un mismo CUIL, el programa guarda si alguno ya tuvo aporte. Los vínculos que vienen después ya no le sacan la cobertura, pero los que vinieron antes sí. Como el orden es por número de CUIT, una persona puede pasar a 20 por un empleador viejo y volver a 1 por el principal en la misma corrida.
- **Doble evaluación.** Cuando aparece un empleador nuevo en medio de los vínculos de un CUIL, el programa "guarda" el vínculo actual (`PendienteTP`) y, más adelante, lo vuelve a leer. Si no es el primer vínculo del CUIL, se evalúa dos veces, la segunda contra el aporte siguiente, y puede terminar en "Sin aportes".
- **Dos sucursales del mismo empleador.** Solo se saltean las sucursales repetidas del primer empleador del CUIL. Las de otro empleador se evalúan, y la segunda sucursal no encuentra aporte y puede ir a "Sin aportes".

> **En simple.** El resultado para una persona puede depender del número de CUIT de sus empleadores y de si una empresa tiene dos sucursales cargadas, no solo de si hubo aportes.

## 8. Cómo termina: ciclo sin fin

Cuando se acaba `Salida`, el programa pone CUIL y CUIT en 99999999999 (205-207). Como quedan iguales, la línea 216 los toma como un aporte de monotributo y vuelve al principio. Eso se repite para siempre:

- No llega a la línea 254, donde terminaría, ni al volcado final de vínculos (296).
- Los vínculos con CUIL mayor que el último CUIL de `Salida` **nunca se evalúan**: a esas personas nunca se les saca la cobertura por falta de aportes.
- Alguien tiene que cerrar el programa a mano. `ur.tps` queda en el último registro procesado, que es justamente lo que hace falta borrar en el paso 3.

Si `TitularPadron` terminara antes que `Salida`, también quedaría en un ciclo sin fin, llamando una y otra vez a "Sin aportes" con el último registro.

Además, varios errores muestran un mensaje en pantalla que frena todo hasta que alguien aprieta "Aceptar": titular no encontrado en "Sin aportes", errores de `UltApo.tps` y errores de las consultas SQL.

> **En simple.** El programa no sabe cuándo terminó. Al final de la lista se queda "pensando" para siempre y hay que cerrarlo a la fuerza. Lo que quedaba por revisar no se revisa nunca.

## 9. Hallazgos

| # | Hallazgo | Consecuencia |
|---|---|---|
| H1 | Ciclo sin fin al terminar `Salida` (sección 8). | Nunca termina. Los últimos CUIL no se evalúan. Los vínculos nuevos entran al mes siguiente. |
| H2 | `ur.tps` no vuelve a cero solo. | Desde 11/2020 las corridas arrancan desde el final y no procesan. |
| H3 | El 002 no graba `TitularPadron.sUltAporte`: lo cambia solo en memoria. | Depende de que otro proceso (el 023) lo actualice. |
| H4 | Error 6.1: compara un texto AAAAMM con una fecha Clarion. | Si el aporte no es nuevo y el CUIL está en `UltApo.tps`, nunca hay "sin aportes". |
| H5 | Los CUIT especiales, las ART y los intocables se saltean solo del lado de `TitularPadron`. | Su aporte en `Salida` se procesa como empleador nuevo: les cambia la SR y les agrega el vínculo. |
| H6 | El cambio por empleador nuevo no mira la SR actual. | Puede pasar a 1, 2, 20 o 25 a jubilados, monotributistas, doméstico o intocables. |
| H7 | Empleador nuevo: el vínculo se graba siempre o solo con aporte vigente según el número de CUIT. | Mismo caso, distinto resultado. |
| H8 | Con un CUIT mayor cargado, agrega vínculos con aportes viejos. | Se cargan empleadores de hace años. |
| H9 | El alta compara con el día de hoy y no con el primero del mes. | Un aporte de hace tres meses da el alta sin cobertura (25 o 27). |
| H10 | `Encontrado#` no se vuelve a cero (926-928). | Un familiar levantado puede tomar los datos de **otra persona** levantada antes en la misma corrida. |
| H11 | No controla si encontró al titular (383, 515, 643, 1164). | Sigue con los datos del afiliado anterior en memoria. |
| H12 | Monotributo vigente pasa a 20 a titular y familiares. | Incluye familiares de 30, 32, 50 y 52. Falta saber si es intencional. |
| H13 | Clase 7 con aporte regraba al titular aunque la SR no cambie. | Lo marca como modificado y para transmitir. |
| H14 | El orden por número de CUIT decide el resultado. | Doble evaluación y la marca "con aportes" (sección "El orden importa"). |
| H15 | Los errores 3 y 4 muestran el CUIT del aporte, no el del vínculo. | El error apunta a otra empresa. |
| H16 | `DGIAAER` no se vacía y una clave repetida no se graba ni avisa. | Faltan errores de las corridas nuevas. |
| H17 | La consulta por documento pide el índice `PorTipoNroDocumento`; en el diccionario figura como `PorDocumento`. | Si en SQL no existe con ese nombre, la consulta falla, aparece un mensaje y el alta se decide como si el documento no existiera. A verificar. |
| H18 | "Sin aportes" y "Cambio por empleador nuevo" excluyen familiares de más de 100, no de 100 o más. | Un familiar en SR 100 cambia de situación. |
| H19 | Clase 5: si el titular ya está en 1, no se graba `UltApo.tps`. | El último aporte queda desactualizado. |
| H20 | No usa transacciones; cada grabación es independiente. | Si se corta en el medio, quedan titulares cambiados sin sus familiares. |

## 10. Qué falta confirmar

1. **Quien corre el 002:** ¿termina solo o lo cierra a mano? Confirma H1.
2. **Área de Aportes:** ¿por qué un monotributista al día pasa a 20 (H12)?
3. **Área de Aportes:** significado de las clases 1, 2, 3, 4, 5, 7 y 9.
4. **Sistemas:** descripción oficial de cada SR (`SELECT nSituacionRevista, sDescripcion, nDias FROM SituacionRevista`), para completar la sección 4.
5. **Sistemas:** nombre real del índice de `AfiSituacion` (H17).
6. **Sistemas:** que `aportes.exe` (06/01/2025) se compiló desde este fuente (15/11/2021).

## Anexo: mapa del fuente

| Líneas | Rutina | Qué hace |
|---|---|---|
| 71-137 | Inicio | Pasos previos, apertura, volcado de `tpt.dat`, posición desde `ur.tps`. |
| 139-294 | Ciclo principal | Lee las dos listas, saltea, monotributo, intocables, calcula períodos, compara y graba `ur.tps`. |
| 296-312 | Fin | Volcado de `tpt.dat` y cierre. No se alcanza (sección 8). |
| 313-363 | `ComparaCuiles` | Decide entre "mismo CUIL", "sin aportes" y "CUIL sin vínculos". |
| 364-796 | `CuilesIguales` | Mismo CUIL: empleador con aporte, sin aportes o empleador nuevo. |
| 797-806 | `GrabaError` | Fila en `DGIAAER`. |
| 807-874 | `ActSitRevista` | Cambio por empleador nuevo. |
| 875-1151 | `AltaTitular` | Altas nuevas y recuperadas. |
| 1152-1370 | `SinAportes` | Pase a sin aportes. |
| 1371-1402 | `GrabaTitularPadron` | Vínculo nuevo a `tpt.dat`. |
| 1403-1424 | `GrabaTpTemp` | Vuelca `tpt.dat` a `TitularPadron`. |
| 1425-1447 | `ActualizaFamiliar` | Graba un familiar. |
