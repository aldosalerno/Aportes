# Proceso 002: qué quedó resuelto y qué falta

Actualización de Aportes · 24/11/2026

Este informe resume cómo quedó todo después de las respuestas del área del 24/11/2026. La aplicación sigue en modo prueba: **simula y no modifica la base**.

## Resuelto y aplicado (versión 0.1.4)

| Tema | Antes | Ahora |
|---|---|---|
| Aportes de ART en el 002 | Un aporte de ART contaba como empleador nuevo y el afiliado pasaba de 20 a 1 | El 002 no tiene en cuenta los aportes de ART |
| Empleador en dos sucursales con distinta clase | Mandaba la clase de la primera sucursal que se leía | Manda la clase de la sucursal marcada como vínculo principal |
| Empleador no inscripto en el padrón | Se aplicaba la excepción solo si el afiliado tenía otro empleador con número de CUIT mayor | Se aplica si el afiliado tiene **cualquier** empleador cargado |
| Vínculo nuevo con un empleador inscripto | Se grababa aunque el aporte estuviera vencido, según el número de CUIT | Se graba **solo con aporte vigente** |
| Afiliado sin vínculo principal | Pasaba a 2 | Sigue pasando a 2, como hasta ahora |
| Proceso 034 (Afiliados con ART) | Pasaba a 20 aunque ese mismo mes le aportara un empleador | Si ese mes le aporta un empleador, no se lo toca |

**Lo que se verificó consultando la base, sin modificarla:**

- Los 6 afiliados de ART que pasaban de 20 a 1 ya no lo hacen. Solo les quedan aportes vencidos de su empleador, así que siguen en 20.
- Hay 7.633 sucursales que no son la principal de su empleador. En 4.108 de ellas la clase es distinta y ahora se usa la de la principal.
- En el 034 salen 273 afiliados porque ese mes también les aportó un empleador. De esos, solo 10 están en las situaciones que el 034 modifica (1, 2 o 3).

## Proceso nuevo de desempleo: definido en parte

Lo que ya está acordado:

- **Quién entra:** quien cobra desempleo con una cápita del mes en curso o del mes anterior y no tiene a ANSES (33637617449) como vínculo principal. Con una cápita más vieja no entra.
- **Qué hace:**
  - El vínculo principal actual pasa a ser un vínculo común.
  - Se carga ANSES como principal, clase 5. Se usa la sucursal de ANSES de la **misma filial** que el principal actual (filial y centro según el padrón de establecimientos).
  - El último aporte es el período de la cápita.
  - Si ANSES no tiene sucursal en esa filial, no se carga y se informa.
- **ANSES ya cargado como vínculo común:** si es de la misma filial, se lo marca como principal. Si no, se busca en el padrón la sucursal de ANSES que coincide.
- **Cuándo se corre:** antes del proceso de Desempleados (025).

## Pendiente

**Para el área:**

1. **Situación de revista en el proceso de desempleo.** El 20/11 se dijo que este proceso no cambia la situación y que la pasa a 1 el 025. El 24/11 se dijo que "lo deja en SR 20 titular y familiares". ¿Este proceso pasa a 20 al titular y a sus familiares, aunque hoy estén en 1 por otro empleador? ¿O no cambia la situación?
2. **Afiliado sin vínculo principal.** Si no tiene principal, no hay de dónde tomar la filial. ¿Se lo saltea y se informa?
3. **ANSES cargado en otra filial.** ¿Se agrega ANSES de la filial que corresponde como principal y el otro vínculo de ANSES queda como común?
4. **Situación 66.** ¿Qué significa? Hay 3 afiliados en 66 que el 002 pasa a 1 o 2.

**Del lado de sistemas:**

- Armar el proceso de desempleo cuando el área responda las preguntas 1 a 3.
- Simular el 002 y el 034 completos en el ambiente de prueba con la versión 0.1.4 y revisar los listados.
- Actualizar el informe completo del 002 cuando esté el proceso de desempleo.
