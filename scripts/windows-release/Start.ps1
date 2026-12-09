$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Install Docker Desktop for Windows and start it in Linux containers mode.'
}

$settingsFile = Join-Path $PSScriptRoot '.env'
if (-not (Test-Path -LiteralPath $settingsFile)) {
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $bytes = New-Object byte[] 24
        $random.GetBytes($bytes)
        $password = [BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant()
    }
    finally {
        $random.Dispose()
    }
    $template = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $PSScriptRoot '.env.example')
    [IO.File]::WriteAllText($settingsFile, $template.Replace('change_this_password', $password))
}

$settings = @{}
Get-Content -Encoding UTF8 -LiteralPath $settingsFile | ForEach-Object {
    if ($_ -match '^\s*([A-Z][A-Z0-9_]*)\s*=(.*)$') {
        $settings[$Matches[1]] = $Matches[2].Trim().Trim([char]34).Trim([char]39)
    }
}

foreach ($key in 'POSTGRES_DB', 'POSTGRES_USER', 'POSTGRES_PASSWORD') {
    if ([string]::IsNullOrWhiteSpace($settings[$key])) {
        throw "Set $key in .env before starting the application."
    }
}
if ($settings.POSTGRES_PASSWORD -eq 'change_this_password') {
    throw 'Set a unique POSTGRES_PASSWORD in .env.'
}

$connection = New-Object System.Data.Common.DbConnectionStringBuilder
$connection['Host'] = '127.0.0.1'
$connection['Port'] = '55432'
$connection['Database'] = $settings.POSTGRES_DB
$connection['Username'] = $settings.POSTGRES_USER
$connection['Password'] = $settings.POSTGRES_PASSWORD
$env:ConnectionStrings__DefaultConnection = $connection.ConnectionString

foreach ($key in 'TRAVEL_SMTP_HOST', 'TRAVEL_SMTP_PORT', 'TRAVEL_SMTP_FROM', 'TRAVEL_SMTP_USERNAME', 'TRAVEL_SMTP_PASSWORD') {
    if ($settings.ContainsKey($key)) {
        [Environment]::SetEnvironmentVariable($key, $settings[$key], 'Process')
    }
}

docker compose --project-name travel-agency-release --env-file .env up -d --no-recreate --wait --wait-timeout 90
if ($LASTEXITCODE -ne 0) {
    throw 'PostgreSQL could not start. Check Docker Desktop and port 55432.'
}

$exe = Join-Path $PSScriptRoot 'app\TravelAgencyManagementSystem.Wpf.exe'
$app = Start-Process -FilePath $exe -WorkingDirectory (Split-Path -Parent $exe) -PassThru -Wait
if ($app.ExitCode -ne 0) {
    throw "Application exited with code $($app.ExitCode)."
}
