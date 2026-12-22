#Requires -Version 5.1
# Aportes — publicar a intranet (Test 122 / Prod 110).
#   .\Publicar.ps1 -Profile Test
#   .\Publicar.ps1 -Profile Prod   (pide confirmación SI)
param(
    [ValidateSet("Test", "Prod")]
    [string]$Profile = "Test",
    [switch]$SkipBuild,
    [switch]$SkipUpload,
    [switch]$SkipActivar,
    [switch]$ActivarSolo,
    [switch]$NoCache
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $ScriptDir "_DeployConfig.ps1")

$cfg = Get-AportesDeployConfig -ScriptDir $ScriptDir -Profile $Profile
$repoRoot = $cfg.RepoRoot
$plataformaRoot = (Resolve-Path (Join-Path $repoRoot "..")).Path
$imageRef = '{0}:{1}' -f $cfg.ImageName, $cfg.ImageTag
$tarPath = Join-Path $repoRoot $cfg.TarFile
$composePath = Join-Path $ScriptDir "docker-compose.yml"
$activarScriptPath = Join-Path $ScriptDir "activar-aportes.sh"
$developmentSettingsPath = Join-Path $repoRoot "src\Aportes.Web\appsettings.Development.json"
$envTempPath = Join-Path $env:TEMP ".env.aportes"
$remote = '{0}@{1}' -f $cfg.SshUser, $cfg.SshHost
$remoteDir = $cfg.RemoteDir.TrimEnd('/')

$colorPerfil = if ($Profile -eq "Prod") { "Red" } else { "Cyan" }
Write-Host ""
Write-Host "  Aportes - PUBLICAR [$Profile]" -ForegroundColor $colorPerfil
Write-Host "  -----------------------------------------------" -ForegroundColor $colorPerfil
Write-Host "  Servidor : $remote" -ForegroundColor $colorPerfil
Write-Host "  URL      : $($cfg.AppUrl)" -ForegroundColor $colorPerfil
if ($cfg.PublicUrl) {
    Write-Host "  Publica  : $($cfg.PublicUrl)  (nginx, snippet en scripts\deploy\nginx.aportes-prod.conf)" -ForegroundColor DarkGray
}
Write-Host "  No toca  : :8200-:8280 (otras apps)" -ForegroundColor DarkGray
Write-Host ""

if ($Profile -eq "Prod") {
    Write-Host "ATENCION: vas a publicar en PRODUCCION ($($cfg.SshHost))." -ForegroundColor Red
    $confirmacion = Read-Host "Escribir SI (en mayusculas) para continuar"
    if ($confirmacion -cne "SI") {
        Write-Host "Cancelado. No se publico nada." -ForegroundColor Yellow
        exit 1
    }
    Write-Host ""
}

if (-not (Test-DockerDisponible)) {
    Write-Host "ERROR: Docker Desktop no esta corriendo. Abrirlo y reintentar." -ForegroundColor Red
    exit 1
}

if (-not (Test-Path $developmentSettingsPath)) {
    throw "Falta src\Aportes.Web\appsettings.Development.json (conexiones GlobalDB / Afiliaciones / Dgi / Web)."
}

$developmentSettings = Get-Content $developmentSettingsPath -Raw | ConvertFrom-Json
$sqlGlobal = $developmentSettings.ConnectionStrings.SqlFatsa_GlobalDB
$sqlAfil   = $developmentSettings.ConnectionStrings.AfiliacionesDB
$sqlDgi    = $developmentSettings.ConnectionStrings.DgiDB
$sqlWeb    = $developmentSettings.ConnectionStrings.WebDB
if ([string]::IsNullOrWhiteSpace($sqlGlobal)) {
    throw "Falta ConnectionStrings:SqlFatsa_GlobalDB en appsettings.Development.json."
}
if ([string]::IsNullOrWhiteSpace($sqlAfil)) {
    throw "Falta ConnectionStrings:AfiliacionesDB en appsettings.Development.json."
}
if ([string]::IsNullOrWhiteSpace($sqlDgi)) {
    throw "Falta ConnectionStrings:DgiDB en appsettings.Development.json."
}
if ([string]::IsNullOrWhiteSpace($sqlWeb)) {
    throw "Falta ConnectionStrings:WebDB en appsettings.Development.json."
}

if (-not $ActivarSolo -and -not $SkipBuild) {
    Write-Host "[1/4] Preparando contexto Docker..." -ForegroundColor Yellow
    $stage = New-AportesDockerContext -RepoRoot $repoRoot -PlataformaRoot $plataformaRoot

    $buildArgs = @("build", "-f", (Join-Path $stage "Dockerfile"), "-t", $imageRef, $stage)
    if ($NoCache) { $buildArgs = @("build", "--no-cache") + $buildArgs[1..($buildArgs.Length - 1)] }

    Write-Host "[1/4] Compilando imagen $imageRef ..." -ForegroundColor Yellow
    & docker @buildArgs
    if ($LASTEXITCODE -ne 0) { throw "docker build fallo." }

    Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
} elseif ($SkipBuild -or $ActivarSolo) {
    Write-Host "[1/4] Compilar omitido" -ForegroundColor DarkGray
}

