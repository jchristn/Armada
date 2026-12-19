---
type: "Project"
title: "ArmadaWebSocketHub: authenticated, tenant-scoped real-time delivery"
description: "The /ws hub on the REST port authenticates every upgrade in PreRouting (headers, ?token=, or armada-token.<b64> subprotocol), keeps per-socket identity, sends entity events to those who may read the record (admins may opt into all tenants) and conversation events only to the owner; a command answers as its route does."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:43:15.5034730Z"
slug: "arch-websocket-hub"
category: "cat_muusxpej_fFcrkl1kT8saFkSBRBP"
links: ["api-websocket-connection", "api-websocket-events", "api-websocket-commands", "arch-ask-armada-flow"]
version: "2"
salience: "0.5"
---
Files: src/Armada.Server/WebSocket/ArmadaWebSocketHub.cs (AuthorizeUpgradeAsync, HandleWebSocketAsync, BroadcastToTenant, SendToUser, Broadcast*Change helpers, EntityChanged event), WebSocketCommandHandler.cs (IsAuthorized; command actions), WebSocketClientState.cs, WebSocketCredentials.cs, WebSocketSurface.cs (declared contract used by the API surface generator and E2E.ApiContract).

Auth: ArmadaServer PreRouting intercepts /ws upgrades before Watson completes the handshake and returns 401 if unauthenticated (run tokens refused). Delivery: entity changes (mission/voyage/captain/check-run/objective/deployment/incident/runbook-execution/approval-needed/generic events) go to sockets of the entity's tenant; events whose tenant cannot be resolved go to global admins only; global admins can subscribe with AllTenants: true; conversation.*, turn.* and proposal.* go only to the owner's sockets. Producers: services expose callbacks wired at startup (MissionService.OnReviewRequested -> BroadcastApprovalNeeded, CheckRunService.OnCheckRunChanged, ObjectiveService, DeploymentService, IncidentService, RunbookService, AgentLifecycleHandler, MissionLandingHandler, ConversationService). AskWorkTracker subscribes to EntityChanged. Since 2.0.0 a command no longer needs a global administrator: it has the permissions of its route and the reply of the route. The hub was hardened in Ask Phase 0 (previously unauthenticated broadcast-to-all). Through Armada.Proxy the query string and subprotocol header are forwarded to the local upgrade.
