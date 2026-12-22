# Publicar Aportes

Independiente del compose central y de las otras apps (puertos 8200–8280).

| Entorno | Servidor | URL | Health (sin PathBase) |
|---------|----------|-----|------------------------|
| TEST | `192.168.20.122` | `http://192.168.20.122:8290/Aportes/` | `http://192.168.20.122:8290/health` |
| PROD | `192.168.20.110` | `http://192.168.20.110:8290/Aportes/` | `http://192.168.20.110:8290/health` |
| Público | nginx portal | `https://app.sanidad.org.ar/Aportes/` | — |

Puerto **8290**. PathBase **`/Aportes`**. SistemaId **35**.

## Cómo publicar

Desde la raíz del repo, con Docker Desktop abierto:

1. `PUBLICAR-TEST.bat` — o `.\Publicar.ps1 -Profile Test`
2. Probar login SSO.
3. `PUBLICAR-PROD.bat` — pide escribir `SI`. El snippet nginx está en `nginx.aportes-prod.conf` (hay que aplicarlo en el portal; este script no toca nginx).

El script arma un contexto Docker temporal (este repo + `Sistemas.Data` / `Sistemas.UI.Shared`), genera `.env.aportes` desde `appsettings.Development.json` y lo sube por `scp`. En el servidor: `/home/aldos/aportes`.

SSO: volumen externo `rubend_storage_keys` → `/storage/keys`.

## Requisitos en el servidor

- Docker + compose
- Volumen `rubend_storage_keys`
- SQLFATSA alcanzable (ODBC 18 + TLS 1.0 dentro de la imagen)
- Sistema 35 y permisos: `sql/Registrar_Sistema_35.sql`
