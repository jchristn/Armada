---
type: "Reference"
title: "Backlog refinement session (removed in 2.0.0): a conversation about an objective"
description: "Gone since 2.0.0. A conversation attached to a vessel or an objective does this work, as a turn of an employee."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:31:00.6912490Z"
slug: "term-refinement-session"
category: "cat_muusxrxu_YBcdiRddqNsX3iS6xvM"
links: ["term-objective-backlog-item", "term-planning-session", "arch-backlog-refinement-sessions"]
version: "2"
salience: "0.5"
---
Removed in 2.0.0 with its models, coordinator, routes, tools and events. Planning and refinement are turns of an ordinary conversation: attach the conversation to a vessel to plan a change (the turn reads the code in a reading dock), or to an objective to refine it, and let the employee dispatch or propose the work. Old sessions are turned into conversations by the upgrade.

Where to read: docs/EXECUTIVES.md, and docs/UPGRADING.md for what each removed name was replaced with. Code: src/Armada.Core/Services/Ask/ConversationService.cs, src/Armada.Server/Ask/AskTurnCoordinator.cs and ReadingDockService.cs.
