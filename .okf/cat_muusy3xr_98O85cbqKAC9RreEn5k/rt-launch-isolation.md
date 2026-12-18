---
type: "Reference"
title: "Launch isolation: every captain launch sees only Armada's MCP server (no setting since 2.0.0)"
description: "Since 2.0.0 every launch is isolated: CaptainLaunchIsolationPlanner writes a per-launch config dir under the system temp directory with only the Armada MCP server and points the CLI at it. The old IsolateCaptainLaunch key is ignored."
timestamp: "2026-10-05T05:35:22.0806050Z"
created: "2026-10-05T05:35:21.7332160Z"
slug: "rt-launch-isolation"
category: "cat_muusy3xr_98O85cbqKAC9RreEn5k"
links: ["rt-mcp-config-generation", "rt-ask-thread-mcp-token"]
version: "2"
salience: "0.5"
---
Planner: src/Armada.Core/Services/CaptainLaunchIsolationPlanner.cs (pure; returns CaptainLaunchIsolationPlan with extra args, env overrides, IsolationConfigFile list). Applied by BaseAgentRuntime (StartAsync isolateLaunch defaults to true). Until 2.0.0 this was ArmadaSettings.IsolateCaptainLaunch (default false); 2.0.0 isolates every launch and ignores the key (docs/CAPTAINS.md, docs/UPGRADING.md). A launch without a run token, such as captain chat, gets no Armada server.

Per runtime: Claude Code --setting-sources project,local --strict-mcp-config --mcp-config <dir>/armada-mcp.json; Codex config.toml + CODEX_HOME; Gemini .gemini/settings.json + HOME/USERPROFILE redirect; Cursor .cursor/mcp.json + HOME/USERPROFILE; Mux mcp-servers.json + MUX_CONFIG_DIR; OpenCode and pi through CaptainThreadMcpPlanner (OPENCODE_CONFIG_CONTENT merged over the user config); ApiEndpoint not applicable. Scoped dir: a per-launch directory under the system temp directory, readable by its own account alone, removed after the run. When BaseAgentRuntime has a session token (thread-scoped Ask token), the scoped config carries X-Token and is written to a per-launch directory deleted when the process exits so concurrent launches do not collide. Isolation blocks the user's global MCP servers and settings but not the filesystem; it is not a sandbox.
