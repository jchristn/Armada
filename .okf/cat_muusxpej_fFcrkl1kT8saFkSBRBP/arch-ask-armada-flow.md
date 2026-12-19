---
type: "Project"
title: "Conversations: service, turn coordinator, authority, work tracking"
description: "ConversationService stores; AskTurnCoordinator runs one turn at a time per conversation; AuthorityService decides every tool call; what is not covered becomes a proposal; work is tracked on the conversation."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:42:12.2181730Z"
slug: "arch-ask-armada-flow"
category: "cat_muusxpej_fFcrkl1kT8saFkSBRBP"
links: ["term-ask-thread", "api-mcp-ask-gate", "rt-ask-thread-mcp-token", "arch-websocket-hub"]
version: "2"
salience: "0.5"
---
Storage: ConversationService (src/Armada.Core/Services/Ask). Turns: AskTurnCoordinator in src/Armada.Server/Ask builds the prompt (ExecutiveTurnBuilder), launches the captain with a run token of that turn, and streams conversation.*, turn.* and proposal.* events. TurnService and TurnStateMachine in Core own the turn rows and their states.

Every MCP call of a turn passes AskActionService, which asks AuthorityService. A read runs, an act inside the employee's authority runs and is recorded, and anything else becomes a proposal (ProposalDecisions answers it). Work a turn starts is linked by AskWorkLinker and reported as milestones. Management turns, consults and wakes use the same turn machinery (ManagementTurns, ConsultTurns, ExecutiveWaker).
