# Proceso 002: respuestas del área del 20/11/2026

Actualización de Aportes · 20/11/2026

Este informe reúne las dos cosas que mandó el área el 20/11/2026:

- **las respuestas a los puntos 1, 6 y 7** del informe *Proceso 002: respuesta a las consultas del informe completo*;
- **cinco CUIL que pasaron de 20 a 1 por un aporte de ART** en la última simulación.

La aplicación sigue en modo prueba: **simula y no modifica la base**. Para este análisis solo se consultó la base, sin modificar nada.

Se adjunta el listado **listado-punto7-cuit-mayor.xlsx**, con el detalle del punto 7.

## Resumen

| Tema | Qué dijo el área | Qué encontramos | Qué falta |
|---|---|---|---|
| 1. Desempleo | Armar un proceso que cargue el vínculo de ANSES a quien cobra desempleo y no lo tiene | Es un proceso nuevo: hoy no existe | Definir cinco detalles del proceso |
| 6. Empleador en dos sucursales | Manda la sucursal marcada como vínculo principal | Hoy manda la primera sucursal que se lee | Nada: se aplica así |
| 7. "CUIT mayor" | Probar la propuesta con un listado | En un caso cambian 27 afiliados; en el otro se agregarían 26.116 vínculos viejos | Elegir una opción |
| ART | Cinco CUIL pasaron de 20 a 1 por un aporte de ART | El 002 toma el aporte de la ART como si fuera de un empleador. Afecta a 6 afiliados | Confirmar la corrección |

## 1. Desempleo: proceso nuevo para cargar el vínculo de ANSES

**Lo que pidió el área:** un proceso para los afiliados que cobran desempleo y no tienen cargado el vínculo de ANSES (33637617449). El proceso:

- carga el vínculo de ANSES como **principal**;
- respeta la **filial** del afiliado;
- solo actúa si la cápita de desempleo es **del mes en curso**;
- **no cambia la situación de revista**. La pasa a 1 el proceso de Desempleados (025).

Como el resto de la aplicación, en la prueba este proceso **solo simula**: lista qué vínculo cargaría a cada afiliado, sin grabarlo.

**Lo que necesitamos saber para armarlo:**

1. **El principal actual.** Al cargar ANSES como principal, el vínculo que hoy es principal ¿deja de serlo y queda cargado como un vínculo común?
2. **La filial.** ¿Se toma la filial de la sucursal del principal actual? Si ANSES no tiene sucursal en esa filial, ¿no se carga y se informa en el listado?
3. **Los datos del vínculo nuevo.** ¿Qué clase, qué centro y qué último aporte lleva el vínculo de ANSES?
4. **ANSES ya cargado como no principal.** Si el afiliado ya tiene ANSES pero no como principal, ¿se lo marca como principal en vez de agregar otro?
5. **Cuándo se corre.** ¿Antes del proceso de Desempleados (025), para que en la misma tanda lo pase a 1?

## 6. Empleador cargado en dos sucursales con distinta clase

**Lo que respondió el área:** es correcto que un empleador figure dos veces con distinta clase. Manda la sucursal marcada como **vínculo principal**.

**Qué pasa hoy:** el proceso aplica la clase de la **primera sucursal que lee**, en orden de número de sucursal, sea o no la principal.

**Ejemplo.** Un afiliado de Swiss tiene el mismo empleador cargado dos veces: la sucursal principal, con clase 11 (Swiss), y otra no principal, con clase 7. Tiene aporte vigente y está en 20.

| Sucursal que se lee primero | Resultado hoy | Resultado con el cambio |
|---|---|---|
| La principal (clase 11) | Pasa de 20 a 61 | Pasa de 20 a 61 |
| La no principal (clase 7) | Pasa de 20 a 1 | **Pasa de 20 a 61** |

**Qué cambia:** cuando el empleador tiene una sucursal marcada como principal, el proceso usa la clase de esa sucursal, sin importar cuál lea primero.

## 7. La prueba de la propuesta "cualquier empleador cargado"

**Qué se probó.** El programa anterior hace dos cosas solo si el afiliado tiene cargado un empleador con número de CUIT mayor que el que informa AFIP:

- **A. Empleador no inscripto.** AFIP informa un aporte vigente por un empleador que **no está** en el padrón de empresas. Si se cumple la condición, se aplica la excepción y el afiliado pasa a 1.
- **B. Empleador inscripto con aporte vencido.** AFIP informa un aporte vencido por un empleador que **sí está** en el padrón de empresas, pero que el afiliado no tiene cargado. Si se cumple la condición, se agrega el vínculo.

La propuesta es aplicarlas si el afiliado tiene **cualquier** empleador cargado. El listado trae solo a los afiliados en los que eso cambia el resultado.

