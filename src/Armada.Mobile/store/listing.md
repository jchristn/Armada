# Armada store listing copy

Copy for App Store Connect and Google Play. Keep it in step with what the app does; no pricing, no links to pay.
Support contact: the support address from the private store notes (`store-private.local.md`), not committed.

## Name and subtitle

- **Name:** Armada AI (as set in App Store Connect and Google Play; the legal pages on armadago.ai say "Armada")
- **App Store subtitle (30 characters max):** AI coding agents on the go
- **Play short description (80 characters max):** Watch and steer your self-hosted fleet of AI coding agents from your phone.

## Description

Armada runs a fleet of AI coding agents against your repositories: you describe the work, Armada plans it, assigns
it to captains, reviews the result, and lands the change. This app connects to the Armada Admiral you run on your
own machine or server and puts that fleet in your pocket.

- See every voyage and mission as it runs, with its pipeline stages, logs, diffs, and test results.
- Approve or deny work that needs you, from the app or straight from a notification.
- Follow mixed pipelines that combine open models such as Qwen with frontier models such as Claude Opus and GPT,
  including every attempt, repair, and tier-up a mission went through.
- Compare model profiles by their recorded results, and see which models suit which roles.
- Talk with an executive in plain language: ask about your fleet, or have it plan and hand out the work.
- Dispatch new missions and voyages, and manage fleets, vessels, captains, and employees.
- See the organization: who reports to whom, what each employee does, and every revision of its definition.
- Answer what an employee asks before it acts, and freeze an employee, a team or everything from your phone.
- Lock the app with Face ID or your fingerprint, and save the server password securely on the device.

Armada is open source and self-hosted. The app connects to your own Armada Admiral (version 2.0.0 or later) that you
can reach from your phone; see armadago.ai to set one up. Your data stays on your server.

## Keywords (App Store, 100 characters max)

ai,coding,agents,developer,llm,devops,automation,orchestration,git,pipeline,mcp,selfhosted,worktree

## Category

- App Store: Developer Tools
- Google Play: Tools

## What's new in 2.1.0

The same text goes in the App Store version's What's New, TestFlight's What to Test, and the Google Play release notes
(500 characters max; this is under 500).

Keep your conversations in folders. Make a folder for a topic, put folders inside folders, and move conversations between
them. Tap Organize to drag them into place, or use Move to Folder. Your folders are private, and the same on your phone, in
the browser and in the terminal. Needs Armada 2.1.0 on your server; everything else works with 2.0.0.

New languages: Portuguese (Brazil), Russian, Malay, Hindi and Arabic.

## What's new in 2.0.0

The same text goes in the App Store version's What's New (not shown on a first release), TestFlight's What to Test, and
the Google Play release notes (500 characters max; this is under 500).

Your agents are now an organization. Talk with an executive, see who reports to whom, and read what each employee does
and how it changed. Approve requests, with your face or fingerprint where it matters. Freeze an employee, a team or
everything. Follow each mission step by step in the new Flow tab, and reach every screen from the new Menu. Read
reports and briefs, and manage standing orders. Needs Armada 2.0.0 on your server.

## Review notes

See [../APP_STORE_SUBMISSION.md](../APP_STORE_SUBMISSION.md) for the review note. In short: it's your own server. The
app connects only to an Admiral the user runs, it does not create accounts (each server's administrator manages its
users), and it has no purchases. Reviewers use the demo Admiral from `docs/DEMO_ADMIRAL.md`; its address and the
reviewer account are entered in the consoles from `store-private.local.md`.
