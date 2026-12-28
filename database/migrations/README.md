# Migrations

Schema changes after the initial create scripts belong here as numbered, version-controlled SQL files.

Apply order:

1. `database/schema/001_create_database.sql`
2. `database/migrations/001_prompt01_schema.sql`
3. `database/schema/002_create_tables.sql`
4. `database/migrations/002_prompt04_anomaly_model_version.sql`
5. `database/migrations/003_prompt09_query_indexes.sql`
6. `database/seed/001_development_seed.sql`

`database/schema/apply-schema.ps1` applies that sequence. `001_prompt01_schema.sql` rebuilds foundation tables when the original column names are still present. Do not edit applied migration files. Add a new numbered script for each subsequent change.
