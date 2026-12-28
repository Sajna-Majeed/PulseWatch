#!/usr/bin/env bash
set -euo pipefail

SQLCMD=""
if [[ -x /opt/mssql-tools18/bin/sqlcmd ]]; then
  SQLCMD=/opt/mssql-tools18/bin/sqlcmd
elif [[ -x /opt/mssql-tools/bin/sqlcmd ]]; then
  SQLCMD=/opt/mssql-tools/bin/sqlcmd
else
  echo "sqlcmd was not found in the SQL Server image." >&2
  exit 1
fi

if [[ -z "${MSSQL_SA_PASSWORD:-}" ]]; then
  echo "MSSQL_SA_PASSWORD is required." >&2
  exit 1
fi

run_sql() {
  local file="$1"
  echo "Applying ${file}"
  "${SQLCMD}" -S sqlserver,1433 -U sa -C -b -i "${file}"
}

export SQLCMDPASSWORD="${MSSQL_SA_PASSWORD}"

for attempt in $(seq 1 30); do
  if "${SQLCMD}" -S sqlserver,1433 -U sa -C -Q "SELECT 1" >/dev/null 2>&1; then
    break
  fi
  if [[ "${attempt}" -eq 30 ]]; then
    echo "SQL Server did not become ready." >&2
    exit 1
  fi
  sleep 2
done

run_sql /scripts/database/schema/001_create_database.sql
run_sql /scripts/database/migrations/001_prompt01_schema.sql
run_sql /scripts/database/schema/002_create_tables.sql
run_sql /scripts/database/migrations/002_prompt04_anomaly_model_version.sql
run_sql /scripts/database/migrations/003_prompt09_query_indexes.sql
run_sql /scripts/database/seed/001_development_seed.sql

echo "PulseWatch schema, migrations, and seed data applied."
