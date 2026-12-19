---
type: "Reference"
title: "Features that work only on SQLite"
description: "Built-in backup and restore. Everything else works on SQLite and PostgreSQL, the only two providers since 1.7.0."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:45:52.5878270Z"
slug: "data-sqlite-only-features"
category: "cat_muusy1gt_248CdH2rpykTOPBMtp1"
links: ["data-four-providers", "backup-and-restore", "retention-settings", "term-planning-session"]
version: "3"
salience: "0.5"
---
- The backup and restore routes, commands and MCP tools answer 400 on PostgreSQL; use pg_dump ([[backup-and-restore]]).
- The backup before a migration is a file copy on SQLite; on PostgreSQL the Admiral warns and asks for a confirmation ([[data-pre-migration-backup]]).
- Planning sessions, once SQLite only, were removed in 2.0.0.
Both factory resets delete the SQLite file and never touch an external database.
