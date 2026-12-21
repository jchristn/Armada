---
type: "Reference"
title: "TUI decisions in Needs You (Ctrl+A), formerly the Approvals center"
description: "Since 2.0.0 the Approvals center is the Needs You screen: Ctrl+A opens it with only the decisions, f shows everything; single-key decisions make the same calls and confirmations as the dashboard."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:39:21.1021270Z"
slug: "tui-approvals-center"
category: "cat_muusy6u1_4Vvpt2hqa8Tq0ckAAxs"
links: ["tui-ask-armada", "tui-notifications", "tui-telemetry"]
version: "2"
salience: "0.5"
---
src/Armada.Tui/Services/ApprovalService.cs (ApprovalItem, ApprovalKindEnum) and src/Armada.Tui/Approvals feed the Needs You screen (/inbox, g i). Ctrl+A opens it with only the decisions, and the old address /approvals leads there too; f switches between decisions and everything. The screen has three groups: Waiting for your approval, Needs intervention, Good to know.

Keys on the selected row include a approve, d deny with an optional reason, A approve and allow from now on, z snooze until tomorrow, x the exact arguments; a mission review also takes c (conditionally approve) and m (more work required). docs/TUI.md has the whole table. The queue follows entity events and the inbox poll.
