# Run from any folder. Generates migration source + idempotent SQL; never connects to an existing database.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $toolDir = Join-Path ([System.IO.Path]::GetTempPath()) ('donet-ef-' + [guid]::NewGuid().ToString('N'))
    dotnet tool install dotnet-ef --tool-path $toolDir --version 10.0.14
    if ($LASTEXITCODE -ne 0) { throw 'dotnet-ef install failed' }
    $ef = Join-Path $toolDir 'dotnet-ef'
    if (Test-Path "$ef.exe") { $ef = "$ef.exe" }
    $infra = 'DONET_Academy.Infrastructure'
    $backend = 'DONET_Academy.Backend'
    if (-not (Test-Path "$infra/Migrations/ApplicationDbContextModelSnapshot.cs")) {
        dotnet build DONET_Academy.slnx --configuration Release
        if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
        & $ef migrations add InitialCreate_Full64Tables --project $infra --startup-project $backend --context ApplicationDbContext --output-dir Migrations --configuration Release --no-build
        if ($LASTEXITCODE -ne 0) { throw 'Migration generation failed' }
    }
    dotnet build DONET_Academy.slnx --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    & $ef migrations has-pending-model-changes --project $infra --startup-project $backend --context ApplicationDbContext --configuration Release --no-build
    if ($LASTEXITCODE -ne 0) {
        if (Get-ChildItem "$infra/Migrations/*AddCourseFavoritesAndWithdrawalIndex.cs" -ErrorAction SilentlyContinue) { throw 'Unexpected model drift after integration migration' }
        & $ef migrations add AddCourseFavoritesAndWithdrawalIndex --project $infra --startup-project $backend --context ApplicationDbContext --output-dir Migrations --configuration Release --no-build
        if ($LASTEXITCODE -ne 0) { throw 'Integration migration failed' }
        dotnet build DONET_Academy.slnx --configuration Release
        if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
        & $ef migrations has-pending-model-changes --project $infra --startup-project $backend --context ApplicationDbContext --configuration Release --no-build
        if ($LASTEXITCODE -ne 0) { throw 'Model and migration differ' }
    }
    & $ef migrations script --idempotent --project $infra --startup-project $backend --context ApplicationDbContext --configuration Release --no-build --output scripts/DONET_Academy_FullSchema_SqlServer.sql
    if ($LASTEXITCODE -ne 0) { throw 'SQL script generation failed' }
} finally { Pop-Location }
