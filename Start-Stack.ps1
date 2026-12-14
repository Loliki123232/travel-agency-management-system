param([string]$ProjectName)

$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Install Docker Desktop for Windows with Linux containers.'
}
& { $ErrorActionPreference = 'Continue'; docker info --format '{{.ServerVersion}}' 2>$null | Out-Null }
if ($LASTEXITCODE -ne 0) {
    throw 'Docker Engine is unavailable. Open Docker Desktop and wait for Engine running.'
}

$composeProject = @('compose')
if ($ProjectName) { $composeProject += @('--project-name', $ProjectName) }

if (-not (Test-Path -LiteralPath '.env')) {
    if ($ProjectName) {
        $volumeName = "${ProjectName}_postgres_data"
    }
    else {
        foreach ($key in 'POSTGRES_DB', 'POSTGRES_USER', 'POSTGRES_PASSWORD') {
            if ([string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($key))) {
                Remove-Item -LiteralPath "Env:$key" -ErrorAction SilentlyContinue
            }
        }

        $composeConfig = docker @composeProject --env-file '.env.example' config --format json
        if ($LASTEXITCODE -ne 0) { throw 'The Docker Compose configuration could not be read.' }
        $volumeName = (($composeConfig -join "`n") | ConvertFrom-Json).volumes.postgres_data.name
        if (-not $volumeName) { throw 'The PostgreSQL volume name could not be resolved.' }
    }

    $volumes = docker volume ls --format '{{.Name}}'
    if ($LASTEXITCODE -ne 0) { throw 'The Docker volume list could not be read.' }
    if ($volumes -contains $volumeName) {
        throw "Existing PostgreSQL volume '$volumeName'. Copy the .env file from the previous installation into this folder."
    }

    $generator = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $bytes = New-Object byte[] 24
        $generator.GetBytes($bytes)
        $newPassword = [BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant()
    }
    finally { $generator.Dispose() }
    $template = Get-Content -Raw -Encoding UTF8 -LiteralPath '.env.example'
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot '.env'), $template.Replace('change_this_password', $newPassword))
}

$settings = @{}
Get-Content -Encoding UTF8 -LiteralPath '.env' | ForEach-Object {
    if ($_ -match '^\s*([A-Z][A-Z0-9_]*)\s*=(.*)$') {
        $settings[$Matches[1]] = $Matches[2].Trim().Trim([char]34).Trim([char]39)
    }
}
foreach ($key in 'POSTGRES_DB', 'POSTGRES_USER', 'POSTGRES_PASSWORD') {
    if ([string]::IsNullOrWhiteSpace($settings[$key])) {
        throw "Set $key in .env."
    }
}
if ($settings.POSTGRES_PASSWORD -eq 'change_this_password') {
    throw 'Set POSTGRES_PASSWORD in .env. Keep the existing password when updating an installation.'
}
if ($settings.POSTGRES_DB -notmatch '^[A-Za-z_][A-Za-z0-9_]{0,62}$' -or
    $settings.POSTGRES_USER -notmatch '^[A-Za-z_][A-Za-z0-9_]{0,62}$') {
    throw 'POSTGRES_DB and POSTGRES_USER must be valid unquoted PostgreSQL names.'
}

$port = 5080
if ($settings.ContainsKey('TRAVEL_API_PORT') -and
    (-not [int]::TryParse($settings.TRAVEL_API_PORT, [ref]$port) -or $port -lt 1024 -or $port -gt 65535)) {
    throw 'Set TRAVEL_API_PORT in .env to a TCP port from 1024 to 65535.'
}
foreach ($key in 'TRAVEL_SEED_DEMO', 'TRAVEL_SEED_ADMIN') {
    if ($settings.ContainsKey($key) -and $settings[$key] -notin @('true', 'false')) {
        throw "Set $key in .env to true or false."
    }
}
# Compose gives process variables precedence over .env, so use the same validated settings for both.
foreach ($key in 'POSTGRES_DB', 'POSTGRES_USER', 'POSTGRES_PASSWORD', 'TRAVEL_API_PORT', 'TRAVEL_SEED_DEMO', 'TRAVEL_SEED_ADMIN',
    'TRAVEL_SMTP_HOST', 'TRAVEL_SMTP_PORT', 'TRAVEL_SMTP_FROM', 'TRAVEL_SMTP_USERNAME', 'TRAVEL_SMTP_PASSWORD') {
    if ($settings.ContainsKey($key)) {
        [Environment]::SetEnvironmentVariable($key, $settings[$key], 'Process')
    }
    else {
        Remove-Item -LiteralPath "Env:$key" -ErrorAction SilentlyContinue
    }
}

$composeArgs = $composeProject + @('--env-file', '.env')

docker @composeArgs up -d --no-recreate --wait --wait-timeout 90 postgres
if ($LASTEXITCODE -ne 0) {
    throw 'PostgreSQL did not reach a ready state. Check docker compose logs postgres.'
}

# Use the Compose network so PostgreSQL applies the same remote authentication rules as for the API.
$checkSql = 'export PGPASSWORD=$POSTGRES_PASSWORD; exec psql -w -h postgres -U $POSTGRES_USER -d $POSTGRES_DB -Atqc SELECT\ 1'
$result = & {
    $ErrorActionPreference = 'Continue'
    docker @composeArgs run --rm --no-deps -T --entrypoint sh postgres -c $checkSql 2>$null
}
if ($LASTEXITCODE -ne 0 -or $result -ne '1') {
    throw 'PostgreSQL rejected the database or credentials in .env. Restore the settings used to create the existing volume.'
}

docker @composeArgs up -d --build api
if ($LASTEXITCODE -ne 0) {
    throw "API could not start. Check the Docker build output and whether local TCP port $port is available."
}

$env:TravelAgencyApi__BaseUrl = "http://127.0.0.1:$port/"
$deadline = [DateTime]::UtcNow.AddSeconds(90)
do {
    try {
        $health = Invoke-RestMethod -Uri "$($env:TravelAgencyApi__BaseUrl)health" -TimeoutSec 2
        if ($health.status -eq 'ready') {
            # Do not pass database or SMTP credentials to the desktop process.
            foreach ($key in 'POSTGRES_DB', 'POSTGRES_USER', 'POSTGRES_PASSWORD', 'ConnectionStrings__DefaultConnection',
                'TRAVEL_SMTP_HOST', 'TRAVEL_SMTP_PORT', 'TRAVEL_SMTP_FROM', 'TRAVEL_SMTP_USERNAME', 'TRAVEL_SMTP_PASSWORD') {
                Remove-Item -LiteralPath "Env:$key" -ErrorAction SilentlyContinue
            }
            return
        }
    }
    catch { Start-Sleep -Seconds 2 }
} while ([DateTime]::UtcNow -lt $deadline)

docker @composeArgs logs --tail 30 api
throw 'The API did not become ready. See the startup diagnostics above.'
