---
type: "Reference"
title: "Conversation REST routes (/api/v1/conversations)"
description: "2.0.0 moved /api/v1/ask/threads to /api/v1/conversations, and executives to /api/v1/executives. The removed routes answer with a removal notice."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:49:44.3929830Z"
slug: "api-ask-rest-routes"
category: "cat_muusxu7r_qCXo0wyo9ld94VafLpL"
links: ["arch-ask-armada-flow", "api-mcp-ask-gate", "api-websocket-events", "decision-v1-not-ready-surfaces-d3"]
version: "2"
salience: "0.5"
---
The routes are listed with their bodies in docs/REST_API.md under "Conversations and executives", and completely in its Quick Endpoint Summary. Create a conversation with POST /api/v1/conversations, send with POST /api/v1/conversations/{id}/messages, answer a proposal with POST .../proposals/{pid}/approve or /reject (a signed-in person, or a harness token that was lent the approval). Lists are POST .../enumerate. Only the person who started a conversation can write in it; a shared one can be read by its office.
