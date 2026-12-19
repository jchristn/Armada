---
type: "Reference"
title: "ARMADA_INITIAL_ADMIN_PASSWORD for headless and Docker installs"
description: "Set ARMADA_INITIAL_ADMIN_PASSWORD (8 or more characters, not the former default) before the first start to choose admin@armada's password; without it the Admiral generates one and prints it once."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:33:39.9202000Z"
slug: "initial-admin-password-env"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["default-credentials-bind-guard", "docker-compose-stack", "default-bearer-token-retirement"]
version: "2"
salience: "0.5"
---
FirstCredentialService.InitialAdminPasswordEnvironmentVariable = "ARMADA_INITIAL_ADMIN_PASSWORD" (src/Armada.Core/Services/FirstCredentialService.cs). It is read at the start, used only when the first administrator has no password yet, and then removed from the process environment; captain launches strip it. Without it a new installation gets a generated password, printed once and kept in first-sign-in.txt in the data directory (or the Docker volume) until the first sign-in.

ARMADA_ENROLLMENT_CODE (at least 20 characters) is the other way in for a headless install: redeem it once for a personal token. Put either in docker/armada/.env or the shell environment; never commit a real value. Read docs/REMOTE_SERVER.md and docs/UPGRADING.md.
