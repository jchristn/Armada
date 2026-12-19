---
type: "Project"
title: "Helm CLI architecture: thin HTTP client with embedded-server fallback"
description: "`armada` (Armada.Helm, Spectre.Console CommandApp) calls the REST API of the active profile's Admiral through ArmadaApiClient with the session of armada login; if a local Admiral is not healthy, EnsureServerAsync starts an embedded one in the process."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:43:52.4555400Z"
slug: "arch-helm-cli-client"
category: "cat_muusxpej_fFcrkl1kT8saFkSBRBP"
links: ["api-cli-command-groups", "arch-armada-client-sdk", "arch-solution-projects"]
version: "2"
salience: "0.5"
---
Files: src/Armada.Helm/Program.cs (config.SetApplicationName("armada"); AddCommand/AddBranch registrations), Commands/BaseCommand.cs, Commands/*Command.cs + *Settings.cs pairs, Infrastructure/EmbeddedServer.cs, TypeRegistrar/TypeResolver, HelmHttpError, Rendering/TableRenderer.cs; ArmadaApiClient lives in src/Armada.Core/Client.

BaseCommand: loads ArmadaSettings; GetBaseUrl() = "http://127.0.0.1:" + AdmiralPort (IPv4 loopback avoids slow IPv6 localhost fallback; Watson binds "localhost" to IPv4); sends the session of `armada login`, or --token / ARMADA_TOKEN (since 2.0.0; 1.x sent the local API key). EnsureServerAsync: health check; when down, EmbeddedServer.StartAsync runs a full Admiral in the CLI process (Helm references Armada.Server), then ensures the default fleet. Common options on most commands: --json, --max-results, --skip, --continuation-token, --verbose; exit code 0/non-zero is part of the 1.0 contract. `armada tui` hosts Armada.Tui (which uses Armada.Client instead). `armada mcp stdio` runs the MCP tool set over stdio (a bridge to the running Admiral, with a token). Command catalog: [[api-cli-command-groups]].
