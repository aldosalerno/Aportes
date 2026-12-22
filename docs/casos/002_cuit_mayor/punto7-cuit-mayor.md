# Proceso 002, punto 7: prueba de la propuesta

Actualización de Aportes · 20/11/2026

Esta prueba responde al punto 7 del informe *Proceso 002: respuesta a las consultas del informe completo*. El listado está en **listado-punto7-cuit-mayor.xlsx**. Se hizo con una consulta de solo lectura y no se modificó nada.

## Qué se probó

El programa anterior hace dos cosas solo si el afiliado tiene cargado un empleador con **número de CUIT mayor** que el que informa AFIP:

- **A. Excepción del empleador no inscripto.** AFIP informa un aporte vigente por un empleador que **no está** en el padrón de empresas.
- **B. Vínculo nuevo con aporte vencido.** AFIP informa un aporte vencido por un empleador que **sí está** en el padrón de empresas, pero que el afiliado no tiene cargado.

La propuesta es aplicarlas si el afiliado tiene **cualquier** empleador cargado. Por eso el listado trae solo a los afiliados en los que eso cambia el resultado: tienen empleadores cargados, pero todos con número de CUIT menor que el que informa AFIP.

No cuentan como empleador cargado los códigos especiales (99000000xxx y ANSES) ni las ART, porque el 002 no los lee.

## Resultado

| | Hoja A: empleador no inscripto, aporte vigente | Hoja B: empleador inscripto, aporte vencido |
|---|---|---|
| Casos (afiliado y empleador) | 1.196 | 28.238 |
| Afiliados distintos | 1.163 | 20.597 |
| Hoy | Queda como está | No se agrega el vínculo |
| Con la propuesta | Se aplica la excepción | Se agrega el vínculo: no principal, clase 7, con ese último aporte |
| Casos en los que cambia algo | **27** | **26.116** (los otros 2.122 son protegidos) |

### Hoja A: casi no cambia nada

En 1.169 de los 1.196 casos la propuesta no cambia nada: el afiliado **ya está** en la situación que le daría la excepción (1, 61 o 2) o es protegido.

Cambian **27**:

| Cantidad | Qué pasa | Motivo |
|---|---|---|
| 24 | Pasa de 3 a 2 | No tiene vínculo principal. Al que no tiene principal, el programa le pone 2 sin mirar la fecha de nacimiento |
| 2 | Pasa de 66 a 1 | Tiene vínculo principal |
| 1 | Pasa de 66 a 2 | No tiene vínculo principal |

En la hoja A los 27 están arriba de todo, con la columna **¿Cambia?** en "Sí".

### Hoja B: se agregarían más de 26.000 vínculos viejos

Con la propuesta se agregarían como vínculos **26.116 empleadores con aporte vencido**. La situación de revista del afiliado no cambia: es la misma hoy y con la propuesta.

Muchos de esos aportes son muy viejos:

| Año del último aporte | Casos |
|---|---|
| Antes de 2016 | 12.453 |
| 2016 a 2020 | 4.100 |
| 2021 a 2026 | 11.685 |

## Lo que necesitamos saber

1. **Hoja A.** ¿Está bien que la excepción se aplique con cualquier empleador cargado? Cambia 27 casos: 24 pasan de 3 a 2 y 3 salen de la situación 66.
2. **Hoja B.** ¿Hay que agregar como vínculo un empleador por el que el afiliado **ya no aporta**? Se puede elegir una de estas opciones:
   - **B1.** Agregarlo siempre que tenga cualquier empleador cargado (la propuesta). Entran 26.116 vínculos, muchos de hace más de 10 años.
   - **B2.** Agregar el vínculo nuevo **solo si el aporte está vigente**, sin mirar el número de CUIT.
   - **B3.** Dejarlo como el programa anterior, que depende del número de CUIT.

Hasta que respondan, el 002 sigue igual que el programa anterior.
