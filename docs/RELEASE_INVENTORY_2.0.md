# What ships in 2.0.0

Every file in the repository belongs to one row. A row names the items of `archive/AGENTS_PLAN.md` that update it for 2.0.0,
or says why it needs no change. `scripts/common/release-inventory.py` generates this page from its own table:
change the table, not the page. With `--check` the script fails when a file has no row.

## Projects

| What | Where | Updated by, or why not |
|---|---|---|
| Admiral and its database, services and settings | `src/Armada.Core/`, `src/Armada.Server/` | AG-1.35, AG-11.10 |
| Runtime adapters | `src/Armada.Runtimes/` | AG-1.9, AG-2.1 |
| .NET client | `src/Armada.Client/` | AG-1.23, AG-2.36 |
| TypeScript client | `sdk/typescript/` | AG-1.23, AG-1.24, AG-2.36 |
| Python client | `sdk/python/` | AG-1.26 |
| Dashboard | `src/Armada.Dashboard/` | AG-1.24, AG-1.29, AG-2.39 |
| CLI | `src/Armada.Helm/` | AG-1.27, AG-2.9 |
| TUI | `src/Armada.Tui/` | AG-1.28, AG-2.38 |
| Store listing and store screenshots | `src/Armada.Mobile/` | AG-12.9, AG-14.2 |
| Mobile app | `src/Armada.Mobile/` | AG-1.30, AG-2.40, AG-14.1 |
| VS Code extension | `src/Armada.VSCode/` | AG-1.31, AG-2.41 |
| Harbor app | `src/Armada.Harbor/` | AG-1.32, AG-2.42 |
| Proxy | `src/Armada.Proxy/` | AG-1.32, AG-4.17 |
| Onboarding service and portal | `src/Armada.Onboarding/` | AG-1.32, AG-2.42 |
| Publisher and the installer definition | `publisher.json`, `src/Armada.Publisher/` | AG-12.9 |
| Performance seed, load generator and benchmark | `src/Armada.Benchmark/`, `src/Armada.LoadGenerator/`, `src/Armada.PerfSeed/` | AG-11.7 |
| Demo seed | `src/Armada.DemoSeed/` | AG-10.7, AG-14.3 |
| Reliability gate | `src/Armada.Gate/` | AG-1.38 |
| Tests | `src/Test.Automated/`, `src/Test.Nunit/`, `src/Test.Shared/`, `src/Test.Smoke/` and 1 more | AG-1.35, AG-11.10 |
| Solution and shared build properties | `src/Armada.sln`, `src/Directory.Build.props` | AG-0.3 |

## Root documents

| What | Where | Updated by, or why not |
|---|---|---|
| README and Docker Hub page, getting started, fast track | `DOCKERHUB_README.md`, `FAST_TRACK_SETUP.md`, `GETTING_STARTED.md`, `README.md` | AG-12.4 |
| Changelog | `CHANGELOG.md` | AG-12.10 |
| Security policy | `SECURITY.md` | AG-2.9, AG-12.9 |
| Building installers | `BUILDING_INSTALLERS.md` | AG-12.9 |
| Instructions for coding agents | `AGENTS.md`, `CLAUDE.md` | AG-12.11 |
| License | `LICENSE.md` | No change. The license does not change. |
| Plans | `RELIABILITY_SIMPLICITY_PLAN.md`, `RESTART_DURABILITY_PLAN.md` | No change. Working documents. They plan work after 2.0.0 and do not ship. |
| Archived plans and reviews | `archive/AGENTS_PLAN.md`, `archive/ARMADA.md`, `archive/CAPTAIN_MAP.md`, `archive/CAPTAIN_USAGE_PLAN.md` and 52 more | No change. History: a record of work already done. It keeps the words of its time. |

## API artifacts

