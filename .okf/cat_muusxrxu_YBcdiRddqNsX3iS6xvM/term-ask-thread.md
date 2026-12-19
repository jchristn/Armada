---
type: "Reference"
title: "Conversation, message, proposal, tracked work (ath_, amg_, aap_, atw_)"
description: "Since 2.0.0 an Ask thread is a Conversation with an employee. Ids keep their 1.x prefixes: ath_, amg_, atc_, aap_, atw_. A turn (trn_) is one run of the employee."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:31:08.2328770Z"
slug: "term-ask-thread"
category: "cat_muusxrxu_YBcdiRddqNsX3iS6xvM"
links: ["arch-ask-armada-flow", "api-mcp-ask-gate"]
version: "2"
salience: "0.5"
---
Conversation (ath_) holds ConversationMessage rows (amg_), tool calls (atc_), proposals (aap_) and tracked work (atw_). The prefixes did not change, so a link from 1.x still works. A conversation belongs to the person who started it and may be attached to a vessel or an objective. Each answer is a Turn (trn_), a stored row with states.

A proposal is now raised only for an act outside the employee's authority, and is answered by the executive's owner, the approvers of its office, tenant admins, or the person whose request raised it. Read docs/EXECUTIVES.md and docs/AUTHORITY.md.
