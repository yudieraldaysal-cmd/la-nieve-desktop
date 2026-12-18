# Script de compilación para La Nieve
$dotnet = @(
    "dotnet",
    "$env:ProgramFiles\dotnet\dotnet.exe",
    "${env:ProgramFiles(x86)}\dotnet\dotnet.exe"
) | Where-Object { $_ -eq "dotnet" -or (Test-Path $_) } | Select-Object -First 1

if (-not $dotnet) {
    Write-Error "No se encontró .NET SDK. Instale .NET 8 desde https://dotnet.microsoft.com/download/dotnet/8.0"
    exit 1
}

if ($dotnet -ne "dotnet") { $dotnet = "& `"$dotnet`"" }

Set-Location $PSScriptRoot
Invoke-Expression "$dotnet restore LaNieve.sln"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Invoke-Expression "$dotnet build LaNieve.sln -c Release"
exit $LASTEXITCODE
