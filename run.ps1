# Ejecutar La Nieve
$dotnetCmd = "dotnet"
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    $path = "$env:ProgramFiles\dotnet\dotnet.exe"
    if (Test-Path $path) { $dotnetCmd = $path } else {
        Write-Error "Instale .NET 8 SDK: https://dotnet.microsoft.com/download/dotnet/8.0"
        exit 1
    }
}

Set-Location $PSScriptRoot
& $dotnetCmd run --project "src\LaNieve.App\LaNieve.App.csproj"
