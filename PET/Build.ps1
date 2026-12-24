[CmdletBinding()]
param([switch]$Installer)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot -StackName PETBuild
try {
    dotnet build .\PET.csproj --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'PET build failed.' }

    dotnet run --project .\tests\PET.Tests.csproj --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'PET checks failed.' }

    if ($Installer) {
        dotnet build ..\PET-INSTALL\PET-INSTALL.csproj --configuration Release
        if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }
        if (!(Test-Path -LiteralPath ..\PET-INSTALL\PET.msi)) { throw 'PET.msi was not produced.' }
    }
} finally {
    Pop-Location -StackName PETBuild
}
