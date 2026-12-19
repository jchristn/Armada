---
type: "Reference"
title: "REST route families and notable non-CRUD endpoints"
description: "Map of /api/v1 route groups: auth/tenants/users/credentials, status/settings/server, fleets/vessels (+git, readiness, landing preview, build-context, import, health), voyages/missions (+status, review, restart, retry-landing, diff, log, instructions), captains (+tools, unquarantine, chat, stop), ask, signals, events, docks, merge-queue, harbors, jobs, fleet-actions, delivery, backlog/planning, config, memories, token usage, workspace, history."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:51:49.9254420Z"
slug: "api-rest-route-families"
category: "cat_muusxu7r_qCXo0wyo9ld94VafLpL"
links: ["api-rest-conventions", "api-ask-rest-routes", "api-frozen-surface-1-0"]
version: "2"
salience: "0.5"
---
Every route is listed with its tier, request and response in docs/api-surface-2.0.json; docs/REST_API.md explains them and Armada.postman_collection.json has a request for each. Docs.RouteCoverage fails when a route has no WebSocket command (or a listed reason), no method in an SDK, no Postman request or no doc entry.

Groups (under /api/v1): people and access (authenticate, account, whoami, users, tenants, credentials, vault, secrets); server (status, settings, server, doctor, backup, restore, storage, upgrade-report); repositories (fleets, vessels, vessel-health, workspace, docks, merge-queue); work (voyages, missions, plans, objectives, inbox, jobs, fleet-actions, check-runs, stage-outcomes); agents (captains, runtime-logins, model-endpoints, harbors, battery, usage); the organization (employees, employee-templates, executives, conversations, organization, standing-orders, triggers, wakes, consults, escalations, findings, disputes, freezes, guards, lineages, budgets, peers under a2a); delivery (releases, registries, deployments, environments, incidents, runbooks); configuration (pipelines, playbooks, skills, prompt-templates, workflow-profiles, project-profiles, memories, tool-servers); history (events, history, activity, insights, request-history, token-usage, blackbox).

Removed in 2.0.0 and answered with 410 and the replacement: personas, signals, ask, backlog, planning-sessions and objective-refinement-sessions (docs/REMOVED_IN_2.0.md).
