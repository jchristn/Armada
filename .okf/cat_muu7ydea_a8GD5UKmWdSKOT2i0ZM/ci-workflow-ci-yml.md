---
type: "Reference"
title: "CI workflow ci.yml: quick smoke on push; full.yml is the manual full run"
description: "Push/PR: Linux warning-free build, fast suites and chosen contract suites, a dashboard build, the TypeScript and Python clients, and the Kubernetes manifests. Everything else is manual (full.yml)."
timestamp: "2026-10-15T15:24:13.0408335Z"
created: "2026-10-05T05:28:06.3737650Z"
slug: "ci-workflow-ci-yml"
category: "cat_muu7ydea_a8GD5UKmWdSKOT2i0ZM"
links: ["ci-warnings-as-errors", "ci-workflow-install-verify", "ci-workflow-security", "db-parity-script"]
version: "2"
salience: "0.5"
---
Since 2026-10-15 the owner wants pushes to run only a quick smoke test and nothing on a schedule.

.github/workflows/ci.yml (push, pull_request, workflow_dispatch) has these jobs:
- smoke (ubuntu): a Release build with -warnaserror (NU1900-NU1904 excepted), then Test.Automated with --suites Models,Client,Metrics,Database,Runtimes, the runtime login suites, Services.KubernetesManifests, and a list of pipeline contract and routing suites;
- dashboard-build: npm ci and npm run build;
- typescript-client: typecheck, test and build;
- python-client: the generated files are current, mypy, ruff, pytest and the wheel;
- kubernetes-manifests.

.github/workflows/full.yml (workflow_dispatch only) is the full CI: every suite on three systems, the dashboard build and Vitest, the TUI parity manifest, the mobile app, and the compose files.

Run full.yml before a release (docs/RELEASING.md). Keep new suites that are slow, or that need Docker or a network, out of the smoke prefixes.
