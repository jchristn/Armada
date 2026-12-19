---
type: "Project"
title: "Captain routing: targets, employee priorities, ladders"
description: "MissionCaptainRouter picks the captain; CaptainTargetResolver turns a target into candidates. Order: mission, voyage, stage, employee priorities, the employee's default captain, general buckets."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:39:21.4151750Z"
slug: "arch-captain-routing-persona-tier"
category: "cat_muusxpej_fFcrkl1kT8saFkSBRBP"
links: ["term-captain-tier", "term-persona", "arch-mission-assignment"]
version: "2"
salience: "0.5"
---
A target names a captain, a login or a runtime, with an optional model, a strategy and strict. CaptainTargetResolver is the only place that applies precedence. An employee holds DefaultCaptainId, CaptainPriorities (ordered child rows), PriorityAvailability, PriorityExhaustion, SelectionStrategy and Ladder. Captains limit themselves with AllowedDuties. A failed stage tiers up along the ladder (the tier-up of 2.0.0 was called escalation before).

Read docs/CAPTAIN_ROUTING.md. Lowest usage is measured per login by its binding window.
