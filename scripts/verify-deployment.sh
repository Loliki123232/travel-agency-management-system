#!/usr/bin/env bash
set -euo pipefail

# The smoke test owns a unique temporary Compose project and its volume.
project="travel-ci-${GITHUB_RUN_ID:-local}-${GITHUB_RUN_ATTEMPT:-0}-$$"
fixture=$(mktemp)
dump=$(mktemp)
cleanup() {
  docker compose -p "$project" --env-file "$fixture" down --volumes
  rm -f "$fixture" "$dump"
}
trap cleanup EXIT
cat > "$fixture" <<EOF
POSTGRES_DB=travel_ci
POSTGRES_USER=travel_ci
POSTGRES_PASSWORD=$(openssl rand -hex 24)
TRAVEL_API_PORT=15080
TRAVEL_SEED_DEMO=true
TRAVEL_SEED_ADMIN=true
EOF

compose=(docker compose -p "$project" --env-file "$fixture")
"${compose[@]}" config --quiet
"${compose[@]}" up -d --wait postgres
"${compose[@]}" up -d --build api
api=http://127.0.0.1:15080
curl --fail --silent --show-error --retry 30 --retry-connrefused --retry-all-errors --retry-delay 2 "$api/health"
curl --fail --silent --show-error "$api/openapi/v1.json" | python3 -c 'import json,sys; assert "/api/trips/quote" in json.load(sys.stdin)["paths"]'
container=$("${compose[@]}" ps -q postgres)
docker inspect --format '{{json .HostConfig.PortBindings}}' "$container" |
  python3 -c 'import json,sys; assert not json.load(sys.stdin), "PostgreSQL must not publish a host port"'

curl --fail --silent --show-error "$api/api/transports" | python3 -c 'import json,sys; assert len(json.load(sys.stdin)) >= 8'
curl --fail --silent --show-error -H 'Content-Type: application/json' \
  -d '{"email":"clean@example.test","password":"Fixture-00001"}' "$api/api/auth/register" |
  python3 -c 'import json,sys; assert json.load(sys.stdin)["success"]'

"${compose[@]}" exec -T postgres pg_dump -U travel_ci -d travel_ci -Fc > "$dump"
"${compose[@]}" exec -T postgres createdb -U travel_ci travel_ci_restored
"${compose[@]}" exec -T postgres pg_restore -U travel_ci -d travel_ci_restored --exit-on-error < "$dump"
test "$("${compose[@]}" exec -T postgres psql -U travel_ci -d travel_ci_restored -Atc 'SELECT count(*) FROM "Customers"')" = 2
test "$("${compose[@]}" exec -T postgres psql -U travel_ci -d travel_ci_restored -Atc 'SELECT "Email" FROM "Customers" WHERE "IsAdmin"')" = testadmin@gmail.com

"${compose[@]}" restart api
curl --fail --silent --show-error --retry 30 --retry-connrefused --retry-all-errors --retry-delay 2 "$api/health"
curl --fail --silent --show-error -H 'Content-Type: application/json' \
  -d '{"email":"clean@example.test","password":"Fixture-00001"}' "$api/api/auth/login" |
  python3 -c 'import json,sys; assert json.load(sys.stdin)["success"]'
echo 'Clean deployment, OpenAPI, restart, backup and restore checks passed.'