| What | Where | Updated by, or why not |
|---|---|---|
| Postman collections, mocks and simulations | `Armada.postman_collection.json`, `postman/README.md`, `postman/mocks/`, `postman/simulations/` | AG-1.23, AG-2.36 |
| The frozen 1.x surface | `docs/API_SURFACE_1.0.md`, `docs/api-surface-1.0.json` | No change. Frozen at 1.8.0 on purpose. The removal list is checked against it. |
| The 2.0 surface | `docs/API_SURFACE_2.0.md`, `docs/api-surface-2.0.json` | AG-12.3 |
| API references, with the error codes and the CLI reference | `docs/A2A_API.md`, `docs/CLI_REFERENCE.md`, `docs/ERRORS.md`, `docs/MCP_API.md` and 3 more | AG-12.3 |
| Black box record schema | `docs/BLACKBOX_SCHEMA.md`, `docs/blackbox-record.schema.json` | AG-1.9, AG-12.2 |

## Docs

| What | Where | Updated by, or why not |
|---|---|---|
| Employee and duty pages | `docs/DUTIES.md`, `docs/EMPLOYEES.md`, `docs/EMPLOYEES_GUIDE.md` | AG-1.34 |
| The organization on one page, the glossary, and the page for people who know Garrison | `docs/GARRISON_PARITY.md`, `docs/GLOSSARY.md`, `docs/ORGANIZATIONS.md` | AG-12.1, AG-12.6 |
| Findings and feedback | `docs/FEEDBACK.md` | AG-7.30 |
| Budgets | `docs/BUDGETS.md` | AG-7.30 |
| Executives, authority, freezes, guards and lineages | `docs/AUTHORITY.md`, `docs/EXECUTIVES.md`, `docs/FREEZES.md`, `docs/GUARDS.md` and 1 more | AG-2.44 |
| The vault: secrets, reveals and the outbound address policy | `docs/VAULT.md` | AG-4.33 |
| Publishing: registries, the release pipeline, dependent updates and outward posts | `docs/PUBLISHING.md`, `docs/REGISTRIES.md` | AG-8.35 |
| Workspaces and artifacts | `docs/ARTIFACTS.md`, `docs/WORKSPACES.md` | AG-6.30 |
| Tool servers: registration, grants and what a run is given | `docs/TOOL_SERVERS.md` | AG-6.10 |
| Employee memory, lessons and session continuity | `docs/EMPLOYEE_MEMORY.md` | AG-5.29 |
| Desks, reports, briefs and notifications | `docs/NOTIFICATIONS.md`, `docs/REPORTS_AND_BRIEFS.md` | AG-5.29 |
| The organization: assigning work and agent tasks, the directory, Agent Cards and skills | `docs/AGENT_CARDS.md`, `docs/AGENT_TASKS.md`, `docs/CONSULTS_AND_MESSAGES.md`, `docs/DIRECTORY.md` and 1 more | AG-3.29 |
| Escalations, disputes and waiting work | `docs/ESCALATIONS.md` | AG-7.19 |
| The organization: manifests, their schema and an example | `docs/ORG_MANIFESTS.md`, `docs/schemas/`, `examples/organizations/` | AG-3.12 |
| The organization: retunes, locks, trials and shadow runs | `docs/RETUNING.md` | AG-3.6, AG-3.7 |
| Work breakdown: slices, envelopes and the fit check | `docs/WORK_BREAKDOWN.md` | AG-6.30 |
| The organization: hiring and employee templates, with the 31 role templates | `docs/HIRING.md`, `examples/employee-templates/` | AG-3.1, AG-3.2 |
| Peers, remote employees and employees as MCP tools | `docs/PEERS.md`, `docs/REMOTE_EMPLOYEES.md` | AG-4.12, AG-4.13, AG-4.14, AG-4.15, AG-4.33 |
| New repositories | `docs/NEW_REPOSITORIES.md` | AG-6.16 |
| Standing orders and wakes | `docs/STANDING_ORDERS.md` | AG-5.29 |
| Chat: Slack and Microsoft Teams, and when to use A2A, MCP or chat | `docs/A2A_MCP_AND_CHAT.md`, `docs/CHAT.md`, `docs/CHAT_REAL_WORKSPACE_CHECK.md`, `docs/SETUP_SLACK.md` and 1 more | AG-16.1, AG-16.2, AG-16.14, AG-16.19 |
| Triggers | `docs/TRIGGERS.md` | AG-5.29 |
| Harness guides | `docs/ANTIGRAVITY_HARNESS.md`, `docs/CLAUDE_CODE_HARNESS.md`, `docs/CODEX_HARNESS.md`, `docs/CURSOR_HARNESS.md` and 12 more | AG-2.9, AG-12.7 |
| Stubs at the old paths of the harness guides, which outside links still use | `docs/ANTIGRAVITY_AS_ORCHESTRATOR.md`, `docs/CLAUDE_CODE_AS_ORCHESTRATOR.md`, `docs/CODEX_AS_ORCHESTRATOR.md`, `docs/CURSOR_AS_ORCHESTRATOR.md` and 4 more | AG-12.7 |
| What is new, upgrading and compatibility | `docs/COMPATIBILITY.md`, `docs/REMOVED_IN_2.0.md`, `docs/SDKS.md`, `docs/UPGRADING.md` and 1 more | AG-12.5 |
| Routing, pipelines, recovery and captains | `docs/CAPTAINS.md`, `docs/CAPTAIN_ROUTING.md`, `docs/MODEL_HETEROGENEITY.md`, `docs/OPEN_MODELS.md` and 2 more | AG-2.1, AG-6.30, AG-7.30 |
| Releases and delivery | `docs/DELIVERY_OPERATIONS.md`, `docs/RELEASING.md` | AG-8.35 |
| Harbor, its protocol and runtime logins | `docs/HARBOR.md`, `docs/HARBOR_PROTOCOL.md`, `docs/RUNTIME_LOGINS.md` | AG-1.32, AG-8.35 |
| Operations, telemetry, usage and security review | `docs/ALERTS.md`, `docs/INSIGHTS.md`, `docs/OPERATIONS.md`, `docs/SECURITY_REVIEW.md` and 2 more | AG-9.25, AG-11.1 |
| Navigation and localization | `docs/DASHBOARD_NAVIGATION.md`, `docs/LOCALIZATION.md` | AG-1.29, AG-2.29 |
| How text from outside is marked | `docs/CONTAINMENT.md`, `docs/UNTRUSTED_CONTENT.md` | AG-2.28 |
| Demo Admiral | `docs/DEMO_ADMIRAL.md` | AG-14.3 |
| Deployment shapes | `docs/DOCKER.md`, `docs/KUBERNETES.md`, `docs/RUN_ON_STARTUP.md`, `docs/SERVER_REBUILD.md` | AG-12.8 |
| Tunnel operation | `docs/TUNNEL_OPERATIONS.md` | AG-4.33 |
| Hosted mode and its contract | `docs/HOSTED_MODE.md`, `docs/HOSTED_PLATFORM_CONTRACT.md` | AG-12.2 |
| Pages that still use a removed word | `docs/BACKLOG.md`, `docs/BLACKBOX.md`, `docs/CAPTAIN_ACTIVE.md`, `docs/CODEHUB_CAPABILITIES.md` and 14 more | AG-12.2 |
| Pages whose subject does not change | `docs/MERGING.md`, `docs/ONBOARDING.md`, `docs/REMOTE_MGMT.md`, `docs/SYNTHETIC_ACTIVITY.md` and 2 more | No change. Nothing in them is renamed or removed. |
| Migration guides of earlier releases | `docs/SDK_MIGRATION_1.5.md`, `docs/SDK_MIGRATION_1.6.md` | No change. History: a record of work already done. It keeps the words of its time. |
| Migration guide of this release | `docs/SDK_MIGRATION_2.0.md` | AG-1.23 |
| Results and validation records | `docs/HYBRID_DEVELOPMENT_RESULTS.md`, `docs/SIMULATED_USER_TESTING_RESULTS_1.0.md`, `docs/captain-usage-plan/`, `docs/concurrency/` and 3 more | No change. History: a record of work already done. It keeps the words of its time. |
| Walkthroughs, one for each reference organization | `docs/walkthroughs/` | AG-10.7 |
| The tour of 2.0 for a reviewer | `docs/REVIEW_2.0.md` | AG-10.7 |
| TUI screens shown in the docs | `docs/tui-screens/` | AG-12.9 |
| Readiness of 2.0.0 | `docs/READINESS_2.0.md` | AG-11.12 |
| This inventory | `docs/RELEASE_INVENTORY_2.0.md` | No change. Generated. |

