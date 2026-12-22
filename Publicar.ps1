# Aportes — un solo comando para publicar.
#   .\Publicar.ps1 -Profile Test
#   .\Publicar.ps1 -Profile Prod   (pide SI)

& "$PSScriptRoot\scripts\deploy\Publish-Aportes.ps1" @args
