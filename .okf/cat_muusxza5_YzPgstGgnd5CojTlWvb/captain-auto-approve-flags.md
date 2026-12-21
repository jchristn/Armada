---
type: "Reference"
title: "Captain auto-approve flags per runtime and the per-captain/per-vessel switch"
description: "CLI tool permissions (Refuse, ApproveInArmada, Bypass) decide whether a CLI captain gets its bypass flag. 2.0.0 replaced captain autoApprove and Vessel.AutoApprove with them. Missions default to Bypass, conversation turns to ApproveInArmada."
timestamp: "2026-10-05T05:34:32.0155230Z"
created: "2026-10-05T05:34:31.6754950Z"
slug: "captain-auto-approve-flags"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["ask-captain-auto-approve-off", "audit-command-events", "harbor-link-authentication"]
version: "1"
salience: "0.5"
---
docs/SECURITY_REVIEW.md "Running agents safely" (F-23 mitigated, F-28 fixed) and docs/CAPTAINS.md#cli-tool-permissions. The flags with Bypass, and without it:
- Claude Code: --dangerously-skip-permissions / --permission-mode acceptEdits --allowedTools mcp__armada
- Codex: --sandbox workspace-write (--dangerously-bypass-approvals-and-sandbox on Windows) / --sandbox workspace-write
- Gemini: --approval-mode yolo / --approval-mode auto_edit
- Cursor: --force / no --force
- OpenCode: --auto / no --auto
- Mux: --yolo / --approval-policy deny (an explicit captain Mux policy wins)
- ApiEndpoint: tools run in-process through Armada.
For a mission the policy of the employee wins, then the captain's, then permissions.missionDefaultPolicy (Bypass). For a turn the conversation's own policy comes first, and the last fallback is permissions.turnDefaultPolicy (ApproveInArmada). CliPermissionPolicyResolver is the one owner. Set it with MCP set_captain_cli_permission_policy or set_employee_cli_permission_policy. With Bypass a captain can do anything the Armada OS account can. Recommendations: a dedicated unprivileged OS account or a container, Refuse where unattended shell is not needed, Harbors on separate machines for untrusted repositories (requireHarborForLaunch), the Admiral on localhost, and a look at the audit.command events.