if (-not $ActivarSolo -and -not $SkipBuild) {
    Write-Host "[2/4] Guardando imagen .tar..." -ForegroundColor Yellow
    if (Test-Path $tarPath) { Remove-Item $tarPath -Force }
    & docker save $imageRef -o $tarPath
    if ($LASTEXITCODE -ne 0) { throw "docker save fallo." }
    $mb = [math]::Round((Get-Item $tarPath).Length / 1MB, 1)
    Write-Host ('      OK ({0} MB)' -f $mb) -ForegroundColor Green
} else {
    Write-Host "[2/4] Exportar .tar omitido" -ForegroundColor DarkGray
}

if ($SkipUpload) {
    Write-Host "[3/4] Subir omitido" -ForegroundColor DarkGray
} else {
    Write-Host "[3/4] Liberando espacio en el servidor y subiendo (scp). Pedira contrasena SSH." -ForegroundColor Yellow
    $prepararRemoto = "mkdir -p '$remoteDir'; rm -f '$remoteDir/$($cfg.TarFile)'; find /home/aldos -maxdepth 2 -type f -name '*.tar' -size +40M -delete 2>/dev/null || true; df -h / /home 2>/dev/null || df -h /"
    & ssh $remote $prepararRemoto
    if ($LASTEXITCODE -ne 0) { throw "No se pudo preparar la carpeta remota $remoteDir." }

    if (-not $ActivarSolo -and (Test-Path $tarPath)) {
        & scp $tarPath "${remote}:${remoteDir}/"
        if ($LASTEXITCODE -ne 0) {
            Write-Host ""
            Write-Host "ERROR: scp no pudo escribir el .tar (casi siempre disco lleno en el 122)." -ForegroundColor Red
            Write-Host "  El .tar local sigue en: $tarPath" -ForegroundColor Yellow
            Write-Host "  .\Publicar.ps1 -Profile $Profile -SkipBuild" -ForegroundColor White
            throw "No se pudo transferir la imagen."
        }
        Remove-Item $tarPath -Force -ErrorAction SilentlyContinue
    }

    try {
        Set-Content $envTempPath @(
            "ASPNETCORE_ENVIRONMENT=Production",
            "PathBase=/Aportes",
            "ConnectionStrings__SqlFatsa_GlobalDB=$sqlGlobal",
            "ConnectionStrings__AfiliacionesDB=$sqlAfil",
            "ConnectionStrings__DgiDB=$sqlDgi",
            "ConnectionStrings__WebDB=$sqlWeb"
        ) -Encoding Ascii
        & scp $composePath $activarScriptPath $envTempPath "${remote}:${remoteDir}/"
        if ($LASTEXITCODE -ne 0) { throw "No se pudo transferir compose / env / activar." }
    }
    finally {
        if (Test-Path $envTempPath) { Remove-Item $envTempPath -Force }
    }

    Write-Host "      OK" -ForegroundColor Green
}

if ($SkipActivar) {
    Write-Host "[4/4] Activar omitido" -ForegroundColor DarkGray
    Write-Host "      ssh $remote `"sed -i 's/\\r`$//' '$remoteDir/activar-aportes.sh'; chmod +x '$remoteDir/activar-aportes.sh'; '$remoteDir/activar-aportes.sh' cargar`""
    exit 0
}

Write-Host "[4/4] Activando contenedor..." -ForegroundColor Yellow
$modoActivar = if ($ActivarSolo) { "activar-solo" } else { "cargar" }
& ssh $remote "sed -i 's/\r$//' '$remoteDir/activar-aportes.sh'; chmod +x '$remoteDir/activar-aportes.sh'; '$remoteDir/activar-aportes.sh' $modoActivar"
if ($LASTEXITCODE -ne 0) { throw "No se pudo activar el contenedor." }

Write-Host ""
Write-Host "Publicado en $($cfg.AppUrl)" -ForegroundColor Green
Write-Host "Health interno: $($cfg.HealthUrl)" -ForegroundColor Green

try {
    $respuesta = Invoke-WebRequest -Uri $cfg.AppUrl -UseBasicParsing -TimeoutSec 40
    if ($respuesta.StatusCode -ne 200) {
        throw "La URL respondio HTTP $($respuesta.StatusCode)."
    }
    if ($respuesta.Content -notmatch 'base href="/Aportes/"') {
        throw "La URL no esta llegando a la instancia con PathBase=/Aportes."
    }
    $health = Invoke-WebRequest -Uri $cfg.HealthUrl -UseBasicParsing -TimeoutSec 20
    if ($health.StatusCode -ne 200) {
        throw "Health respondio HTTP $($health.StatusCode)."
    }
    Write-Host "Verificado: app + /health (HTTP 200, PathBase=/Aportes)." -ForegroundColor Green
}
catch {
    Write-Host "AVISO: el contenedor se activo, pero no se pudo verificar $($cfg.AppUrl)." -ForegroundColor Yellow
    Write-Host $_.Exception.Message -ForegroundColor Yellow
}
