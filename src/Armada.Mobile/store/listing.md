# Armada store listing copy

Copy for App Store Connect and Google Play. Keep it in step with what the app does; no pricing, no links to pay.
Support contact: the support address from the private store notes (`store-private.local.md`), not committed.

## Name and subtitle

- **Name:** Armada
- **App Store subtitle (30 characters max):** AI coding agents on the go
- **Play short description (80 characters max):** Watch and steer your self-hosted fleet of AI coding agents from your phone.

## Description

Armada runs a fleet of AI coding agents against your repositories: you describe the work, Armada plans it, assigns
it to captains, reviews the result, and lands the change. This app connects to the Armada Admiral you run on your
own machine or server and puts that fleet in your pocket.

- See every voyage and mission as it runs, with its pipeline stages, logs, diffs, and test results.
- Approve or deny work that needs you, from the app or straight from a notification.
- Follow mixed pipelines that combine open models such as Qwen with frontier models such as Claude Opus and GPT,
  including every attempt, repair, and escalation a mission went through.
- Compare model profiles by their recorded results, and see which models suit which roles.
- Ask Armada questions about your fleet in plain language.
- Dispatch new missions and voyages, and manage fleets, vessels, captains, and personas.
- Lock the app with Face ID or your fingerprint, and save the server password securely on the device.

Armada is open source and self-hosted. The app needs an Armada Admiral (version 1.5.0 or later) that you can reach
from your phone; see armadago.ai to set one up. Your data stays on your server.

## Keywords (App Store, 100 characters max)

ai,coding,agents,developer,llm,devops,automation,orchestration,git,pipeline,mcp,selfhosted,worktree

## Category

- App Store: Developer Tools
- Google Play: Tools

## What's new in 1.5.0

Reliable mixed pipelines: open and frontier models in the same voyage, mission attempt history with repairs and
escalations, model profile scorecards, and new push notifications when a mission escalates or recovery runs out.

## Review notes

See [../APP_STORE_SUBMISSION.md](../APP_STORE_SUBMISSION.md) for the suggested review note. In short: sign-up happens
on the Armada web portal (the sign-in screen's "Create an account" opens it in the browser), account deletion is
reachable in the app under More > Delete account (it opens the portal's Data page), and the app has no in-app
purchases. Reviewers use the demo Admiral from `docs/DEMO_ADMIRAL.md`; its address and the reviewer account are
entered in the consoles from `store-private.local.md`.
