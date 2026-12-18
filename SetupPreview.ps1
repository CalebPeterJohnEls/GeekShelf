$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host 'Install the .NET 10 SDK or run docker compose up --build.'
    exit 1
}
if (-not (dotnet --list-sdks | Select-String '^10\.')) {
    Write-Host 'The .NET 10 SDK is required. Install it or use Docker.'
    exit 1
}
dotnet run --project web/GeekShelf_Web/GeekShelf_Web.csproj --launch-profile http