## Deployment

| What | Where | Updated by, or why not |
|---|---|---|
| Grafana dashboards, Prometheus and the collector | `assets/grafana/`, `docker/armada/` | AG-1.33, AG-2.43, AG-9.25 |
| Docker Compose, Kubernetes, k3s and minikube | `docker/armada/`, `docker/demo/`, `docker/proxy/`, `docker/update.bat` and 35 more | AG-12.8 |
| Docker build context | `.dockerignore` | No change. The projects it leaves out do not change. |
| Factory reset and its settings | `factory/README.md`, `factory/reset.bat`, `factory/reset.sh`, `factory/settings.json` | AG-12.9 |
| Migration scripts up to 0.9.0 | `migrations/migrate_add_agent_output.bat`, `migrations/migrate_add_agent_output.sh`, `migrations/migrate_add_captain_system_instructions.bat`, `migrations/migrate_add_captain_system_instructions.sh` and 24 more | No change. History: a record of work already done. It keeps the words of its time. |

## Scripts and workflows

| What | Where | Updated by, or why not |
|---|---|---|
| Prompt and employee evaluation scripts | `scripts/common/` | AG-1.9 |
| Generators of the parity manifests | `scripts/dashboard/`, `scripts/mobile/`, `scripts/tui/`, `scripts/vscode/` | AG-1.28, AG-1.30, AG-1.31 |
| MCP install and removal | `scripts/common/`, `scripts/linux/`, `scripts/macos/`, `scripts/windows/` and 2 more | AG-2.9 |
| Upgrade test | `scripts/common/`, `scripts/linux/`, `scripts/macos/`, `scripts/windows/` and 2 more | AG-1.35, AG-11.8 |
| Build, install, run and test scripts | `build-admiral.bat`, `build-admiral.sh`, `build-all.bat`, `build-all.sh` and 18 more | AG-11.10 |
| Continuous integration | `.github/workflows/` | AG-11.10 |
| Benchmarks, chaos runs and the gate's configuration | `benchmarks/.gitignore`, `benchmarks/README.md`, `benchmarks/chaos/`, `benchmarks/config/` and 10 more | AG-11.7, AG-12.9 |
| Benchmark results of earlier releases | `benchmarks/RESULTS.md`, `benchmarks/VERIFICATION_1.5.0.md`, `benchmarks/baselines/`, `benchmarks/e2e/` | No change. History: a record of work already done. It keeps the words of its time. |
| Model battery packs | `battery/README.md`, `battery/csharp/`, `battery/go/`, `battery/java/` and 6 more | AG-1.9 |

