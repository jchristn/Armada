---
type: "Reference"
title: "Database providers: SQLite (default) and PostgreSQL"
description: "settings.database.type selects Sqlite (default, file armada.db under the data dir, WAL + foreign keys) or Postgresql; MySQL and SQL Server were removed in 1.7.0; DatabaseDriverFactory.Create builds the driver; PostgreSQL supports pooling and requireEncryption."
timestamp: "2026-10-05T05:44:53.9509810Z"
created: "2026-10-05T05:44:53.0932690Z"
slug: "data-four-providers"
category: "cat_muusy1gt_248CdH2rpykTOPBMtp1"
links: ["data-methods-pattern", "data-pre-migration-backup", "data-sqlite-only-features", "data-parity-and-upgrade-tests"]
version: "1"
salience: "0.5"
---
Code: src/Armada.Core/Database/DatabaseDriverFactory.cs (Create(DatabaseSettings, LoggingModule) -> SqliteDatabaseDriver | PostgresqlDatabaseDriver; CreateAndInitializeAsync for tools/tests), DatabaseDriver.cs (abstract; ~50 I*Methods properties; InitializeAsync, GetSchemaVersionAsync, GetLatestSchemaVersion, GetPendingMigrationCountAsync), src/Armada.Core/Settings/DatabaseSettings.cs (DatabaseTypeEnum Sqlite, Postgresql). MySQL and SQL Server support was removed in 1.7.0 (no users ran them); an operator on either must move to SQLite or PostgreSQL before upgrading, or stay on 1.6.x. New schema work is written twice, not four times.

SQLite: connection string "Data Source=<filename>" (default armada.db, resolved under DataDirectory ~/.armada or ARMADA_DATA_DIR); NormalizeConnectionString forces ForeignKeys=true and DefaultTimeout >= 30 on every connection (the pragma is per-connection); InitializeAsync sets PRAGMA journal_mode=WAL. PostgreSQL: hostname, port (0 = default 5432), username, password, databaseName, schema (PostgreSQL), minPoolSize 0-100, maxPoolSize 1-200, connectionLifetimeSeconds (>= 30), connectionIdleTimeoutSeconds (>= 10), requireEncryption, logQueries; plus migration backup settings ([[data-pre-migration-backup]]). The v0.1 -> v0.2 settings change replaced databasePath with the database object (migrations/migrate_v0.1.0_to_v0.2.0.*). Parity across both is enforced by the DB parity script ([[data-parity-and-upgrade-tests]]); a few features remain SQLite-only ([[data-sqlite-only-features]]).
