# Archivos ur.tps y UltApo.tps del proceso 002

Actualización de Aportes · Sistemas · 02/11/2026

## Resumen

La **Actualización de Aportes (proceso 002)** se ejecuta todos los meses, pero **desde noviembre de 2020 no recorre el padrón**: cada corrida empieza por el final y termina sin procesar afiliados.

La causa es que **no se borra el archivo `ur.tps` antes de cada corrida**, como pide el paso 3 de la pantalla "Pasos Previos".

Una consecuencia visible es que la lista del último aporte por CUIL (`UltApo.tps`) está **congelada en el período 10/2020**.

## Qué es cada archivo

Los dos están en `R:\Archivos`, la carpeta del programa `aportes.exe`, y **solo los usa el proceso 002**.

| Archivo | Para qué sirve |
|---|---|
| `ur.tps` | Es un **señalador**: guarda el último afiliado procesado para que, si la corrida se corta, la siguiente siga desde ahí. Hay que borrarlo antes de cada corrida mensual para que el proceso empiece desde el principio. |
| `UltApo.tps` | Guarda el **último período en que cada CUIL tuvo aporte**, con cualquier empleador. Sirve para no dar de baja a quien dejó una empresa pero aporta por otra. |

## Qué encontramos

| Dato | Valor | Qué indica |
|---|---|---|
| Creación de `ur.tps` | 03/11/2020 08:45 | Desde esa fecha nunca se borró. Si se borrara, el proceso lo crearía de nuevo con fecha nueva. |
| Última modificación de `ur.tps` | 01/10/2026 10:42 | El proceso 002 se usó en octubre. |
| Contenido de `ur.tps` | CUIL/CUIT 30-65485516-8 | Es uno de los últimos registros del padrón: cada corrida arranca ahí y termina enseguida. |
| Último período en `UltApo.tps` | 10/2020 | Coincide con la última corrida completa, de noviembre de 2020. |
| Contenido de `UltApo.tps` | 428.381 CUIL | Es idéntico, byte por byte, a una copia guardada en noviembre de 2022: no cambió en por lo menos cuatro años. |

## Por qué pasa

1. Al empezar, el proceso 002 lee en `ur.tps` dónde quedó la vez anterior y sigue desde ese afiliado.
2. Al terminar, deja anotado el último afiliado. **No lo vuelve a cero.**
3. Volver a cero depende de una tarea manual: borrar `ur.tps` antes de correr el proceso. Es el paso 3 de "Pasos Previos".
4. Ese paso no se hace desde noviembre de 2020. Cada mes el proceso abre, se posiciona al final del padrón y termina sin trabajar.

## Consecuencias

- **Confirmado:** `UltApo.tps` no se actualiza desde 10/2020.
- **A confirmar:** si el proceso 002 no recorre el padrón, tampoco hace el resto de su trabajo. Es decir, no pasa a activo a quien vuelve a aportar, no da de baja a quien dejó de aportar y no da de alta los vínculos con empleadores nuevos. Hay que confirmarlo en la base de datos antes de sacar conclusiones.

## Qué no hay que hacer

**No borrar `ur.tps` para "arreglarlo" sin un análisis previo.** La corrida siguiente aplicaría de una sola vez seis años de cambios, incluida la baja de afiliados que hoy figuran activos. Además, con `UltApo.tps` congelado en 2020, el control "aporta por otro empleador" no protegería a nadie, y las bajas serían más de las que corresponden.

## Próximos pasos propuestos

| # | Paso | Responsable |
|---|---|---|
| 1 | Confirmar en la base, con una consulta de solo lectura, la última vez que el proceso 002 modificó afiliados. | Sistemas |
| 2 | Medir el impacto: la nueva aplicación web de Aportes simula el proceso 002 completo sin grabar nada y lista qué cambiaría en cada afiliado. | Sistemas y Aportes |
| 3 | Con ese listado, decidir cómo ponerse al día. | Aportes |
| 4 | En el sistema nuevo, que el proceso vuelva solo al principio al terminar, sin depender de un paso manual. | Sistemas |

## Anexo para Sistemas

**Fuentes revisados:** `D:\LAR\App10\Aportes10\aportes002.clw` (procedimiento `UpAportes`) y `aportes.clw`. En `D:\Sistemas Clarion 11\App10` ningún programa usa estos archivos.

**Declaraciones:**
- `ur.tps`: `UltRegistro FILE,DRIVER('TOPSPEED'),NAME('archivos\ur.tps'),CREATE` (`aportes.clw:823`).
- `UltApo.tps`: `UltAporte FILE,DRIVER('TOPSPEED'),NAME('Archivos\UltApo.tps'),CREATE`, con clave `PK_Cuil` (`aportes.clw:459`).

**Uso de `ur.tps`:** se lee al arrancar (`aportes002.clw` 113-136) y se graba en cada vuelta del bucle (284-291). Ningún punto del código lo vuelve a cero.

**Escrituras en `UltApo.tps`:** `Add`/`Put` en `aportes002.clw` 442/449, 473/480, 593/600, 709/716, 1265/1269 y 1344/1348.

**Otros puntos detectados:**
- **Ruta relativa con `CREATE`:** si el programa se abre desde otra carpeta, crea archivos nuevos y vacíos sin avisar.
- **Clase 5:** si el titular ya está en SR 1, no se actualiza `UltApo.tps`, porque el `Add`/`Put` (704-720) quedó dentro del `If` de la línea 645.
- **Errores sin aviso:** en la rutina `SinAportes` (1265-1273 y 1344-1352) no se controla si la grabación falló.
- **Versión del programa:** `aportes.exe` es del 06/01/2025 y los fuentes `.clw` del 15/11/2021. Se verificó que el ejecutable usa los mismos dos archivos, pero no que su lógica sea idéntica a la de los fuentes.
