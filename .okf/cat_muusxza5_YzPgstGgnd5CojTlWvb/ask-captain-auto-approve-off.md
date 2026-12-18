---
type: "Reference"
title: "Conversation turns follow permissions.turnDefaultPolicy (ask.captainAutoApprove is gone since 2.0.0)"
description: "Any authenticated user can start a conversation turn, so turns launch the CLI without its bypass flag unless permissions.turnDefaultPolicy is Bypass (default ApproveInArmada). 2.0.0 replaced ask.captainAutoApprove; an upgrade with it on sets Bypass and warns."
timestamp: "2026-10-05T05:34:24.2667370Z"
created: "2026-10-05T05:34:23.8772460Z"
slug: "ask-captain-auto-approve-off"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["captain-auto-approve-flags", "ask-thread-token-precedence", "open-o02-ask-chat-planning-residual"]
version: "2"
salience: "0.5"
---
Until 2.0.0 this was AskSettings.CaptainAutoApprove (default false; F-27, closing O-02 for Ask). 2.0.0 replaced it with permissions.turnDefaultPolicy (Refuse, ApproveInArmada (default), Bypass); the upgrade turns ask.captainAutoApprove: true into Bypass with a warning in the upgrade report (docs/UPGRADING.md). Ask thread turns and narrations launch the captain with auto-approve off regardless of the captain's own setting. For Claude Code that is `--permission-mode acceptEdits --allowedTools mcp__armada`: file edits allowed inside the turn's temporary working directory, Armada MCP tools allowed (Armada authorizes each call), shell and edits outside are refused in print mode rather than prompted, so a turn cannot hang. Other runtimes use their documented auto-approve-off flags (Codex --sandbox workspace-write, Gemini --approval-mode auto_edit, Mux --approval-policy deny, no --force for Cursor, no --auto for OpenCode). Leave the policy off Bypass unless every account that can use Ask is trusted with a shell on the Admiral host: Ask's proposal gate covers Armada MCP tools, not the CLI's own shell. The TUI and dashboard expose a per-thread auto-approve toggle (Ctrl+Y in the TUI) that asks first and shows a banner. Residual: acceptEdits still edits files in the temp dir (O-02); direct captain chat uses the captain's own setting. Planning sessions are gone since 2.0.0 (planning is a conversation turn).
