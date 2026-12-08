$ErrorActionPreference = 'Stop'

Set-Location $PSScriptRoot

$envFile = Join-Path $PSScriptRoot '.env'

if (-not (Test-Path $envFile)) {
    throw '.env file not found.'
}

$settings = @{}

Get-Content $envFile | ForEach-Object {
    $line = $_.Trim()

    if ($line -and -not $line.StartsWith('#') -and $line.Contains('=')) {
        $parts = $line -split '=', 2
        $settings[$parts[0].Trim()] = $parts[1].Trim().Trim([char]34).Trim([char]39)
    }
}

$db = if ($settings.POSTGRES_DB) { $settings.POSTGRES_DB } else { 'TravelAgencyManagementSystemDb' }
$user = if ($settings.POSTGRES_USER) { $settings.POSTGRES_USER } else { 'postgres' }
$password = $settings.POSTGRES_PASSWORD

if ([string]::IsNullOrWhiteSpace($password) -or $password -eq 'change_this_password') {
    throw 'Set a valid POSTGRES_PASSWORD in .env.'
}

$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=$db;Username=$user;Password=$password"

foreach ($key in 'TRAVEL_SMTP_HOST', 'TRAVEL_SMTP_PORT', 'TRAVEL_SMTP_FROM', 'TRAVEL_SMTP_USERNAME', 'TRAVEL_SMTP_PASSWORD') {
    if ($settings.ContainsKey($key)) {
        [Environment]::SetEnvironmentVariable($key, $settings[$key], 'Process')
    }
}

$containerName = 'travel-agency-postgres'
$containers = & {
    $ErrorActionPreference = 'Continue'
    docker ps -a --filter "name=$containerName" --format '{{.Names}} {{.State}}' 2>&1
}

if ($LASTEXITCODE -ne 0) {
    throw 'Docker Engine is unavailable. Open Docker Desktop, wait for Engine running, and rerun this script.'
}

$container = $containers | Where-Object { $_ -like "$containerName *" }
if ($container) {
    if ($container -ne "$containerName running") {
        docker start travel-agency-postgres | Out-Null

        if ($LASTEXITCODE -ne 0) {
            throw 'Failed to start PostgreSQL container.'
        }
    }
}
else {
    docker compose up -d --no-recreate

    if ($LASTEXITCODE -ne 0) {
        throw 'Failed to start PostgreSQL using Docker Compose.'
    }
}

$ready = $false

for ($i = 0; $i -lt 30; $i++) {
    docker exec travel-agency-postgres pg_isready -U $user -d $db 2>$null | Out-Null

    if ($LASTEXITCODE -eq 0) {
        $ready = $true
        break
    }

    Start-Sleep -Seconds 2
}

if (-not $ready) {
    throw 'PostgreSQL did not become ready.'
}

Write-Host 'PostgreSQL is ready. Starting WPF application...'

dotnet run --project '.\src\TravelAgencyManagementSystem.Wpf\TravelAgencyManagementSystem.Wpf.csproj'

if ($LASTEXITCODE -ne 0) {
    throw 'WPF application exited with an error.'
}
