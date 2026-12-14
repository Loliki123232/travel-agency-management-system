$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
& (Join-Path $PSScriptRoot 'Start-Stack.ps1') -ProjectName 'travel-agency-release'
$exe = Join-Path $PSScriptRoot 'app\TravelAgencyManagementSystem.Wpf.exe'
$app = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -PassThru -Wait
if ($app.ExitCode -ne 0) { exit $app.ExitCode }
