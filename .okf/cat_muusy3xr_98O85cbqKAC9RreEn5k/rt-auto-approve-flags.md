---
type: "Reference"
title: "Auto-approve: each runtime's \"do not ask\" flag and how to turn it off"
description: "By default missions run unattended: Claude --dangerously-skip-permissions, Codex --sandbox workspace-write (Windows --dangerously-bypass-approvals-and-sandbox), Gemini --approval-mode yolo, Cursor --force, Mux --yolo, OpenCode --auto; the CLI tool permission policy Refuse or ApproveInArmada switches to safer modes."
timestamp: "2026-10-05T05:52:14.8822180Z"
created: "2026-10-05T05:37:49.9659240Z"
slug: "rt-auto-approve-flags"
category: "cat_muusy3xr_98O85cbqKAC9RreEn5k"
links: ["rt-claude-code-runtime", "rt-ask-thread-mcp-token", "captain-auto-approve-flags", "ask-captain-auto-approve-off"]
version: "2"
salience: "0.5"
---
Runtime view (security view: [[captain-auto-approve-flags]], [[ask-captain-auto-approve-off]]). Captains run in a git worktree with nobody to answer prompts, so each CLI gets its bypass flag for missions by default (permissions.missionDefaultPolicy is Bypass; docs/CAPTAINS.md#cli-tool-permissions). The employee's policy, then the captain's, overrides it. The captain option autoApprove and Vessel.AutoApprove of 1.x are gone since 2.0.0; the upgrade turns them into policies and command rules. CaptainRuntimeOptions.GetAutoApprove answers from Captain.CliPermissionPolicy.

Without the bypass flag: Claude Code uses --permission-mode acceptEdits plus --allowedTools mcp__armada (shell commands need allow rules in the project's Claude settings, or an approval under ApproveInArmada); Codex keeps --sandbox workspace-write; Mux uses its per-captain approval policy. With it a captain can run anything the Admiral's (or Harbor's) user can; the worktree is not a sandbox. An employee's authority covers Armada's MCP tools only, not the agent's own shell and file tools. Review audit.command events.
