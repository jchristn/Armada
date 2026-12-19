---
type: "Reference"
title: "Armada.Client contract and coverage suites"
description: "Client.Contract.* exercise ArmadaClient methods live against E2EServerFixture; Client.Destructive uses a recording stub; Client.Coverage and Client.RouteSurface keep the dashboard client, ArmadaClient and api-surface-2.0.json in sync."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:29:04.4614260Z"
slug: "client-contract-suites"
category: "cat_muu7ydea_a8GD5UKmWdSKOT2i0ZM"
links: ["api-surface-generator-and-contract-test", "stub-agent-runtimes-in-tests", "tui-parity-generator-and-suite"]
version: "2"
salience: "0.5"
---
src/Test.Shared/Suites/Client: one Client.Contract.<Area> suite for each area (Config, Delivery, Work, Vessels, Employees, Executives, Vault and others; AskPlanning still names the suite for conversations and plans) calls the Armada.Client methods against the live in-process server, with StubCaptainRuntime where a captain must answer. Client.Destructive covers the calls that would end the server or its data against a recording stub handler. Client.Coverage fails when a client method has no test. Client.RouteSurface compares the routes the client calls with docs/api-surface-2.0.json. Docs.RouteCoverage adds that each route has a method in every SDK. Run with --suites Client. Add or update a contract case whenever you add a method.
