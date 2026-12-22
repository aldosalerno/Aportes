# Aportes

Migración Clarion → .NET de los procesos de *Aportes*.

Directivas generales: `D:\Sistemas.Plataforma\CLAUDE.md`. Este archivo no las reemplaza.

## Encargo

| Campo | Valor |
|---|---|
| Legacy | Clarion `aport002` / `aportes0xx` (ver `docs/project-context.md`) |
| App .NET | `Aportes.Web` |
| SistemaId | **35** |
| PathBase | `/Aportes` |
| Puerto Docker | **8290** |
| Bases | `AfiliacionesDB`, `DgiDB`, `WebDB` + `Sistemas_GlobalDB` (SSO) |
| Escritura | Ninguna: la web solo simula (`Simular = true` fijo) |

Alcance y decisiones tomadas (por ejemplo, 002 punto 6.1 corregido): `docs/project-context.md`.
