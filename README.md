# Aportes

Aplicación web .NET 10 (Blazor Server + MudBlazor) que replica los diez procesos Clarion de Aportes (dos menús). SQL Server 2008 R2. Los procesos **solo simulan**: la web no escribe en la base.

## Abrir en Visual Studio

Doble clic en `Aportes.sln` (o `ABRIR-VS.bat`). Proyecto de inicio: **Aportes.Web**. Perfil `http` → `http://localhost:5290`. F5.

## Abrir en Visual Studio Code

Doble clic en `ABRIR-VSCODE.bat` (o en VS Code: *Archivo → Abrir carpeta* → `Aportes`). La primera vez, aceptar las extensiones recomendadas (C# Dev Kit). F5 con **Aportes.Web — Development (F5)** compila `Aportes.slnx` y abre `http://localhost:5290`.

## Requisitos

- .NET 10
- ODBC Driver 18 for SQL Server
- **SistemaId = 35** (`SistemaIds.App`). Alta: `sql/Registrar_Sistema_35.sql` (lo ejecutás vos en SSMS)

## Configuración local

```
copy src\Aportes.Web\appsettings.Development.example.json src\Aportes.Web\appsettings.Development.json
```

Completar servidor, usuario y clave. Cadenas: `SqlFatsa_GlobalDB`, `AfiliacionesDB`, `DgiDB`, `WebDB`.

## Ejecutar

```
dotnet test Aportes.slnx
dotnet run --project src\Aportes.Web
```

Login SSO de plataforma (`SistemasAuthCookie`). Todas las pantallas exigen política `Consulta`.

## Menús

1. Actualizaciones: 002 Actualización de Aportes (nuevo; reemplaza al 002 y al 015 anteriores), 009 Adherentes, 029 Personal Doméstico, 027 Monotributistas.
2. Procesos: 034 ART, 033 Swiss Medical, 017 Jubilados, 025 Desempleados, 023 Actualiza ULT_Periodo Aporte.

Cada proceso (`proceso/{código}`) muestra el texto de revisión (va a haber cambios) y replica el Clarion, incluidos los hallazgos, salvo los corregidos por decisión del área (ver "Decisiones tomadas" en `docs/project-context.md`). El 002 no replica el Clarion: se armó desde la consigna del área (`docs/plan-002-nuevo.pdf`). Al terminar muestra los totales y el registro. No se usa la flecha: se escribe “pasa de X a Y”.

**Descargar Excel** (después de simular): hoja *Casos* con una fila por CUIL y dato (CUIL, Dato, Actual, Nuevo, Cambia, Motivo, Evaluaciones; CUIT solo en el 023) y hoja *Registro* con el texto completo. Si un CUIL se evaluó más de una vez (varios CUIT), queda la primera evaluación y la columna *Evaluaciones* lo indica. Los cambios de situación de los familiares que acompañan al titular no tienen fila propia; sí las bajas de familiares del 025. **El 002 usa otro formato:** una fila por persona (titular y cada familiar que cambia) con CUIL, CUIT, Persona, SR Actual, Tope Actual, SR Nueva, Tope Nueva, Verificar a mano y Motivo.

- **Simular**: cualquier usuario con acceso. No hay opción para aplicar.
- 009: período de corte AAAAMM (vacío = mes actual).
- 034: SR 1 con primario común (equivale al Sí del Clarion). El valor inicial sale de `Aportes:Sr1ConPrimarioArt`.

No cerrar ni recargar la pestaña mientras un proceso corre: se cancela.

## Publicar TEST y PRODUCCIÓN

Docker propio en el puerto **8290**, PathBase `/Aportes`.

| | URL |
|---|---|
| TEST | http://192.168.20.122:8290/Aportes/ |
| PROD | http://192.168.20.110:8290/Aportes/ |
| Público (nginx) | https://app.sanidad.org.ar/Aportes/ |

1. Docker Desktop abierto.
2. `src\Aportes.Web\appsettings.Development.json` con las cuatro cadenas.
3. Doble clic en **`PUBLICAR-TEST.bat`**. SSH pide contraseña.
4. Tras validar en TEST: **`PUBLICAR-PROD.bat`** (escribir `SI`).
5. Solo la primera vez: pasarle a Nacho el pedido de `scripts\deploy\pedido-nginx.txt` (equivale a `scripts\deploy\nginx.aportes-prod.conf`).

Detalle: `scripts\deploy\README.md`. Alcance: `docs/project-context.md`.
