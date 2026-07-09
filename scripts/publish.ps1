# Gera executável único self-contained (não precisa .NET instalado na máquina alvo).
# Uso: pwsh scripts/publish.ps1
$ErrorActionPreference = "Stop"
$proj = Join-Path $PSScriptRoot "..\CronometristaEjc\CronometristaEjc.csproj"
$out  = Join-Path $PSScriptRoot "..\dist"

dotnet publish $proj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $out

Write-Host "`nPublicado em: $out" -ForegroundColor Green
Write-Host "Executável: CronometristaEjc.exe" -ForegroundColor Green
