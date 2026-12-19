---
type: "Project"
title: "Armada.Client: typed .NET SDK, one sub-client for each area"
description: "ArmadaClient has one sub-client per area (client.Missions.GetAsync(id)), raises ArmadaApiException on errors, asks for elevation where an act needs the person, and has ArmadaSocket for /ws; used by the TUI and the gate."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:44:01.1598360Z"
slug: "arch-armada-client-sdk"
category: "cat_muusxpej_fFcrkl1kT8saFkSBRBP"
links: ["arch-helm-cli-client", "decision-tui-plan-d1-d5", "arch-solution-projects"]
version: "2"
salience: "0.5"
---
src/Armada.Client: ArmadaClient.cs holds the sub-clients (<Area>Client.cs: Missions, Voyages, Vessels, Captains, Employees, Executives, Conversations, Releases, Credentials, Secrets and others), with ArmadaClientOptions, ArmadaRequestOptions, ArmadaPaging/PageWindow, ArmadaJson (PascalCase on the wire), ArmadaApiException, ArmadaElevationRequiredException, ArmadaContractMismatchException, Models/* (types that are not in Core) and Socket/* (ArmadaSocket and the typed events).

It takes a token or a sign-in; the API key of 1.x is gone. Thread-safe for concurrent requests; SetToken may be called any time. Client.RouteSurface and Docs.RouteCoverage fail when a route has no method. Moving from 1.x: docs/SDK_MIGRATION_2.0.md; first steps: docs/SDKS.md.
