function Get-AportesDeployConfig {
    param(
        [string]$ScriptDir,
        [ValidateSet("Test", "Prod")]
        [string]$Profile = "Test"
    )

    $defaults = @{
        RepoRoot          = ""
        ImageName         = "sistemas-aportes"
        ImageTag          = "latest"
        TarFile           = "sistemas-aportes.tar"
        SshUser           = "aldos"
        SshHost           = "192.168.20.122"
        RemoteDir         = "/home/aldos/aportes"
        ComposeService    = "sistemas-aportes"
        ContainerName     = "sistemas-aportes"
        AppUrl            = "http://192.168.20.122:8290/Aportes/"
        HealthUrl         = "http://192.168.20.122:8290/health"
        PublicUrl         = ""
    }

    $profilesPath = Join-Path $ScriptDir "deploy.profiles.ps1"
    if (Test-Path $profilesPath) {
        $profiles = & $profilesPath
        if ($profiles -is [hashtable] -and $profiles.ContainsKey($Profile)) {
            $profileCfg = $profiles[$Profile]
            if ($profileCfg -is [hashtable]) {
                foreach ($k in $profileCfg.Keys) {
                    if ($profileCfg[$k] -is [bool]) {
                        $defaults[$k] = $profileCfg[$k]
                    } elseif ($null -ne $profileCfg[$k] -and "$($profileCfg[$k])" -ne "") {
                        $defaults[$k] = $profileCfg[$k]
                    }
                }
            }
        }
    }

    if ([string]::IsNullOrWhiteSpace($defaults.RepoRoot)) {
        $defaults.RepoRoot = (Resolve-Path (Join-Path $ScriptDir "..\..")).Path
    }

    $defaults["Profile"] = $Profile
    return $defaults
}

function Copy-AportesTree {
    param([string]$From, [string]$To)

    $nativePref = Get-Variable -Name PSNativeCommandUseErrorActionPreference -ErrorAction SilentlyContinue
    if ($null -ne $nativePref) {
        $prevNative = $PSNativeCommandUseErrorActionPreference
        $PSNativeCommandUseErrorActionPreference = $false
    }

    try {
        $args = @(
            $From, $To, "/E", "/NFL", "/NDL", "/NJH", "/NJS", "/nc", "/ns", "/np",
            "/XD", "bin", "obj", ".vs", "Keys",
            "/XF", "appsettings.Development.json", "*.user"
        )
        & robocopy @args | Out-Null
        if ($LASTEXITCODE -ge 8) {
            throw "robocopy fallo ($LASTEXITCODE) de $From a $To"
        }
    }
    finally {
        if ($null -ne $nativePref) {
            $PSNativeCommandUseErrorActionPreference = $prevNative
        }
    }
}

function Test-DockerDisponible {
    & docker version *> $null
    return $LASTEXITCODE -eq 0
}

function New-AportesDockerContext {
    param(
        [string]$RepoRoot,
        [string]$PlataformaRoot
    )

    $stage = Join-Path $env:TEMP "aportes-docker-ctx"
    if (Test-Path $stage) {
        Remove-Item $stage -Recurse -Force
    }

    $props    = Join-Path $RepoRoot "Directory.Build.props"
    $proyectos = @("Aportes.Web", "Aportes.Aplicacion", "Aportes.Datos", "Aportes.Dominio")
    $sistemas = Join-Path $PlataformaRoot "DeudaFiliales.Login\Sistemas.Data"
    $uiShared = Join-Path $PlataformaRoot "DeudaFiliales.Login\Sistemas.UI.Shared"

    foreach ($p in @($props, $sistemas, $uiShared)) {
        if (-not (Test-Path $p)) { throw "No se encontro $p" }
    }

    New-Item -ItemType Directory -Path (Join-Path $stage "Aportes") -Force | Out-Null
    Copy-Item $props (Join-Path $stage "Aportes\Directory.Build.props") -Force

    foreach ($nombre in $proyectos) {
        $origen = Join-Path $RepoRoot "src\$nombre"
        if (-not (Test-Path $origen)) { throw "No se encontro $origen" }
        $destino = Join-Path $stage "Aportes\src\$nombre"
        New-Item -ItemType Directory -Path $destino -Force | Out-Null
        Copy-AportesTree $origen $destino
    }

    $destSd = Join-Path $stage "DeudaFiliales.Login\Sistemas.Data"
    $destUi = Join-Path $stage "DeudaFiliales.Login\Sistemas.UI.Shared"
    New-Item -ItemType Directory -Path $destSd, $destUi -Force | Out-Null
    Copy-AportesTree $sistemas $destSd
    Copy-AportesTree $uiShared $destUi

    $dockerignore = @"
**/bin/
**/obj/
**/.vs/
**/Keys/
**/appsettings.Development.json
**/*.user
"@
    Set-Content -Path (Join-Path $stage ".dockerignore") -Value $dockerignore -Encoding Ascii
    Copy-Item (Join-Path $RepoRoot "Dockerfile") (Join-Path $stage "Dockerfile") -Force

    return $stage
}
