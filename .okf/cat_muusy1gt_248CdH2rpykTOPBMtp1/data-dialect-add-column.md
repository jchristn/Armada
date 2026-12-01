---
type: "Reference"
title: "Dialect rules for re-runnable ADD COLUMN per provider"
description: "PostgreSQL uses ADD COLUMN IF NOT EXISTS; the SQLite driver parses ADD COLUMN and checks pragma_table_info before running. MySQL and SQL Server were removed in 1.7.0, so there are no other dialects to write."
timestamp: "2026-10-05T05:45:30.7037250Z"
created: "2026-10-05T05:45:30.0841590Z"
slug: "data-dialect-add-column"
category: "cat_muusy1gt_248CdH2rpykTOPBMtp1"
links: ["data-migration-rules", "data-json-and-typed-columns"]
version: "1"
salience: "0.5"
---
Example v77 on each provider:
- PostgreSQL (Postgresql/Queries/TableQueries.cs): ALTER TABLE missions ADD COLUMN IF NOT EXISTS failure_kind TEXT NULL; ... wait_for_voyage_workers BOOLEAN NOT NULL DEFAULT FALSE;
- SQLite (Sqlite/Queries/TableQueries.cs): plain ALTER TABLE missions ADD COLUMN failure_kind TEXT NULL; booleans are INTEGER 0/1. SqliteDatabaseDriver.ExecuteMigrationAsync uses TryParseAddColumn (regex) + ColumnExistsAsync (SELECT COUNT(*) FROM pragma_table_info(@table) WHERE name = @column) to skip columns that already exist; it checks the schema rather than matching error text.
Other dialect notes: timestamps stored as ISO-8601 text on SQLite (FromIso8601) and native datetime on PostgreSQL; JSON lists stored as text columns *_json; enums stored as their string names.
