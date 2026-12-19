---
type: "Reference"
title: "Helm CLI (`armada`): server start/stop and config"
description: "armada server start|status|stop|restart controls the Admiral; the CLI talks to the active profile's Admiral with the session of armada login; armada config show|set|init; armada doctor."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:30:11.9427490Z"
slug: "helm-cli-server-commands"
category: "cat_muusxwq7_OhERdIVgGl16Il44xf7"
links: ["local-api-key-system-identity", "source-install-scripts", "tui-launch-and-options", "open-o18-stdio-mcp-no-auth"]
version: "2"
salience: "0.5"
---
The armada CLI (src/Armada.Helm, Spectre.Console) is a thin HTTP client. docs/CLI_REFERENCE.md is generated from the command tree and lists every command and option; `armada <cmd> --help` shows one.

Which Admiral: --server, --profile, ARMADA_SERVER_URL, or the active profile, else http://127.0.0.1:<admiralPort>. Which credential: --token or ARMADA_TOKEN, else the session that `armada login` stored (shared with the TUI). The apiKey of settings.json and X-Api-Key are gone since 2.0.0. An act that only a person may do asks for the password. Commands that need a local server can start an embedded one; `armada server start` works from the NuGet tool install. `armada mcp stdio` is a bridge to the Admiral's MCP endpoint ([[open-o18-stdio-mcp-no-auth]]). Server stop and restart need a global admin.