**Resultado:**

| | A. No inscripto, aporte vigente | B. Inscripto, aporte vencido |
|---|---|---|
| Casos | 1.196 | 28.238 |
| Afiliados distintos | 1.163 | 20.597 |
| Hoy | Queda como está | No se agrega el vínculo |
| Con la propuesta | Se aplica la excepción | Se agrega el vínculo: no principal, clase 7 |
| Casos en los que cambia algo | **27** | **26.116** (los otros 2.122 son protegidos) |

### A: la propuesta casi no cambia nada

En 1.169 de los 1.196 casos el afiliado **ya está** en la situación que le daría la excepción (1, 61 o 2) o es protegido. Cambian 27:

| Cantidad | Qué pasa |
|---|---|
| 24 | Pasan de 3 a 2. No tienen vínculo principal, y el programa anterior pone 2 a todo el que no tiene principal, sin mirar la fecha de nacimiento |
| 2 | Pasan de 66 a 1 |
| 1 | Pasa de 66 a 2 |

### B: se agregarían más de 26.000 vínculos viejos

La situación de revista no cambia: es la misma hoy y con la propuesta. Lo único que cambia es que se agregaría el empleador como vínculo. Muchos de esos aportes son muy viejos:

| Año del último aporte | Casos |
|---|---|
| Antes de 2016 | 12.453 |
| 2016 a 2020 | 4.100 |
| 2021 a 2026 | 11.685 |

**Un dato a revisar:** hay **31.590** casos que **hoy ya cumplen** la regla del programa anterior para agregar el vínculo y **no están cargados** en el padrón de afiliados. O el programa anterior no los está grabando, o después se borran. Conviene revisarlo antes de decidir B.

## ART: afiliados que pasan de 20 a 1 por un aporte de ART

### Respuesta corta

- **Las ART sí están en nuestra tabla de ART.** El problema no es que falten.
- **El problema está en el 002.** Cuando AFIP informa un aporte de una ART, el 002 lo toma como el aporte de un empleador nuevo. Si ese aporte está vigente, pasa al afiliado de 20 a 1.
- **El programa anterior hace lo mismo.** Es una falla que se heredó, no un cambio nuevo.
- De los cinco CUIL, **tres no tendrían que haber cambiado**. Los otros **dos sí pasan a 1**, pero por el aporte de su empleador, no por la ART.
- En toda la base son **6 afiliados** los que cambian solo por un aporte de ART.

### Por qué pasa

El 002 compara dos listas de cada afiliado:

1. **Los empleadores que tiene cargados** en el padrón de afiliados.
2. **Los aportes que informa AFIP**, cada uno con el CUIT de quien aportó.

Las ART aparecen en las dos listas, y el 002 las trata distinto en cada una:

| Lista | ¿El 002 deja de lado a la ART? |
|---|---|
| Empleadores cargados del afiliado | **Sí**: no la tiene en cuenta |
| Aportes que informa AFIP | **No**: la trata como un empleador más |

Como la ART no figura entre los empleadores cargados, el 002 cree que el aporte viene de un **empleador nuevo**. Y con un empleador nuevo con aporte vigente, el afiliado pasa de 20 a 1.

**Ejemplo, CUIL 23222388104:**

- Su empleador, Instituto Frenopático S.A., le aportó por última vez en **11/2025**. Ese aporte está vencido, por eso el afiliado está en 20.
- Liberty ART informa un aporte de **09/2026**.
- El 002 toma el aporte de Liberty ART como el de un empleador nuevo con aporte vigente y lo pasa de **20 a 1**. Tendría que seguir en 20.

### Los cinco CUIL del área

Mes en curso: 11/2026. Un aporte está **vigente** si es de 08/2026 o posterior.

| CUIL | Último aporte de su empleador | Último aporte de la ART | ¿Está bien que pase a 1? |
|---|---|---|---|
| 20230459224 | 05/2026, **vencido** (Buenos Aires S.A.) | 09/2026 (Asociart) | **No.** Pasa solo por la ART. Debería seguir en 20 |
| 23222388104 | 11/2025, **vencido** (Instituto Frenopático S.A.) | 09/2026 (Liberty ART) | **No.** Pasa solo por la ART. Debería seguir en 20 |
| 27303374936 | 07/2026, **vencido** (Guevara Martín Lionel) | 08/2026 (Liberty ART) | **No.** Pasa solo por la ART. Debería seguir en 20 |
| 20276804031 | 08/2026, **vigente** (Gramont S.A.) | 09/2026 (Provincia ART) | **Sí.** Pasa a 1 por el aporte de su empleador |
| 20309759991 | 09/2026, **vigente** (Cotecsud S.A.S.E.) | 09/2026 (Omega ART) | **Sí.** Pasa a 1 por el aporte de su empleador |

