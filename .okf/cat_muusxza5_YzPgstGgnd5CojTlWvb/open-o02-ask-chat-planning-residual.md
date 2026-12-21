---
type: "Project"
title: "O-02 (High, partly closed): captain chat and planning keep the captain's auto-approve"
description: "Closed for conversation turns (F-27, then CLI tool permissions). What is left: acceptEdits mode can still edit files in the turn's temporary directory, and direct captain chat (TenantAdmin) uses the captain's own policy."
timestamp: "2026-10-05T05:35:59.7623940Z"
created: "2026-10-05T05:35:59.4136120Z"
slug: "open-o02-ask-chat-planning-residual"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["ask-captain-auto-approve-off", "captain-auto-approve-flags", "security-review-living-document"]
version: "1"
salience: "0.5"
---
Finding: any authenticated user could start an Ask thread turn that ran a CLI captain on the Admiral host with that captain's auto-approve flags. Closed in W1.9 for Ask turns (ask.captainAutoApprove default false; since 2.0.0 permissions.turnDefaultPolicy, default ApproveInArmada). Residual as of 2026-10-04: POST /api/v1/captains/{id}/chat and planning sessions (TenantAdmin) still launch with the captain's own setting (2.0.0 removed planning sessions: planning is a conversation turn under the turn policy); in acceptEdits mode Claude Code may still edit files and run file-system commands inside the turn's temporary working directory; other runtimes keep their documented auto-approve-off behavior (Codex --sandbox workspace-write, Gemini auto_edit, Mux deny). Owner: W6.3. Mitigation today: set the CLI tool permissions of a captain used for chat to Refuse.
