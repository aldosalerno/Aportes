# Proceso 002: respuesta a las consultas del informe completo

Actualización de Aportes · 20/11/2026

Respuesta a las respuestas del área sobre el informe *Proceso 002 · Actualización de Aportes: cómo quedó* (20/11/2026).

## Resumen

- De las siete consultas sin resolver, **cuatro quedan cerradas** (2, 3, 4 y 5). No requieren cambios: el proceso ya funciona como se pidió.
- **Quedan tres abiertas** (1, 6 y 7). Abajo va el detalle de cada una y lo que necesitamos saber.
- La aplicación sigue en modo prueba: **simula y no modifica la base**.

## Consultas cerradas

| # | Consulta | Respuesta del área | Qué hace el 002 |
|---|---|---|---|
| 2 | ¿La declaración jurada (DDJJ) cuenta como evidencia de trabajo? | No, queda como está | No mira las DDJJ. Sin cambios |
| 3 | ¿La situación 1 con fecha tope vigente es período de gracia? | No, queda como está | Solo la situación 21 con fecha tope vigente es período de gracia. Sin cambios |
| 4 | ¿Quién procesa la carga de aportes de AFIP? | La procesa `dgi2019.exe` | El 002 tiene que correrse **después** de `dgi2019.exe`. Si se corre antes, no ve los aportes recién llegados |
| 5 | No pasar a sin aportes a quien aporta por otro empleador, y Swiss decide por su principal | Se confirma | Ya funciona así desde el 12/11/2026. Sin cambios |

## Consultas abiertas

### Punto 1. Desempleo: ¿quién carga el vínculo?

Tomamos la **opción A**: cargar el CUIT de ANSES (33637617449) como vínculo principal del afiliado que cobra desempleo.

Con eso:

- el 002 **no lo modifica**, porque desempleados es una afiliación principal protegida;
- el proceso de Desempleo (025) **lo pasa a 1**.

**Regla para la carga** (indicada por el área): hay que elegir la sucursal de ANSES que tenga la **misma filial** que el principal actual del afiliado. Por ejemplo, si su principal está en la filial 15, se elige la sucursal de ANSES de la filial 15. Cambiar el vínculo principal no puede cambiar la filial del afiliado.

**Lo que necesitamos saber:** ¿esa carga la hace una persona desde el sistema de Afiliaciones, o hay que armar un proceso que la haga sola para los que cobran desempleo y no tienen el vínculo cargado?

**Mientras tanto:** a quien cobra desempleo y no tiene cargado el vínculo de ANSES como principal, el 002 lo **pasa de 1 a 20** si no tiene aportes vigentes.

### Punto 6. Empleadores cargados en dos sucursales con distinta clase

Este punto quedó sin respuesta.

**Ejemplo:** el empleador 30654855168 está cargado para un mismo afiliado dos veces:

| Sucursal | Tipo de vínculo | Clase |
|---|---|---|
| Una | Principal | 11 (Swiss) |
| Otra | No principal | 7 |

**Lo que necesitamos saber:** ¿es correcto que un mismo empleador figure dos veces con distinta clase, o tendría que quedar una sola? Si sirve, armamos el listado de los afiliados en esa situación.

**Mientras tanto:** el 002 lee las dos sucursales en orden y aplica la clase de cada una.

### Punto 7. ¿Qué quiere decir "un CUIT mayor que el nuevo"?

Es el número de CUIT comparado como número: **30711111111 es mayor que 30655555555**.

El proceso lee los empleadores de cada afiliado **en orden de número de CUIT, de menor a mayor**. Cuando AFIP informa un empleador que no está cargado en el padrón de empresas, el programa anterior solo aplica la excepción si el afiliado todavía tiene, **más adelante en ese orden**, algún empleador cargado. Es decir, uno con número de CUIT mayor.

**Ejemplo.** Mismo afiliado, mismo aporte vigente por el empleador nuevo **30655555555**, que no está cargado en el padrón de empresas. Lo único que cambia es el empleador que el afiliado tiene cargado:

| Empleador que el afiliado tiene cargado | ¿Es mayor que 30655555555? | Resultado |
|---|---|---|
| 30711111111 | Sí | Se aplica la excepción: **pasa a 1** |
| 30544444444 | No | **Queda como está** |

El resultado cambia **solo por el número de CUIT** del empleador que tiene cargado, que no tiene nada que ver con el caso. Es una consecuencia de cómo recorre el programa anterior, no una regla de negocio.

Lo mismo pasa con el vínculo nuevo que se agrega al padrón cuando el aporte está vencido.

**Propuesta:** que la excepción, y el vínculo nuevo con aporte vencido, se apliquen si el afiliado tiene **cualquier** empleador cargado, sin importar el número de CUIT. **¿Están de acuerdo?**

**Mientras tanto:** el 002 lo hace igual que el programa anterior.

## Próximos pasos

| Paso | Estado |
|---|---|
| Registrar las respuestas 2, 3, 4 y 5 | Hecho |
| Respuesta del área a los puntos 1, 6 y 7 | Pendiente |
| Aplicar lo que se defina en 1, 6 y 7, con sus controles automáticos | Pendiente, después de la respuesta |
| Actualizar el informe completo del 002 | Pendiente, después de la respuesta |
