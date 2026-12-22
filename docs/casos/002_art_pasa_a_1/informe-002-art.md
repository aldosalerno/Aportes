# Proceso 002: afiliados que pasan de 20 a 1 por un aporte de ART

Actualización de Aportes · 20/11/2026

El área mandó cinco CUIL que en la última simulación del 002 pasaron de 20 a 1 por un aporte de ART, y no tendrían que haber cambiado. Este informe explica por qué pasa y propone cómo corregirlo.

La aplicación sigue en modo prueba: **simula y no modifica la base**. Para este análisis solo se consultó la base, sin modificar nada.

## Respuesta corta

- **Las ART sí están en nuestra tabla de ART.** El problema no es que falten.
- **El problema está en el 002.** Cuando AFIP informa un aporte de una ART, el 002 lo toma como si fuera el aporte de un empleador nuevo. Si ese aporte está vigente, pasa al afiliado de 20 a 1.
- **El programa anterior hace lo mismo.** Es una falla que se heredó, no un cambio nuevo.
- De los cinco CUIL, **tres no tendrían que haber cambiado**. Los otros **dos sí pasan a 1**, pero por el aporte de su empleador, no por la ART.
- En toda la base son **6 afiliados** los que cambian solo por un aporte de ART.

## Por qué pasa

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

- Su empleador, Instituto Frenopático S.A., le aportó por última vez en **11/2025**. Ese aporte está vencido, así que el afiliado está en 20.
- Liberty ART informa un aporte de **09/2026**.
- El 002 toma el aporte de Liberty ART como si fuera de un empleador nuevo con aporte vigente y lo pasa de **20 a 1**. Tendría que seguir en 20.

## Los cinco CUIL del área

Mes en curso: 11/2026. Un aporte está **vigente** si es de 08/2026 o posterior.

| CUIL | Último aporte de su empleador | Último aporte de la ART | ¿Está bien que pase a 1? |
|---|---|---|---|
| 20230459224 | 05/2026, **vencido** (Buenos Aires S.A.) | 09/2026 (Asociart) | **No.** Pasa solo por la ART. Debería seguir en 20 |
| 23222388104 | 11/2025, **vencido** (Instituto Frenopático S.A.) | 09/2026 (Liberty ART) | **No.** Pasa solo por la ART. Debería seguir en 20 |
| 27303374936 | 07/2026, **vencido** (Guevara Martín Lionel) | 08/2026 (Liberty ART) | **No.** Pasa solo por la ART. Debería seguir en 20 |
| 20276804031 | 08/2026, **vigente** (Gramont S.A.) | 09/2026 (Provincia ART) | **Sí.** Pasa a 1 por el aporte de su empleador |
| 20309759991 | 09/2026, **vigente** (Cotecsud S.A.S.E.) | 09/2026 (Omega ART) | **Sí.** Pasa a 1 por el aporte de su empleador |

Los dos últimos son los casos que sospechaba el área: les entran aportes de la ART **y también** de su empleador. Como el aporte del empleador está vigente, pasan a 1 aunque no se tenga en cuenta la ART.

## Todos los afiliados afectados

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

## Propuesta

**Que el 002 no tome en cuenta los aportes informados por una ART** (los CUIT de la tabla de ART), igual que ya hace con los empleadores cargados del afiliado.

Con el cambio:

- los 6 afiliados de la tabla anterior **quedan en 20**;
- a quien también aporta por un empleador (como 20276804031 y 20309759991) **no le cambia nada**: pasa a 1 por el aporte de su empleador.

## Otro punto a revisar: el proceso de Afiliados con ART (034)

El 034 pasa a 20 a los afiliados en situación 1, 2 o 3 cuyo **último aporte** sea de una ART. A los que están en 1 y tienen un empleador como vínculo principal, solo si el operador lo confirma. **No mira si ese mismo mes también les aportó su empleador.**

**Ejemplo:** el CUIL 20309759991 tiene aportes de 09/2026 de Omega ART y de 09/2026 de su empleador. Cuando esté en 1, si el operador confirma, el 034 lo pasa a 20, aunque tiene un aporte vigente de su empleador.

No lo cambiamos: queda para revisar cuando se trabaje el 034.

## Lo que necesitamos saber

1. **¿Están de acuerdo con que el 002 no tome en cuenta los aportes informados por una ART?**
2. **Sobre el 034:** un afiliado que en el mismo mes tiene aporte de una ART y de su empleador, ¿tiene que pasar a 20? Proponemos que no.
