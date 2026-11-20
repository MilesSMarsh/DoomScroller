#!/usr/bin/env bash
# Runs the server tests headlessly; non-zero exit on failure.
#   tools/run-server-tests.sh              fast run, in-memory stores (Postgres tests are skipped)
#   tools/run-server-tests.sh --postgres [dotnet test args]
#       also runs the Postgres-backed tests (PostgresStoreTests) against the dev compose `postgres`
#       service. Starts it if needed, runs the tests in a container on the compose network, and
#       uses a throwaway database (ds_test_<guid>, migrated, then dropped); dev data is never touched.
#       Credentials come from Server/.env (POSTGRES_USER / POSTGRES_PASSWORD).
# Uses local `dotnet` if the ASP.NET Core runtime is installed (Arch: pacman -S aspnet-runtime
# aspnet-targeting-pack); otherwise runs inside the official .NET 10 SDK container.
set -euo pipefail
cd "$(dirname "$0")/../Server"
if [ "${1:-}" = "--postgres" ]; then
  shift
  set -a; . ./.env; set +a
  docker compose up -d --wait postgres >&2
  net=$(docker inspect "$(docker compose ps -q postgres)" --format '{{range $k,$v := .NetworkSettings.Networks}}{{$k}}{{end}}')
  exec docker run --rm --network "$net" -v "$PWD/..":/repo -w /repo/Server -e DOTNET_CLI_HOME=/tmp -e HOME=/tmp -e DS_BUILD_DIR=/tmp/ds-build \
    -e "DS_TEST_PG=Host=postgres;Username=${POSTGRES_USER:-doomscroller};Password=${POSTGRES_PASSWORD};Database=postgres" \
    --user "$(id -u):$(id -g)" mcr.microsoft.com/dotnet/sdk:10.0 \
    dotnet test --nologo -v q "$@"
fi
if dotnet --list-runtimes 2>/dev/null | grep -q Microsoft.AspNetCore.App; then
  exec dotnet test --nologo -v q "$@"
fi
echo "ASP.NET Core runtime not installed locally; running tests in Docker." >&2
# Mount the repo root: the server links CombatCore from Assets/Scripts/CombatCore.
exec docker run --rm -v "$PWD/..":/repo -w /repo/Server -e DOTNET_CLI_HOME=/tmp -e HOME=/tmp -e DS_BUILD_DIR=/tmp/ds-build \
  --user "$(id -u):$(id -g)" mcr.microsoft.com/dotnet/sdk:10.0 \
  dotnet test --nologo -v q "$@"