Los dos últimos son los casos que sospechaba el área: les entran aportes de la ART **y también** de su empleador. Como el aporte del empleador está vigente, pasan a 1 aunque no se tenga en cuenta la ART.

### Todos los afiliados afectados

Se revisó toda la base. Son **6 los afiliados** que cambian de situación **solo** por un aporte de ART:

| CUIL | Último aporte de su empleador | Último aporte de la ART | Qué hace hoy el 002 | Qué debería hacer |
|---|---|---|---|---|
| 20230459224 | 05/2026 | 09/2026 | Pasa de 20 a 1 | Queda en 20 |
| 23222388104 | 11/2025 | 09/2026 | Pasa de 20 a 1 | Queda en 20 |
| 24368249447 | 05/2026 | 09/2026 | Pasa de 20 a 1 | Queda en 20 |
| 27295163564 | 12/2025 | 08/2026 | Pasa de 20 a 1 | Queda en 20 |
| 27303374936 | 07/2026 | 08/2026 | Pasa de 20 a 1 | Queda en 20 |
| 20275553396 | 09/2024 | 08/2026 | Pasa de 20 a 2 | Queda en 20 |

El CUIL 20275553396 pasa a 2 y no a 1 porque no tiene vínculo principal cargado.

### Propuesta

**Que el 002 no tome en cuenta los aportes informados por una ART** (los CUIT de la tabla de ART), igual que ya hace con los empleadores cargados del afiliado.

Con el cambio:

- los 6 afiliados de la tabla anterior **quedan en 20**;
- a quien también aporta por un empleador, como 20276804031 y 20309759991, **no le cambia nada**: pasa a 1 por el aporte de su empleador.

### Otro punto a revisar: el proceso de Afiliados con ART (034)

El 034 pasa a 20 a los afiliados en situación 1, 2 o 3 cuyo **último aporte** sea de una ART. A los que están en 1 y tienen un empleador como vínculo principal, solo si el operador lo confirma. **No mira si ese mismo mes también les aportó su empleador.**

**Ejemplo:** el CUIL 20309759991 tiene aportes de 09/2026 de Omega ART y de 09/2026 de su empleador. Cuando esté en 1, si el operador confirma, el 034 lo pasa a 20, aunque tiene un aporte vigente de su empleador.

No lo cambiamos: queda para revisar cuando se trabaje el 034.

## Lo que necesitamos saber

**Punto 1, desempleo**

1. Al cargar ANSES como principal, ¿el principal actual pasa a ser un vínculo común?
2. ¿La filial se toma de la sucursal del principal actual? Si ANSES no tiene sucursal en esa filial, ¿no se carga y se informa?
3. ¿Qué clase, qué centro y qué último aporte lleva el vínculo de ANSES?
4. Si el afiliado ya tiene ANSES como no principal, ¿se lo marca como principal en vez de agregar otro?
5. ¿El proceso se corre antes del de Desempleados (025)?

**Punto 7, "cualquier empleador cargado"**

6. **A.** ¿Se aplica la excepción con cualquier empleador cargado? Cambian 27 casos.
7. **A, pase de 3 a 2.** A quien no tiene vínculo principal, ¿se lo pasa a 2 como hasta ahora, o se le deja 2 o 3 según tenga o no fecha de nacimiento?
8. **Situación 66.** ¿Qué es? Con la propuesta, 3 afiliados en 66 pasarían a 1 o 2.
9. **B.** Elegir una opción:
   - **B1.** Agregar el vínculo si tiene cualquier empleador cargado (la propuesta). Entran 26.116 vínculos, muchos de hace más de 10 años.
   - **B2.** Agregar el vínculo nuevo **solo si el aporte está vigente**, sin mirar el número de CUIT.
   - **B3.** Dejarlo como el programa anterior, que depende del número de CUIT.

**ART**

10. ¿Están de acuerdo con que el 002 no tome en cuenta los aportes informados por una ART?
11. **Proceso 034:** un afiliado que en el mismo mes tiene aporte de una ART y de su empleador, ¿tiene que pasar a 20? Proponemos que no.

## Próximos pasos

| Paso | Estado |
|---|---|
| Punto 6: usar la clase de la sucursal principal | Listo para aplicar |
| ART: que el 002 no tome en cuenta los aportes de ART | Espera la respuesta 10 |
| Punto 1: armar el proceso de vínculo de desempleo | Espera las respuestas 1 a 5 |
| Punto 7: aplicar la opción elegida para A y B | Espera las respuestas 6 a 9 |
| Proceso 034: aportes de ART y de empleador en el mismo mes | Espera la respuesta 11. Se revisa al trabajar el 034 |
| Actualizar el informe completo del 002 | Después de aplicar los cambios |
