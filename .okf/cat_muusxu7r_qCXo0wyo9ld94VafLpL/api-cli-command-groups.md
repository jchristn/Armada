---
type: "Reference"
title: "CLI (`armada`) command surface"
description: "docs/CLI_REFERENCE.md lists every command, argument and option, generated from the command tree (Docs.ApiReferences fails when it drifts); names, options, exit codes and --json field names are frozen for a major release."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:50:21.5717710Z"
slug: "api-cli-command-groups"
category: "cat_muusxu7r_qCXo0wyo9ld94VafLpL"
links: ["arch-helm-cli-client", "api-frozen-surface-1-0", "helm-cli-server-commands"]
version: "2"
salience: "0.5"
---
Commands are registered in src/Armada.Helm (Program.cs) and frozen in docs/api-surface-2.0.json "cli". docs/CLI_REFERENCE.md is generated from the same tree. Help: `armada`, `armada <cmd> --help`. Names and IDs are accepted interchangeably.

Most used: login, go, status, watch, log, diff, inbox, doctor, executive, org, employee, voyage, mission, vessel, captain, fleet, token, mcp, server, config, tui. Since 2.0.0: `armada freeze` with cancel took the place of `captain stop-all`, and a person signs in with `armada login` first. Removed names answer with the replacement (docs/REMOVED_IN_2.0.md). Exit status 0 is success. Architecture: [[arch-helm-cli-client]].
