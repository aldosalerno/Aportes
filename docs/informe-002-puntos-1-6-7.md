# Proceso 002: puntos 1, 6 y 7

Actualización de Aportes · 20/11/2026

Este informe responde a las respuestas del área sobre *Proceso 002: respuesta a las consultas del informe completo* (20/11/2026). La aplicación sigue en modo prueba: **simula y no modifica la base**.

## Resumen

| Punto | Qué respondió el área | Qué falta |
|---|---|---|
| 1. Desempleo | Armar un proceso que cargue el vínculo de ANSES a quien cobra desempleo y no lo tiene | Definir cinco detalles del proceso (abajo) |
| 6. Empleador en dos sucursales | Manda la sucursal marcada como vínculo principal | Nada: se aplica así |
| 7. "CUIT mayor" | Probar la propuesta con un listado | Elegir una opción para cada caso, con el listado a la vista |

## Punto 1. Proceso nuevo: vínculo de desempleo

**Lo que pidió el área:** un proceso para los afiliados que cobran desempleo y no tienen cargado el vínculo de ANSES (33637617449). El proceso:

- carga el vínculo de ANSES como **principal**;
- respeta la **filial** del afiliado;
- solo actúa si la cápita de desempleo es **del mes en curso**;
- **no cambia la situación de revista**. La pasa a 1 el proceso de Desempleados (025).

Como el resto de la aplicación, este proceso en la prueba **solo simula**: lista qué vínculo cargaría a cada afiliado, sin grabarlo.

**Lo que necesitamos saber para armarlo:**

1. **El principal actual.** Al cargar ANSES como principal, el vínculo que hoy es principal ¿deja de serlo y queda cargado como un vínculo común?
2. **La filial.** ¿Se toma la filial de la sucursal del principal actual? Si ANSES no tiene sucursal en esa filial, ¿no se carga y se informa en el listado?
3. **Los datos del vínculo nuevo.** ¿Qué clase, qué centro y qué último aporte lleva el vínculo de ANSES?
4. **ANSES ya cargado como no principal.** Si el afiliado ya tiene ANSES pero no como principal, ¿se lo marca como principal en vez de agregar otro?
5. **Cuándo se corre.** ¿Antes del proceso de Desempleados (025), para que en la misma tanda lo pase a 1?

## Punto 6. Empleador cargado en dos sucursales con distinta clase

**Lo que respondió el área:** es correcto que un empleador figure dos veces con distinta clase. Manda la sucursal marcada como **vínculo principal**.

**Qué pasa hoy:** el proceso aplica la clase de la **primera sucursal que lee**, en orden de número de sucursal, sea o no la principal.

**Ejemplo.** Un afiliado de Swiss tiene el mismo empleador cargado dos veces: la sucursal principal con clase 11 (Swiss) y otra no principal con clase 7. Tiene aporte vigente y está en 20.

| Sucursal que se lee primero | Resultado hoy | Resultado con el cambio |
|---|---|---|
| La principal (clase 11) | Pasa de 20 a 61 | Pasa de 20 a 61 |
| La no principal (clase 7) | Pasa de 20 a 1 | **Pasa de 20 a 61** |

**Qué cambia:** cuando el empleador tiene una sucursal marcada como principal, el proceso usa la clase de esa sucursal, sin importar cuál lea primero.

## Punto 7. La prueba de la propuesta

El detalle completo está en *Proceso 002, punto 7: prueba de la propuesta* y en el listado **listado-punto7-cuit-mayor.xlsx** (carpeta `docs/casos/002_cuit_mayor`).

**Qué se probó.** El programa anterior hace dos cosas solo si el afiliado tiene cargado un empleador con número de CUIT mayor que el que informa AFIP:

- **A. Empleador no inscripto.** AFIP informa un aporte vigente por un empleador que **no está** en el padrón de empresas. Si se cumple, se le aplica la excepción y pasa a 1.
- **B. Empleador inscripto con aporte vencido.** AFIP informa un aporte vencido por un empleador que **sí está** en el padrón de empresas, pero que el afiliado no tiene cargado. Si se cumple, se agrega el vínculo.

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

### Un dato a revisar

Hay **31.590** casos que **hoy ya cumplen** la regla del programa anterior para agregar el vínculo (tienen un empleador cargado con CUIT mayor) y **no están cargados** en el padrón de afiliados. O el programa anterior no los está grabando, o después se borran. Conviene revisarlo antes de decidir B.

### Lo que necesitamos saber

1. **A.** ¿Se aplica la excepción con cualquier empleador cargado? Cambian 27 casos.
2. **A, pase de 3 a 2.** A quien no tiene vínculo principal, ¿se lo pasa a 2 como hasta ahora, o se le deja 2 o 3 según tenga o no fecha de nacimiento?
3. **Situación 66.** ¿Qué es? Con la propuesta, esos 3 afiliados pasarían a 1 o 2.
4. **B.** Elegir una opción:
   - **B1.** Agregar el vínculo si tiene cualquier empleador cargado (la propuesta). Entran 26.116 vínculos, muchos de hace más de 10 años.
   - **B2.** Agregar el vínculo nuevo **solo si el aporte está vigente**, sin mirar el número de CUIT.
   - **B3.** Dejarlo como el programa anterior, que depende del número de CUIT.

Hasta que respondan, el 002 sigue igual que el programa anterior en este punto.

## Próximos pasos

| Paso | Estado |
|---|---|
| Punto 6: usar la clase de la sucursal principal | Listo para aplicar |
| Punto 1: armar el proceso de vínculo de desempleo | Espera las respuestas 1 a 5 |
| Punto 7: aplicar la opción elegida para A y B | Espera la respuesta del área |
| Actualizar el informe completo del 002 | Después de aplicar los cambios |
