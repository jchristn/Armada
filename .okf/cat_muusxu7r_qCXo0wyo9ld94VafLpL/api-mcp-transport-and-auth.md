---
type: "Reference"
title: "MCP server: endpoints, transports, auth, rate limit"
description: "Voltaic McpHttpServer on McpPort 7891: Streamable HTTP at /mcp (legacy /rpc + /events), plus the bridge `armada mcp stdio`; same tools via McpToolRegistrar.RegisterAll; every call needs a personal, harness or run token; Mcp.ToolCallsPerSecond (100, 0 = no limit) per client."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:48:54.3309220Z"
slug: "api-mcp-transport-and-auth"
category: "cat_muusxu7r_qCXo0wyo9ld94VafLpL"
links: ["loopback-mcp-unauthenticated", "mcp-tool-authorization-registry", "mcp-tool-caller-scoping", "api-mcp-tool-families", "api-mcp-error-codes"]
version: "2"
salience: "0.5"
---
Code: ArmadaServer (McpHttpServer(mcpHostname, McpPort); "0.0.0.0" becomes "*" for HttpListener; ServerName "Armada", ServerVersion 1.0.0; IncludeToolExceptionMessages = true; RateLimits.ToolCallsPerSecond = settings.Mcp.ToolCallsPerSecond; AuthenticationHandler = AuthenticateMcpRequestAsync; RegisterMcpTools), src/Armada.Server/Mcp/McpToolRegistrar.cs, Armada.Helm McpStdioCommand; docs/MCP_API.md.
Transports: HTTP POST /mcp (JSON-RPC), GET /mcp (SSE notifications), DELETE /mcp (end session); legacy /rpc + /events kept for older clients; stdio via `armada mcp stdio` (a bridge to the HTTP endpoint of the running Admiral, with a token). Hostname shared with Rest.Hostname; with "localhost" the listener may bind [::1] only, so use localhost not 127.0.0.1.
Auth: Authorization: Bearer with a personal or harness token; captains send their run token as X-Token; anything else, or nothing -> 401; credential claims (tenantId, userId, isAdmin, isTenantAdmin, authMethod, conversationId) flow to handlers via Voltaic RpcCallContext (McpToolHelpers.ResolveCallerContext). The loopback exception of 1.x is gone ([[loopback-mcp-unauthenticated]], [[mcp-tool-authorization-registry]]). Guessable credentials count toward login rate limiting (429 + Retry-After). Per-tool permission levels from McpToolAuthorizationRegistry; by-id lookups via McpCallerScope ([[mcp-tool-caller-scoping]]). Rate-limited calls and gate refusals return isError tool results. MCP is not relayed by Armada.Proxy. Client setup: `armada mcp install` makes a harness token and writes the entries.
