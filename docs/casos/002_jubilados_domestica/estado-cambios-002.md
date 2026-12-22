# Proceso 002 y procesos de aportes: estado de los cambios

Actualización de Aportes · 06/11/2026

## Resumen

- Se aplicaron en la simulación web todas las decisiones de la respuesta al informe *Casos revisados del proceso 002: jubilados y personal doméstico* (03/11/2026) y a las consultas que siguieron.
- La regla de no tocar a los afiliados dados de baja ni a los que están en situación 30, 32, 50 o 52 se aplica ahora en **todos los procesos de aportes**.
- La aplicación sigue en modo prueba: **simula y no modifica la base**.
- **Falta:** publicar la nueva versión en el entorno de prueba y correr una simulación completa del 002 para revisar los resultados.

## Decisiones aplicadas en el proceso 002

| Tema | Decisión del área | Qué hace ahora la simulación |
|---|---|---|
| Afiliados protegidos | Opción B | No modifica a quien tiene su afiliación principal en jubilados (99000000082), personal doméstico (99000000098), monotributo (99000000034), adherentes (99000000058) o desempleados (33637617449), ni a quien está en situación 30, 32, 50 o 52. Queda la línea "protegido" en el registro. |
| Provisorios (99000000066) | No es protegido | Es un código interno: por ese CUIT nunca entran aportes. Si entran aportes por otro CUIT y están vigentes, pasa a 1; si no, a 20. El programa anterior, en cambio, no lo pasaba a "sin aportes". |
| Monotributo vigente | Pago del mes anterior o posterior | En noviembre de 2026 sirve un pago de octubre de 2026 en adelante. Antes se tomaba el último pago más 4 meses. |
| Altas de titulares | No se dan altas | No da altas nuevas ni recupera a quien estuvo afiliado antes. Queda la línea "aporte vigente sin titular activo" en el registro. |
| Empleador nuevo | Como el programa anterior | Con afiliación principal pasa a 1 si el aporte está vigente y a 20 si no. Sin afiliación principal, a 2 o a 25. |
| Empleador no cargado en el padrón | No se modifica, con la excepción | No se modifica y queda el aviso "No existe el establecimiento". Excepción: si la persona ya trabaja para otro empleador cargado y el aporte está vigente, se le cambia la situación como a un empleador nuevo. |

## Regla general en todos los procesos

Ningún proceso cambia la situación de un titular o un familiar dado de baja, ni la de uno en situación 30, 32, 50 o 52. Algunos procesos copiaban excepciones del programa anterior y ahora dejan de hacerlo:

| Proceso | Qué hacía | Qué hace ahora |
|---|---|---|
| 002 Actualización Aportes | Cambiaba familiares en 30, 32, 50 o 52 con alta anterior al 25/09/1998 | No los toca |
| 009 Adherentes | Cambiaba familiares en 50 y 52 | No los toca |
| 017 Jubilados | Al pasar a 20 a quien salió del archivo, cambiaba familiares dados de baja | No los toca |
| 025 Desempleados | Cambiaba familiares dados de baja | No los toca |
| 027 Monotributistas | Al pasar a 41, cambiaba familiares en 30, 32, 50 o 52 y dados de baja | No los toca |
| 029 Personal Doméstico | Al dejar familiares en 44, cambiaba familiares en 30, 32, 50 o 52 y dados de baja | No los toca |
| 033 Swiss Medical | Cambiaba familiares en 30, 32, 50 y 52 | No los toca |
| 034 Afiliados con ART | Cambiaba familiares dados de baja | No los toca |

En el 009, 017, 025, 027 y 029, si el **titular** está dado de baja o en situación 30, 32, 50 o 52, tampoco se lo modifica y queda una línea en el registro. El 015, el 033 y el 034 ya elegían a los titulares por su situación y no cambian.

## Los tres casos del informe anterior

| CUIL | Situación hoy | Qué hacía la simulación del 03/11 | Qué hace ahora |
|---|---|---|---|
| 20043058399 (jubilado) | 1 | No se modifica | No se modifica |
| 20041821141 (jubilado) | 1 | Pasa de 1 a 20 | No se modifica (protegido) |
| 27961010700 (personal doméstico) | 44 | No se modifica | No se modifica (protegida) |

**27961010700:** el área confirmó que tiene que estar en situación 45 y que ese cambio le corresponde al proceso de Personal Doméstico (029). Queda pendiente revisar por qué el 029 no la pasa a 45.

## Estado

| Tarea | Estado |
|---|---|
| Cambios en la simulación del 002 | Hecho |
| Regla general en todos los procesos | Hecho |
| Controles automáticos de las reglas nuevas | Hecho |
| Documentación de cada proceso actualizada | Hecho |
| Publicar la nueva versión (0.1.2) en el entorno de prueba | Lista para publicar |
| Correr la simulación completa del 002 y revisar los tres CUIL | Pendiente, después de publicar |
| Revisar el 029 con la afiliada 27961010700 | Pendiente |

## Anexo técnico

- **Reglas nuevas:** `Sr.EsModificable` (regla general), `CuitsEspeciales.Protegidos` (afiliaciones principales protegidas) y `AfiliacionesDb.FamiliaresModificables` (filtro de familiares que usan todos los procesos).
- **002:** `ProtegidoAsync` se controla justo antes de cada cambio de situación. Se eliminó `AltaTitularAsync`. `ReglasVigencia.MesesMonotributo002` pasa de 4 a 1.
- **Otros procesos:** `ProcesoBase.NoModificable` para el titular. Se quitó `PisarEspeciales` de las decisiones del 027 y el 029.
- **Verificación:** la solución compila sin advertencias y pasan los 39 tests (15 nuevos). No se corrió una simulación completa con estos cambios.
- Versión 0.1.2 (en el entorno de prueba está la 0.1.1). La pantalla del 002 muestra en el texto de revisión los cambios del 06/11/2026.
