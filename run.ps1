$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Install the .NET 11 SDK to run the client from source.'
}
& (Join-Path $PSScriptRoot 'Start-Stack.ps1')
dotnet run --project '.\src\TravelAgencyManagementSystem.Wpf\TravelAgencyManagementSystem.Wpf.csproj'
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
