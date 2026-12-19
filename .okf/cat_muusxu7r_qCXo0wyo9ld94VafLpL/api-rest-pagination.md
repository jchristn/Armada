---
type: "Reference"
title: "REST pagination: GET query or POST /enumerate, EnumerationResult shape, unpaged exceptions"
description: "List via GET ?maxResults&skip&continuationToken&order&createdAfter&createdBefore&<filters> or POST /api/v1/<entity>/enumerate with a JSON body (query string overrides body); maxResults default 10, max 1000; result {Success, MaxResults, Skip, ContinuationToken, TotalRecords, Objects, TotalMs}; some routes return arrays."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:48:27.9781340Z"
slug: "api-rest-pagination"
category: "cat_muusxu7r_qCXo0wyo9ld94VafLpL"
links: ["data-enumeration-query", "api-mcp-enumerate", "api-rest-conventions"]
version: "2"
salience: "0.5"
---
docs/REST_API.md "Pagination"; model [[data-enumeration-query]].
Parameters: maxResults (default 10, clamped 1-1000), skip or continuationToken (the two names of 1.x, pageNumber and pageSize, answer code Removed), order (CreatedAscending | CreatedDescending default), createdAfter / createdBefore (ISO 8601). Filters: status (missions, voyages, captains), fleetId (vessels), vesselId / captainId (missions, docks, events), voyageId (missions, events), missionId (events), type or eventType (events), userId (admin-only narrowing of Category A rows; ignored for regular users), tenantId (global-admin narrowing).
Frozen unpaged exceptions (do not expect EnumerationResult): JSON arrays from GET /api/v1/harbors, /model-endpoints, /inbox, /conversations/actions, /releases/{id}/github/pull-requests, /doctor; GET /api/v1/jobs -> {Success, Objects, TotalRecords}; POST /conversations/{id}/messages/enumerate -> AskMessagePage {Messages, HasMore} (cursor BeforeSequence); GET /workspace/vessels/{id}/search -> WorkspaceSearchResult; captain/mission logs -> {Log, Lines, TotalLines, ...} with line offsets (lines, offset). Vessel health has its own POST /api/v1/vessel-health/enumerate with richer sort/filter.