## Pictures

| What | Where | Updated by, or why not |
|---|---|---|
| Logos | `assets/logo-black.png`, `assets/logo-dark-grey.png`, `assets/logo-light-grey.png`, `assets/logo-mono-dark.png` and 5 more | No change. The brand does not change. |
| Screenshots of the clients and both stores | `assets/app-store-badge.svg`, `assets/screenshot-dashboard-1-dark.png`, `assets/screenshot-dashboard-1.png`, `assets/screenshot-dashboard-10-dark.png` and 31 more | AG-12.9 |

## Repository files

| What | Where | Updated by, or why not |
|---|---|---|
| Cursor's Armada entry | `.cursor/mcp.json` | AG-2.9, AG-12.9 |
| Project notes that coding agents read | `.okf/cat_muu7y9f6_SYwPB7wfyNa3IXL4RhM/`, `.okf/cat_muu7ydea_a8GD5UKmWdSKOT2i0ZM/`, `.okf/cat_muusxpej_fFcrkl1kT8saFkSBRBP/`, `.okf/cat_muusxrxu_YBcdiRddqNsX3iS6xvM/` and 12 more | AG-12.9 |
| Git settings | `.gitattributes`, `.gitignore` | No change. They do not depend on the release. |

## Built, not tracked

| Where | What | Updated by |
|---|---|---|
| `installers/` | Installers of each release | AG-12.9 |
| `vsix/` | The packaged VS Code extension | AG-12.9 |
| The PyPI package of `sdk/python` | New in 2.0.0 | AG-1.26, AG-15.3 |
| The npm package of `sdk/typescript` | New in 2.0.0 | AG-1.24, AG-15.3 |
