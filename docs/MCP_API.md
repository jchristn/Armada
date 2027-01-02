# Armada MCP API Reference

### v1.3.0 configurable captain selection

`authorize_captain_selection_recovery` uses the same audited administrator service as REST. Arguments are `missionId` and `recovery: { expectedRevision, allowFallback, reserveException, reason }`; property names use camelCase. The mission must still be Pending. Permissions default false, hard gates remain enforced, and stale revisions require a refresh. Use `get_captain_selection` to obtain the current authorization/revision.

`get_usage_selection_settings` and `update_usage_selection_settings` expose the same live policy coordinator as REST and require global administrator access. Update arguments are `settings` (complete group) and optional `expectedRevision`. `get_captain_selection`, `get_captain_selection_history`, `get_captain_selection_decision` and `preview_captain_selection` use shared tenant/owner/mission-token scope. The default is Observe/FirstAvailable; the other strategies are MostRemainingAllowance (shown as Lowest usage) and MostUsedAllowance (shown as Drain one login first). Enforce is available as an explicit opt-in. `enumerate` also supports `captain_selection_decision` (requires `missionId`, optional `status=Admitted|Waiting`, UTC date range) and `captain_selection_candidate` (requires `decisionId`, optional global-admin-only `tenantId`); authorization precedes counts and paging. See the [current enforcement guide](usage-selection/ENFORCEMENT_AND_MISSION_INSPECTION.md) and [contracts, scope and examples](usage-selection/LIVE_CONFIGURATION_AND_OBSERVE.md).


### v1.3.0 concurrency schema boundary

Migrations 119 to 121 complete the storage transition. Captain responses contain `MaxConcurrency`, `ActiveMissionCount`, `ActiveMissionIds` and `CurrentSessionId`; `CurrentMissionId` and `CurrentDockId` are removed. Read each mission for its `DockId`, `ProcessId`, heartbeat and recovery attempts. Captain `ProcessId` is reserved for exclusive sessions. Vessel requests use `MaxParallelVoyages` and `MaxParallelMissionsPerVoyage`; `AllowConcurrentMissions` is removed. Helm rejects `--allow-concurrent` with replacement options.

Mission metadata adds `RescueOfMissionId`, `BranchStrategy`, `BaseBranchName`, `ReadyUtc`, `AssignedUtc`, `Depth`, `OwnedPathsJson` and `ReadsPathsJson`. Rescue links migrate out of `ParentMissionId`; deleting the original clears the rescue link. Assignment time is recorded atomically with the slot claim. A live agent's `Testing` marker is progress information; execution remains `InProgress` so capacity and exit ownership are retained. Migration 121 normalizes live legacy Testing jobs and preserves their process handles.

This is an owner-approved compatibility exception for v1.3.0; see [compatibility](COMPATIBILITY.md#history) and [upgrade guidance](UPGRADING.md#v120-to-v130). Back up before upgrading and restore that backup before running an older release.


## v1.3.0: parallelization and concurrency

Captain create/update accepts `MaxConcurrency` (JSON `maxConcurrency`), clamped to 1..`Concurrency.MaxCaptainConcurrency` (hard ceiling 256). Creation defaults to 1 for CLI runtimes and 4 for ApiEndpoint/Mux, or configured server defaults. Updates that omit it preserve the current value. Lowering it does not stop running work. REST, MCP and WebSocket return server-owned `ActiveMissionCount`, `ActiveMissionIds` and `CurrentSessionId`; client writes cannot replace these ownership fields. Analysis is exclusive, and a quarantined captain accepts no new missions while existing work continues. The singular `CurrentMissionId` and `CurrentDockId` fields were removed in migration 121; use active mission IDs to find each mission's dock and process. Admission serializes vessel checks separately from shared capacity claims, with bounded lock waits. A lock timeout leaves the mission Pending for retry; no new endpoint or request field is needed. Equivalent captains with fewer occupied slots are preferred after explicit/employee/tier routing. See [testing](CONCURRENCY_TESTING.md).

**Version:** 2.1.0
**Default URL:** `http://localhost:7891/mcp`
**Protocol:** [Model Context Protocol](https://modelcontextprotocol.io/) (MCP), Streamable HTTP transport
**Server Library:** Voltaic (McpHttpServer)
**Server Name:** `Armada`

## Remote Control Note

Neither the remote-control tunnel nor `Armada.Proxy` carries MCP traffic. Connect an MCP client to the MCP port of the Admiral
itself; see [REMOTE_SERVER.md](REMOTE_SERVER.md).

---

## Table of Contents

- [Overview](#overview)
- [Connection](#connection)
  - [HTTP Transport](#http-transport)
  - [Stdio Transport](#stdio-transport)
  - [Port Configuration](#port-configuration)
- [Authentication](#authentication)
  - [MCP Authentication Scope](#mcp-authentication-scope)
  - [Calls of a Mission](#calls-of-a-mission)
  - [Conversation Turn Calls](#conversation-turn-calls)
- [Tools](#tools)
  - **Status**
    - [status](#status)
    - [token_usage_summary](#token_usage_summary)
    - [papercut_summary](#papercut_summary)
    - [stop_server](#stop_server)
  - **Enumeration**
    - [enumerate](#enumerate)
  - [Captain Selection](#captain-selection)
  - [Runtime Logins](#runtime-logins)
  - [Memory](#memory)
  - [Triggers](#triggers)
  - [Freezes and Lineages](#freezes-and-lineages)
  - [Hiring](#hiring)
  - [Publishing](#publishing)
  - [Tool Servers](#tool-servers)
  - **Fleets**
    - [get_fleet](#get_fleet)
    - [create_fleet](#create_fleet)
    - [update_fleet](#update_fleet)
    - [delete_fleet](#delete_fleet)
    - [delete_fleets](#delete_fleets)
  - **Vessels**
    - [get_vessel](#get_vessel)
    - [add_vessel](#add_vessel)
    - [scaffold_vessel](#scaffold_vessel)
    - [preview_vessel_scaffold](#preview_vessel_scaffold)
    - [update_vessel](#update_vessel)
    - [update_vessel_context](#update_vessel_context)
    - [delete_vessel](#delete_vessel)
    - [delete_vessels](#delete_vessels)
  - **Vessel Import**
    - [discover_vessels](#discover_vessels)
    - [import_vessels](#import_vessels)
    - [categorize_vessel_import](#categorize_vessel_import)
    - [apply_fleet_recommendations](#apply_fleet_recommendations)
  - **Vessel Health**
    - [vessel_health](#vessel_health)
    - [evaluate_vessel_health](#evaluate_vessel_health)
    - [set_vessel_health_override](#set_vessel_health_override)
  - **Voyages**
    - [dispatch](#dispatch)
    - [voyage_status](#voyage_status)
    - [list_voyage_progress](#list_voyage_progress)
    - [get_voyage_blockers](#get_voyage_blockers)
    - [cancel_voyage](#cancel_voyage)
    - [purge_voyage](#purge_voyage)
    - [delete_voyages](#delete_voyages)
  - **Missions**
    - [mission_status](#mission_status)
    - [evaluate_autoland](#evaluate_autoland)
    - [create_mission](#create_mission)
    - [update_mission](#update_mission)
    - [cancel_mission](#cancel_mission)
    - [restart_mission](#restart_mission)
    - [retry_landing](#retry_landing)
    - [purge_mission](#purge_mission)
    - [delete_missions](#delete_missions)
    - [approve_mission_review](#approve_mission_review)
    - [deny_mission_review](#deny_mission_review)
    - [transition_mission_status](#transition_mission_status)
    - [get_mission_diff](#get_mission_diff)
    - [get_mission_log](#get_mission_log)
  - **Captains**
    - [get_captain](#get_captain)
    - [create_captain](#create_captain)
    - [update_captain](#update_captain)
    - [stop_captain](#stop_captain)
    - [release_captain](#release_captain)
    - [delete_captain](#delete_captain)
    - [delete_captains](#delete_captains)
    - [get_captain_log](#get_captain_log)
  - **Findings**
    - [file_finding](#file_finding)
    - [dispose_finding](#dispose_finding)
    - [verify_finding](#verify_finding)
    - [armada_amend_plan](#armada_amend_plan)
  - **Events**
    - [delete_event](#delete_event)
    - [delete_events](#delete_events)
  - **Docks**
    - [get_dock](#get_dock)
    - [delete_dock](#delete_dock)
    - [purge_dock](#purge_dock)
    - [repair_dock](#repair_dock)
    - [unstick_dock](#unstick_dock)
    - [delete_docks](#delete_docks)
  - **Playbooks**
    - [get_playbook](#get_playbook)
    - [create_playbook](#create_playbook)
    - [update_playbook](#update_playbook)
    - [delete_playbook](#delete_playbook)
  - **Workflow Profiles**
    - [get_workflow_profile](#get_workflow_profile)
    - [create_workflow_profile](#create_workflow_profile)
    - [update_workflow_profile](#update_workflow_profile)
    - [delete_workflow_profile](#delete_workflow_profile)
    - [delete_workflow_profiles](#delete_workflow_profiles)
    - [validate_workflow_profile](#validate_workflow_profile)
    - [resolve_workflow_profile](#resolve_workflow_profile)
    - [preview_workflow_profile](#preview_workflow_profile)
  - **Fleet Actions**
    - [create_fleet_action](#create_fleet_action)
    - [update_fleet_action](#update_fleet_action)
    - [delete_fleet_action](#delete_fleet_action)
    - [run_fleet_action](#run_fleet_action)
    - [fleet_action_run_status](#fleet_action_run_status)
    - [cancel_fleet_action_run](#cancel_fleet_action_run)
  - **CLI Permissions**
    - [cli_permission_prompt](#cli_permission_prompt)
    - [get_cli_permission_request](#get_cli_permission_request)
    - [decide_cli_permission_request](#decide_cli_permission_request)
    - [create_cli_permission_rule](#create_cli_permission_rule)
    - [update_cli_permission_rule](#update_cli_permission_rule)
    - [delete_cli_permission_rule](#delete_cli_permission_rule)
    - [set_captain_cli_permission_policy](#set_captain_cli_permission_policy)
    - [set_employee_cli_permission_policy](#set_employee_cli_permission_policy)
  - **Stage Outcomes**
    - [list_stage_outcomes](#list_stage_outcomes)
    - [get_stage_outcome](#get_stage_outcome)
    - [classify_stage_outcome](#classify_stage_outcome)
    - [reclassify_stage_outcomes](#reclassify_stage_outcomes)
    - [draft_failure_cause_rule](#draft_failure_cause_rule)
    - [list_failure_cause_rules](#list_failure_cause_rules)
    - [get_failure_cause_rule](#get_failure_cause_rule)
    - [create_failure_cause_rule](#create_failure_cause_rule)
    - [update_failure_cause_rule](#update_failure_cause_rule)
    - [delete_failure_cause_rule](#delete_failure_cause_rule)
  - **Handoff Artifacts**
    - [get_handoff_artifact](#get_handoff_artifact)
    - [list_handoff_artifacts](#list_handoff_artifacts)
  - **Stage Submissions**
    - [armada_submit_plan](#armada_submit_plan)
    - [armada_submit_verdict](#armada_submit_verdict)
    - [armada_submit_result](#armada_submit_result)
    - [get_mission_submissions](#get_mission_submissions)
  - **Evaluate**
    - [evaluate_captain](#evaluate_captain)
    - [get_model_probe_run](#get_model_probe_run)
    - [list_model_probe_runs](#list_model_probe_runs)
    - [cancel_model_probe_run](#cancel_model_probe_run)
  - **Model Profiles**
    - [get_model_profile](#get_model_profile)
    - [list_model_profiles](#list_model_profiles)
    - [get_model_scorecard](#get_model_scorecard)
    - [update_model_profile](#update_model_profile)
  - **Model Alerts**
    - [list_model_alerts](#list_model_alerts)
    - [get_model_alert](#get_model_alert)
    - [evaluate_model_alerts](#evaluate_model_alerts)
    - [get_model_alert_thresholds](#get_model_alert_thresholds)
    - [update_model_alert_thresholds](#update_model_alert_thresholds)
    - [apply_model_alert_action](#apply_model_alert_action)
    - [ignore_model_alert](#ignore_model_alert)
  - **Fixture Battery**
    - [list_battery_packs](#list_battery_packs)
    - [run_battery](#run_battery)
    - [run_reviewer_battery](#run_reviewer_battery)
    - [get_battery_run](#get_battery_run)
    - [list_battery_results](#list_battery_results)
    - [list_battery_runs](#list_battery_runs)
    - [cancel_battery_run](#cancel_battery_run)
  - **Reliability**
    - [get_mission_attempts](#get_mission_attempts)
    - [get_reliability_summary](#get_reliability_summary)
    - [list_gate_reports](#list_gate_reports)
    - [get_gate_report](#get_gate_report)
  - **Black Box**
    - [get_blackbox](#get_blackbox)
    - [read_blackbox_section](#read_blackbox_section)
    - [list_blackbox_objects](#list_blackbox_objects)
    - [read_blackbox_object](#read_blackbox_object)
    - [list_blackbox_entries](#list_blackbox_entries)
    - [search_blackbox](#search_blackbox)
    - [list_blackbox_notes](#list_blackbox_notes)
    - [get_blackbox_bundle](#get_blackbox_bundle)
    - [list_blackbox_hotspots](#list_blackbox_hotspots)
    - [list_blackbox_fingerprints](#list_blackbox_fingerprints)
    - [list_blackbox_resilience_gaps](#list_blackbox_resilience_gaps)
    - [get_blackbox_fingerprint_trend](#get_blackbox_fingerprint_trend)
    - [get_blackbox_retention](#get_blackbox_retention)
    - [get_blackbox_storage](#get_blackbox_storage)
    - [annotate_blackbox](#annotate_blackbox)
    - [resolve_blackbox](#resolve_blackbox)
    - [run_blackbox_recovery](#run_blackbox_recovery)
    - [apply_blackbox_recommendation](#apply_blackbox_recommendation)
    - [pin_blackbox](#pin_blackbox)
    - [delete_blackbox_entries](#delete_blackbox_entries)
    - [purge_blackbox](#purge_blackbox)
    - [run_blackbox_gc](#run_blackbox_gc)
    - [export_blackbox_fixture](#export_blackbox_fixture)
    - [reanalyze_blackbox](#reanalyze_blackbox)
    - [Resources and prompts](#resources-and-prompts)
    - [Reviewing a black box and taking action](#reviewing-a-black-box-and-taking-action)
  - **Conversations**
    - [get_conversation](#get_conversation)
    - [create_conversation](#create_conversation)
    - [update_conversation](#update_conversation)
    - [delete_conversation](#delete_conversation)
    - [send_conversation_message](#send_conversation_message)
    - [cancel_turn](#cancel_turn)
    - [summarize_conversation](#summarize_conversation)
    - [mark_conversation_read](#mark_conversation_read)
    - [move_conversations](#move_conversations)
    - [create_conversation_folder](#create_conversation_folder)
    - [update_conversation_folder](#update_conversation_folder)
    - [delete_conversation_folder](#delete_conversation_folder)
    - [run_conversation_action](#run_conversation_action)
    - [approve_proposal](#approve_proposal)
    - [deny_proposal](#deny_proposal)
    - [answer_inbox_item](#answer_inbox_item)
    - [snooze_inbox_item](#snooze_inbox_item)
    - [explain_proposal](#explain_proposal)
  - **Merge Queue**
    - [get_merge_entry](#get_merge_entry)
    - [enqueue_merge](#enqueue_merge)
    - [cancel_merge](#cancel_merge)
    - [process_merge_entry](#process_merge_entry)
    - [process_merge_queue](#process_merge_queue)
    - [delete_merge](#delete_merge)
    - [purge_merge_queue](#purge_merge_queue)
    - [purge_merge_entry](#purge_merge_entry)
    - [purge_merge_entries](#purge_merge_entries)
  - **Harbors**
    - [get_harbor](#get_harbor)
    - [get_harbor_metrics](#get_harbor_metrics)
    - [create_harbor](#create_harbor)
    - [update_harbor](#update_harbor)
    - [delete_harbor](#delete_harbor)
    - [set_harbor_enabled](#set_harbor_enabled)
    - [list_harbor_jobs](#list_harbor_jobs)
    - [stop_harbor_job](#stop_harbor_job)
  - **Objectives**
    - [get_objective](#get_objective)
    - [create_objective](#create_objective)
    - [backlog and objective tools](#backlog-and-objective-tools)
  - **Delivery**
    - [get_check_run](#get_check_run)
    - [run_check](#run_check)
    - [retry_check_run](#retry_check_run)
    - [get_deployment](#get_deployment)
    - [create_deployment](#create_deployment)
    - [approve_deployment](#approve_deployment)
    - [deny_deployment](#deny_deployment)
    - [verify_deployment](#verify_deployment)
    - [rollback_deployment](#rollback_deployment)
    - [get_release](#get_release)
    - [create_release](#create_release)
  - **Runbooks**
    - [get_runbook](#get_runbook)
    - [get_runbook_execution](#get_runbook_execution)
    - [start_runbook_execution](#start_runbook_execution)
  - **Prompt Template Management**
    - [get_prompt_template](#get_prompt_template)
    - [update_prompt_template](#update_prompt_template)
    - [reset_prompt_template](#reset_prompt_template)
  - **Employees and the Organization**
    - [create_employee](#employee-tools)
    - [get_employee](#employee-tools)
    - [update_employee](#employee-tools)
    - [retire_employee](#employee-tools)
    - [rollback_employee](#employee-tools)
    - [get_organization_tree](#employee-tools)
    - [get_organization_advice](#employee-tools)
    - [export_manifest](#employee-tools)
    - [preview_manifest](#employee-tools)
    - [apply_manifest](#employee-tools)
    - [revert_manifest](#employee-tools)
    - [preview_stage_resolution](#employee-tools)
    - [explain_assignment](#employee-tools)
    - [compose_pipeline](#employee-tools)
    - [suggest_pipeline](#employee-tools)
    - [preview_authority](#authority-tools)
    - [revoke_authority](#authority-tools)
    - [whoami](#tools-for-an-executives-run)
    - [grant_authority](#tools-for-an-executives-run)
    - [request_authority](#tools-for-an-executives-run)
    - [act_for_team](#tools-for-an-executives-run)
  - **Artifacts and Scratch Workspaces**
    - [put_artifact](#artifact-tools)
    - [get_artifact](#artifact-tools)
    - [clean_scratch_workspace](#artifact-tools)
  - [Employee tools](#employee-tools)
  - [Authority tools](#authority-tools)
  - **Pipeline Management**
    - [create_pipeline](#create_pipeline)
    - [get_pipeline](#get_pipeline)
    - [update_pipeline](#update_pipeline)
    - [delete_pipeline](#delete_pipeline)
  - **Model Endpoints**
    - [get_model_endpoint](#get_model_endpoint)
    - [create_model_endpoint](#create_model_endpoint)
    - [update_model_endpoint](#update_model_endpoint)
    - [duplicate_model_endpoint](#duplicate_model_endpoint)
    - [delete_model_endpoint](#delete_model_endpoint)
    - [validate_model_endpoint](#validate_model_endpoint)
    - [health_check_model_endpoints](#health_check_model_endpoints)
  - **Backup**
    - [backup](#backup)
- [Per-Step Captain Selection](#per-step-captain-selection)
- [Every tool](#every-tool)
- [Data Types](#data-types)
  - [Models](#models)
  - [Enumerations](#enumerations)
- [Client Configuration](#client-configuration)
  - [Claude Desktop](#claude-desktop)
  - [Claude Code](#claude-code)
  - [Generic MCP Client](#generic-mcp-client)
- [Account usage](#account-usage)

---

## Overview

**Contract.** Tool names, argument names and types, and which arguments are required are covered by the compatibility promise and listed in
[API_SURFACE_2.0.md](API_SURFACE_2.0.md) (rules: [COMPATIBILITY.md](COMPATIBILITY.md)). Arguments are camelCase (matched
case-insensitively); tool results carry the same entity shapes as the REST API, with PascalCase property names (the
camelCase exceptions are the `list_prompt_templates` envelope and rows, the `delete_cli_permission_rule` result, and the `cli_permission_prompt` answer). Unlike REST, MCP results keep null-valued properties. Enums are emitted as their
names, as on REST. New tools, new optional arguments,
and new result fields may be added in minor releases. Tools whose description starts with `[Experimental]` (the Harbor
tools `get_harbor`, `get_harbor_metrics`, `create_harbor`, `update_harbor`, `delete_harbor`, `set_harbor_enabled`, `list_harbor_jobs`, `stop_harbor_job`) are excluded from the
promise.

Armada exposes a full MCP server that allows AI agents and MCP-compatible clients to interact with the Admiral orchestrator. MCP covers Armada's core orchestration and management surfaces directly from tool-calling clients:

- Query system status, stop the server
- Run the organization: hire, change, move and retire employees, give them authority, freeze and release them, and wake them with standing orders and triggers
- Work as an employee: find and consult colleagues, send messages, assign tasks, escalate, and settle disputes
- Full CRUD on fleets, vessels, captains
- Dispatch voyages and standalone missions, cancel, purge
- Transition mission status with validation
- Read mission diffs and session logs (with pagination)
- Read captain session logs (with pagination)
- List and inspect docks (worktrees)
- Manage reusable markdown playbooks and attach them to dispatches
- Manage workflow profiles (the build, test, release, and deploy commands stage checks run) and preview what a vessel resolves to
- Run and inspect structured delivery checks
- Manage backlog/objective records and reorder them; refine and plan them in a conversation on their vessel
- Inspect, create, approve, verify, and roll back deployments
- Draft and inspect release records linked to voyages, missions, and checks, and publish packages to registries
- Inspect and execute guided runbooks
- Raise, answer and check findings about changes, plans, specifications and reports
- Stop individual captains or all captains (emergency stop)
- Manage the merge queue (enqueue, cancel, process, inspect)
- Register and manage Harbors (host runners): inspect, create, update, enable/disable, and delete them
- Answer CLI captains' permission prompts (`cli_permission_prompt`), and list and decide CLI permission requests, manage their rules, and set a captain's CLI tool permission policy
- Manage model endpoints (external embedding/inference providers), validate them with a real request, and sweep their health

MCP does **not** currently expose the newer dashboard/system helper REST surfaces such as:

- vessel Workspace file browsing and editing
- request-history capture and replay
- GitHub objective import, GitHub Actions sync, or GitHub PR evidence helper routes
- Mux runtime endpoint discovery helpers
- OpenAPI and Swagger discovery endpoints

The tools are registered by `McpToolRegistrar.RegisterAll()`.

---

## Connection

### HTTP Transport

The primary MCP transport is HTTP, served by `McpHttpServer` from the Voltaic library. The server listens on a dedicated port and exposes the modern MCP **Streamable HTTP** endpoint at `/mcp` (POST for JSON-RPC requests, GET for the SSE notification stream, DELETE to terminate the session). Point HTTP MCP clients at:

```
http://localhost:7891/mcp
```

To register Armada with Claude Code manually, add it as an HTTP MCP server:

```bash
claude mcp add --transport http --scope user armada http://localhost:7891/mcp --header "Authorization: Bearer <token>"
```

Every MCP call needs a token; [`armada mcp install`](#harness-tokens) does all of this for you and makes one. If you changed `mcpPort`, substitute your port. `armada mcp install --server <url>` (or `--profile <name>`) writes the entries for a remote Admiral. See [REMOTE_SERVER.md](REMOTE_SERVER.md#mcp-clients-claude-code-codex-gemini-cli-cursor-mux-opencode-pi-antigravity).

**Enterprise-managed Claude Code.** If the add is rejected with `Cannot add MCP server 'armada': not allowed by enterprise policy`, your organization's Claude Code managed settings restrict which MCP servers may be added (via `allowedMcpServers` / `managed-mcp.json`). This is enforced by IT and **cannot** be overridden by a user, a project `.mcp.json`, or `--mcp-config`. Ask your Claude Code administrator to allow the Armada endpoint by adding it to `allowedMcpServers` in the managed settings - on Windows `C:\Program Files\ClaudeCode\managed-settings.json` (or, higher priority, the Claude.ai admin console at Admin Settings > Claude Code > Managed settings):

```json
{ "allowedMcpServers": [ { "serverUrl": "http://localhost:7891/mcp" } ] }
```

Run `/status` in Claude Code to see the active setting sources. If Claude Code stays locked down, the same standard HTTP endpoint works from any other MCP client that is not under that policy. `armada mcp install` also configures Codex, Gemini, Cursor, and Mux, OpenCode, pi and Antigravity when they are installed.

The legacy `/rpc` + `/events` (separate SSE) endpoints remain served for older clients but `/mcp` is preferred. MCP clients communicate using the standard MCP JSON-RPC protocol over HTTP. The server supports the full MCP tool-calling lifecycle:

1. **Initialize**: Client discovers server capabilities and available tools
2. **Call Tool**: Client invokes a tool with arguments
3. **Response**: Server returns the tool result

### Stdio Transport

`armada mcp stdio` is a bridge for clients that start their MCP servers as child processes. It reads JSON-RPC messages from
standard input, one on each line, sends each to the Admiral's MCP endpoint, and writes the answers to standard output. The
tools, their permissions and their answers are those of the Admiral. It opens no database, so the Admiral must run.

| What | How it is chosen |
|---|---|
| The Admiral | `--server`, `--profile`, `ARMADA_SERVER_URL`, or the active profile, as for every command |
| The MCP URL | `--mcp-url`, else the host of the Admiral with its MCP port |
| The credential, in a captain's run | The run token in `ARMADA_MCP_TOKEN`, sent to `ARMADA_MCP_URL`. Nothing else is used; when the variable is empty the bridge stops |
| The credential, otherwise | `--token` or `ARMADA_TOKEN`, else the harness token that `armada mcp install` stored. A session is refused |

An Admiral that cannot be reached, and a token that it refuses, are JSON-RPC errors with code `-32000` and a message that says
what to do. After a restart of the Admiral the bridge opens a new MCP session by itself.

### Harness Tokens

`armada mcp install` gives your agent harnesses a **harness token** (`armada_harness_...`), made for the person who is signed
in. The CLI asks for the password once. One token serves every harness on the machine, and a second install uses it again.

- It is accepted by the MCP server and nowhere else. REST, `/ws` and the Harbor link refuse it.
- It acts with the permissions of its owner, as they are at the time of the call.
- An act that only a person may do answers `PersonOnly`. The owner can lend the token a kind of approval with
  `PUT /api/v1/credentials/{id}/approvals`, and no other such act.
- `armada token list` shows it as `Harness entries on <machine>`. `armada mcp remove` removes the entries and revokes it.
  `armada token revoke <id>` revokes it alone.

| Harness | What the entry holds |
|---|---|
| Claude Code, Gemini CLI, Mux, OpenCode, pi | The MCP URL and the token, in the harness's file in your home directory, mode 0600 on macOS and Linux |
| Codex, Cursor, Antigravity | `armada mcp stdio --server <url> --mcp-url <url>`, without the token |

The token is also in the credential store of `armada login`, where the bridge reads it. An Armada captain never sees any of these
entries; see [Captains](CAPTAINS.md#run-tokens).

### Port Configuration

| Setting | Default | Description |
|---|---|---|
| `mcpPort` | `7891` | MCP HTTP server port |
| `rest.hostname` | `localhost` | Bind hostname |

Keys are the camelCase names used in `settings.json`. The MCP port can be configured in the Armada settings file. The hostname is shared with the REST API configuration.

---

## Authentication

Every MCP call needs a credential, on every address: `Authorization: Bearer <token>` with a personal token or a harness
token (`armada token create`, `--kind harness`). Captains get a token of their own from the Admiral. A missing, invalid
or expired credential gets HTTP `401` with a `WWW-Authenticate` header.

- A person's session and a Harbor credential are refused, and no MCP tool creates, reveals or replaces a token.
- With a valid credential, the caller's tenant, user, and role flow into every tool handler through Voltaic's ambient
  `RpcCallContext` (`McpToolHelpers.ResolveCallerContext()`).

### Tool permissions

Every tool declares a requirement in `Armada.Core/Authorization/McpToolAuthorizationRegistry.cs`, checked on every
call against the caller (including proposals executed after approval):

| Level | Tools |
|---|---|
| Authenticated | Reads (`status`, `enumerate`, `get_*`, `list_*`, `mission_status`, `voyage_status`, logs, diffs, `vessel_health`, `search_memory`, `token_usage_summary`, ...), writes to caller-owned resources (memories, model endpoints, harbors), employee, pipeline, and prompt-template writes (as on REST: a regular user creates only `UserSpecific` ones and edits only their own), and `cli_permission_prompt` and `decide_cli_permission_request` (the handlers check the caller; see [CLI Permissions](#cli-permissions)), and the black box readers plus `annotate_blackbox`, `resolve_blackbox`, `pin_blackbox`, `run_blackbox_recovery` and `apply_blackbox_recommendation` (a recovery step is then authorized as its own tool; see [Black Box](#black-box)) |
| TenantAdmin | Most other writes and executions (dispatch, captains, missions, voyages, docks, merge queue, events, objectives, backlog, playbooks, workflow profiles (including `validate_workflow_profile`, as on REST), releases, deployments, runbooks, check runs, fleet actions, vessel import, vessel health), the gate reports (`list_gate_reports`, `get_gate_report`), and the black box `get_blackbox_retention`, `delete_blackbox_entries` and `reanalyze_blackbox` |
| AdminOnly | `backup`, `stop_server` (a token of a global administrator), `get_usage_selection_settings` and `update_usage_selection_settings`, the battery pack writes (`create_battery_pack`, `update_battery_pack_manifest`, `write_battery_pack_file`, `delete_battery_pack_file`, `delete_battery_pack`), and the black box `get_blackbox_storage`, `purge_blackbox`, `run_blackbox_gc` and `export_blackbox_fixture` |

The [Every tool](#every-tool) table gives the level of each tool. Many tools about employees (hiring, authority, freezes, standing
orders, skills, messages and tasks) are `Authenticated` there, because the service behind them decides for each call whether this
caller may do it.

Each tool also declares an action class (`Read`, `Act`, `Outward`, `Administer` or `Approve`), who it is for, and the authority that
covers it (2.0.0). `tools/list` shows a caller only the tools it may call:

- **A token of a person** calls the tools of its owner's role. An act that only a person may do is refused with `Code`
  `PersonOnly`, unless the owner lent the token that approval
  ([REST_API.md](REST_API.md#put-apiv1credentialsidapprovals)). An act that is never anything else has no tool: restoring a
  backup is `POST /api/v1/restore` from a session.
- **A run of an employee** calls the tools of its duty. A run that directs others also reads, and acts within the authority the
  employee holds. Past it, the call is refused with `Code` `AuthorityRequired`, and `Authority` on the error names
  `MissingKind`, `MissingScopes` and `Approvers`. The role of the mission's owner no longer widens what a mission's captain
  may call. An `AdminOnly` tool is never shown to a run and is refused at once with `Code` `ServerAdminOnly`, even when the person
  behind the run is a tenant admin or a server administrator: no proposal is made, because nobody in the tenant could
  approve it. A server administrator calls it with their own session or token. A tool that stores a command a host runs,
  such as `create_battery_pack`, is the exception: it still waits for a server administrator's approval.

#### Tool Lists and `find_tools`

A harness puts every listed tool in front of the model on every turn, so `tools/list` stays inside a budget (2.0.0), counted
at 3.2 characters per token:

| Caller | Budget of the list | What is listed |
|---|---|---|
| A person's token | 90,000 tokens, the employees offered as tools included | Everything that fits; destructive tools come first, and tools that diagnose and measure models are left out first |
| A turn or a wake of an executive | 15,100 of the 20,000 tokens its tools and prompt may take together | The tools an executive needs, and those of the authority it holds |
| A turn of another employee | 7,600 of 12,800 | The tools a manager needs, and those of the authority it holds |
| A mission, or a turn that answers a consult | 6,000 | The tools of its duty; for a consult, reads |

When something is left out, three more tools reach it. A list holds the ones it needs:

| Tool | What it does | Marked as |
|---|---|---|
| `find_tools` | Searches the tools the caller may call, by `query` (a name, some words, or `*` for every name) and `offset`. It runs none of them | `readOnlyHint` |
| `call_read_tool` | Runs the reading tool in `name` with `arguments`, and refuses one that changes something | `readOnlyHint` |
| `call_acting_tool` | Runs the tool in `name` with `arguments` | `destructiveHint` |

Each match of a search carries `howToCall`, the call to make with its required arguments, and its `inputSchema`. When the
matches are long, the later ones leave the schema out, and a search by exact name gives it. Every check is that of the tool
named in `name`: its arguments, the caller's authority, a freeze, CLI permission rules, proposals, idempotency and the audit
record. A CLI permission rule about `mcp__armada__dispatch` therefore holds for every runtime, however it spells the name, and
also when `dispatch` runs through `call_acting_tool`.

A client that asks a person before each tool asks by the tool's name, and a person may allow `call_acting_tool` for good. So a
person's list always holds every destructive tool (one that deletes, ends, takes back, approves or publishes), and
`call_acting_tool` refuses to run one for a person's token: it is asked for by its own name.

Leaving a tool out of a list takes no right away: a client that knows a tool may also call it directly. The list is ordered by
name, and `nextCursor` continues after the last name of the page.

A model that cannot hold its prompt and its tools is not started. A conversation says so with `ContextWindowTooSmall`, and a
mission fails with the window, the tokens it needs, and what to change. This needs a known window: the context length of a
model endpoint, or the `contextWindow` of a Mux endpoint on the Admiral's machine.

A denied call returns an `McpToolError` with `ErrorCode` `Forbidden` whose message names the required level. The full per-tool list is in
[SECURITY_REVIEW.md](SECURITY_REVIEW.md#mcp-tools); a test fails when a registered tool has no declaration.

### MCP Authentication Scope

Owned (Category A) entities (fleets, vessels, captains, missions, voyages, docks, events, merge queue, objectives/backlog) are scoped to the authenticated caller across `enumerate` and the entity tools. Every other `enumerate` entity type uses the same scope as its REST list: jobs, releases, deployments and check runs by tenant and owner; model endpoints, harbors, employees, prompt templates, pipelines, playbooks, workflow profiles, project profiles and skills by tenant plus their per-object visibility (`Scope`); vessel import batches, fleet actions and vessel health by tenant. Only a global admin enumerates across tenants. Per-object ownership editing of configuration entities is enforced by their services.

### Run Tokens

Armada hands every run of a captain its own **run token** (`armada_rt_...`), sent as `X-Token`. A mission has one for each
launch and a conversation turn has one for the turn. The database holds only its hash.

- It is accepted by the MCP server and nowhere else. REST, `/ws` and the Harbor link refuse it.
- It decides who is calling. Other credentials on the same request are ignored, and a
  refused run token is not rescued by a good credential beside it.
- It stops with its run: when the turn ends, when the mission leaves `Assigned` or `InProgress`, when the mission goes to
  another captain or is launched again, and when the captain's process exits. The server then answers `401` with
  `RunEnded: ...`.
- Under a freeze that cancels running work it is revoked (`Frozen: ...`). Under any other freeze the run keeps what
  finishes its work, which is reading, the submit tools and `cli_permission_prompt`. Every other call gets `Forbidden` with
  `Code` `Frozen`.

### Calls of a Mission

How the captain of a mission gets its token:

- Every CLI captain except Antigravity and Custom gets a configuration of its own for that launch, the same one as conversation turns
  (see below), with the token only in the environment. Cursor and pi captains get a project file in the worktree
  (`.cursor/mcp.json`, `.pi/mcp.json`), excluded from git through the worktree's `info/exclude` and deleted after the run.
- API-endpoint captains receive `ARMADA_MCP_URL` / `ARMADA_MCP_TOKEN`.
- Harbor launches carry the token in `HarborLaunchRequest.McpSessionToken`; the Harbor binds it against the MCP URL the
  Admiral advertised in the handshake (an `http` or `https` URL).

A mission acts as its employee. The role of the person it works for is not lent to it, so a mission of an administrator
may do no more than any other. It may call:

| For | Tools |
|---|---|
| Finishing | `armada_submit_plan`, `armada_submit_verdict`, `armada_submit_result`, `armada_submit_report`, `armada_submit_triage`, `armada_submit_release`, `armada_submit_wake_outcome`, `armada_amend_plan`, `dispose_finding`, `verify_finding`, `cli_permission_prompt` |
| Reading | `enumerate`, `mission_status`, `voyage_status`, `get_mission_log`, `get_mission_diff`, `get_mission_attempts`, `get_mission_submissions`, `get_handoff_artifact`, `list_handoff_artifacts`, `get_vessel`, `get_fleet`, `get_captain`, `get_dock`, `get_employee`, `find_employees`, `get_agent_card`, `get_consult`, `get_organization_tree`, `get_organization_advice`, `preview_stage_resolution`, `get_pipeline`, `get_playbook`, `get_prompt_template`, `get_memory`, `search_memory`, `get_insights`, `get_attention_summary`, `get_team_performance`, `compare_revisions`, `get_lineage_summary` |
| Recording | `create_memory`, `update_memory`, `delete_memory`, `file_finding`, `put_artifact`, and `update_vessel_context` for its own vessel |
| Colleagues | `consult_employee`, `send_message`, `escalate`, `schedule_wake`, `cancel_wake`, `explain_proposal` |

For an employee that directs nobody, every other tool is `Forbidden`: its mission starts no work, and it puts follow-up work in its result.
An employee that directs others may also act within its [authority](AUTHORITY.md), and an act outside it becomes a proposal.
A mission sees its own mission,
the missions of its voyage, the voyages and missions that its employee asked for, the missions of its employee and of the employees below that one, its own vessel, fleet, captain
and dock, and shared configuration, and never anything the person it works for could not see. `enumerate` lists `missions`
(those of its voyage), `employees`, `employee_revisions`, `memories`, `pipelines`, `playbooks`, `prompt_templates`,
`skills` and `wakes` (its own).

Antigravity missions get no token. They report through their output (see [Captains](CAPTAINS.md#run-tokens)).

API-endpoint mission captains also receive `ARMADA_MCP_TOOL_SCOPE`, the Armada tools their duty is shown up front
(`DutyToolScope`). Every duty gets `get_handoff_artifact`, `search_memory`, `mission_status`, `update_vessel_context`,
`find_employees`, `get_agent_card`, `consult_employee`, `get_consult`, `send_message`, `escalate`, `file_finding`,
`dispose_finding`, `verify_finding`, `schedule_wake` and `cancel_wake`. Some duties get more:

| Duty | Also shown |
|---|---|
| Plan | `voyage_status`, `armada_amend_plan` |
| Judge | `get_mission_log` |
| Record | `voyage_status`, `get_mission_log`, `create_memory`, `update_memory`, `delete_memory` |
| Manage | `assign_work`, `get_agent_task`, `act_for_team`, `request_authority`, `answer_escalation`, `decide_dispute` |
| Release | `claim_publish_intent`, `check_published`, `publish_package`, `propose_version` |

A mission that works outside a repository worktree is also shown `put_artifact` and `get_artifact`. Every duty with an output contract
gets its submit tool too (see [Stage Submissions](#stage-submissions)). The rest of the catalog is
found through `armada_discover_mcp_tools`, and any tool in the table above can be called by name. The scope changes
which schemas are sent, not what the mission may do. CLI runtimes load MCP schemas themselves and get no scope.

### Captain tools and operator tools

| Kind | Tools |
|---|---|
| Captain (called by a mission with its run token) | The `armada_submit_*` tools and `armada_amend_plan` (only a captain may call these), `armada_discover_mcp_tools`, and the scope of the duty above (`DutyToolScope`) |
| Operator (people, scripts and executives) | Every other tool, including the reliability and battery tools (`get_reliability_summary`, `list_gate_reports`, `get_gate_report`, `list_battery_runs`, `cancel_battery_run`, `run_battery`), `update_model_profile`, the pipeline and employee writers, and the runtime login tools (`get_runtime_login`, `get_runtime_logins_summary`, `create_runtime_login`, `update_runtime_login`, `delete_runtime_login`, `verify_runtime_login`, `get_runtime_login_sign_in`, `open_runtime_login_terminal`, `discover_runtime_logins`). The battery and reliability summary tools refuse captain sessions. The reads of the battery, Evaluate runs, reliability, gate reports, stage outcomes and failure-cause rules are declared for people only: an employee's run is not shown them, and the gate refuses its call |

The scope only decides which schemas a captain sees first. `get_mission_attempts`, found through
`armada_discover_mcp_tools`, reads the captain's own mission and the missions of its voyage.

---

### Conversation Turn Calls

When a captain answers in a conversation, the turn gets a [run token](#run-tokens) that acts as the conversation's
executive, for the people whose messages the turn answers (lifetime `executives.turnTimeoutMinutes` + 5 minutes), and
gives it to the captain's MCP connection:
ApiEndpoint captains receive it through `ARMADA_MCP_URL` / `ARMADA_MCP_TOKEN` (sent as `X-Token`), and Claude Code
captains are launched with `--strict-mcp-config --mcp-config <per-launch file>` whose `armada` server entry carries
`"headers": { "X-Token": "<token>" }` (the file is written to a per-launch directory and deleted when the process exits).
Every other runtime that can hold a call for approval (Codex, Gemini, Cursor, Mux, OpenCode, pi) connects with the turn's
token too, in an isolated launch. Antigravity and Custom captains cannot, so a turn on one
is refused. What a turn may do, and who answers its proposals, is in [AUTHORITY.md](AUTHORITY.md).

The MCP authentication handler checks that the turn is still running and adds a `conversationId` claim. Every tool
handler is registered through the approval gate, which checks that claim:

- **Read-only tools** run normally: `status`, `enumerate` (including the `inbox`, `cli_permission_rules`, and
  `cli_permission_requests` entity types), `voyage_status`, `mission_status`,
  `fleet_action_run_status`, `vessel_health`, `papercut_summary`, `token_usage_summary`, `search_memory`,
  `evaluate_autoland`, every `get_*` reader (`get_captain`, `get_captain_log`, `get_captain_tools`, `get_check_run`,
  `get_deployment`, `get_dock`, `get_employee`, `get_fleet`, `get_harbor`, `get_harbor_metrics`, `get_memory`, `get_merge_entry`, `get_mission_diff`,
  `get_mission_log`, `get_model_endpoint`, `get_objective`, `get_organization_advice`, `get_organization_tree`, `get_pipeline`, `get_playbook`,
  `get_prompt_template`, `get_release`, `get_runbook`, `get_runbook_execution`, `get_vessel`, `get_workflow_profile`),
  `preview_stage_resolution`, `explain_assignment`, `suggest_pipeline`, the
  workflow profile readers (`validate_workflow_profile`, `resolve_workflow_profile`, `preview_workflow_profile`; validate
  saves nothing), and the `list_*` readers
  (`list_objectives`, `list_prompt_templates`,
  plus `get_cli_permission_request`), `get_conversation`, and the black box
  readers (`get_blackbox`, `read_blackbox_section`, `list_blackbox_objects`, `read_blackbox_object`,
  `list_blackbox_entries`, `search_blackbox`, `list_blackbox_notes`, `get_blackbox_bundle`, `list_blackbox_hotspots`,
  `list_blackbox_fingerprints`, `list_blackbox_resilience_gaps`, `get_blackbox_fingerprint_trend`, `get_blackbox_retention`, `get_blackbox_storage`). These are examples.
  A tool is read-only when `McpToolAuthorizationRegistry` declares it a read; any other tool is treated as state-changing.
- **[`ask_user`](#ask_user)** runs without becoming a proposal: asking changes nothing.
- **`cli_permission_prompt`** (the captain CLI's own permission prompt) runs without becoming a proposal: an approver
  answers it as a [CLI permission request](#cli-permissions).
- **CLI permission decisions, rules, and policies** (`decide_cli_permission_request`, `create_cli_permission_rule`,
  `update_cli_permission_rule`, `delete_cli_permission_rule`, `set_captain_cli_permission_policy`, `set_employee_cli_permission_policy`) are refused with
  `ErrorCode` `Forbidden` and the code `PersonOnly`, and never proposed, so a captain cannot get its own prompts approved. The state-changing
  [Conversation tools](#conversations) are refused the same way, so a captain cannot approve or deny its own proposals,
  start turns, or change or delete conversations.
- **Server-wide tools** (every `AdminOnly` tool, such as `backup` and `stop_server`) are refused with the code
  `ServerAdminOnly` and never proposed: "Only a server administrator can do this: backup. Ask one to run it."
- **Any other tool** is checked against the authority of the employee behind the run. A covered act runs at
  once, as the employee, and in a conversation it posts an `ActionResult` message. An act outside the authority is **not
  executed**. It becomes a `Pending` proposal for the [approvers](#answer_inbox_item), `proposal.changed` is sent, and the
  tool returns this text:

  ```
  Proposed as aap_<id> and waiting for the user's approval in this conversation. Do not retry; tell the user what you proposed.
  ```

  A mission whose employee directs others proposes the same way. The mission is parked with the status
  `WaitingForApproval`, holds no captain, and goes on when the proposal is answered. A stage worker is refused instead.
- **`explain_proposal`** adds the employee's reason and, if it wants one, a deadline to its own proposal. Without a deadline
  a proposal waits until a person answers it.

Approving a proposal (`POST /api/v1/conversations/{id}/proposals/{pid}/approve`) executes the stored tool call in-process
through the same registered handler, under an ambient caller context for the approving user, so validation and tenant
scoping are identical to a direct MCP call by that user. A run token whose conversation no longer exists, or belongs
to a different user, gets `{ "Error": "The conversation for this session no longer exists.", "ErrorCode": "NotFound" }`. Run tokens are
refused by the REST API and `/ws`. Calls with a personal or harness token (normal MCP clients, `armada mcp stdio`) are unaffected.

## Error Responses

[ERRORS.md](ERRORS.md) lists every `ErrorCode` and `Code` with what to do about it.

When an MCP tool encounters an error, it returns a JSON object with a machine-readable `ErrorCode` and an English `Error` message, as the text of a tool result with `isError: true` (since 1.6.0; earlier versions sent the same object without `isError`). Branch on `ErrorCode`; the message is for people and models and may change. Messages never carry .NET type names or the `(Parameter 'x')` suffix .NET adds to argument errors.

```json
{
  "Error": "Vessel not found",
  "ErrorCode": "NotFound",
  "Code": null,
  "StatusCode": null
}
```

| `ErrorCode` | Meaning |
|---|---|
| `NotFound` | The referenced entity does not exist or is not visible to the caller (including another tenant's entities). `Error` names the id that was asked for |
| `InvalidArgument` | An argument is missing, malformed, or out of range |
| `Conflict` | The entity's state does not allow the operation (for example deleting a working captain), or it already exists (a value that must be unique is taken: `Code` `DuplicateEntity`, see below) |
| `Forbidden` | The caller lacks the permission the operation needs |
| `Unavailable` | A service the operation needs is not configured or not available (for example no saved diff) |
| `Failed` | Any other failure |

`Code` carries a feature-specific detail code where a tool has one (for example the vessel import codes such as `BatchNotFound` or `PathNotAllowed`), and `StatusCode` keeps the HTTP-equivalent status the fleet action tools have always returned. When a tool's service signals a missing entity, bad input, a state conflict, a missing permission, or an unavailable feature, the server maps the exception by type to the same JSON object (`NotFound`, `InvalidArgument`, `Conflict`, `Forbidden`, `Unavailable`). A call the tool authorization gate refuses (the caller lacks the tool's declared permission level) returns the same object with `ErrorCode` `Forbidden`. An argument value that does not bind (for example `runtime` `Claude`, or a number sent as text) is `InvalidArgument` with `Code` `InvalidJsonValue` and a message that names the argument and the values it accepts (`runtime must be one of ClaudeCode, Codex, ...`). Any other unexpected handler error and calls refused by the per-client rate limit (`mcp.toolCallsPerSecond`, default 100 per second, 0 for no limit) come back as MCP tool results with `isError: true` and plain text instead.

### Unknown arguments

Since 1.6.0 a call that sends an argument no Armada tool declares is refused before the tool runs: `InvalidArgument`
with `Code` `UnknownArgument` and a message that names the argument and lists the ones the tool takes
(`Tool 'create_runtime_login' has no argument 'bogus'. Its arguments are active, apiKey, ...`). Earlier versions ignored
such arguments silently, so a misspelled optional argument had no effect. Argument names are matched without case, as
before. An argument that 2.0.0 removed (for example `muxConfigDirectory` of `create_captain`) is answered with `ErrorCode`
`InvalidArgument`, `Code` `Removed`, a message that names the replacement, and `Data` with the same removal notice REST
sends for a removed route: `Kind`, `Name` (`create_captain.muxConfigDirectory`), `Replacement`, `RemovedIn` and `Link`.

An argument the called tool does not declare but another tool does (for example `section`, which
`read_blackbox_section` takes, sent to `get_blackbox`) is still accepted, because some tools read members of a shared
argument object that their schema does not list, and refusing those would break callers that work today. The Admiral
logs a warning the first time each such tool and argument pair is seen. Send only the arguments a tool's schema lists.

A run of an employee gets no such leniency (2.0.0). When it calls a tool that acts, every argument that the tool does not
declare is refused with `UnknownArgument`, before anything runs. The authority of an employee is judged by the vessel or the
employee its arguments name, so an argument the tool never reads could make a wide act look like a narrow one.

### Idempotency keys

Every tool that creates something or starts work takes the optional argument `idempotencyKey` (2.0.0), 1 to 128 printable ASCII
characters. A repeat of the call with the same key and the same arguments runs nothing and returns the first answer, followed by
a second text content `{"idempotencyReplayed":true}`. The same key with other arguments is `ErrorCode` `Conflict` with `Code`
`IdempotencyConflict`. A repeat that still finds the first call running after 10 seconds is `Unavailable`: send it again. The rules
are those of [REST_API.md](REST_API.md#idempotency-keys), including that an answer with a credential is never stored and its
repeat names only what was made.

### Duplicate entities

A create or update whose name, email, or file name is already taken returns `ErrorCode` `Conflict` with `Code`
`DuplicateEntity` and a message naming the field:

```json
{
  "Error": "A captain named 'claude-1' already exists.",
  "ErrorCode": "Conflict",
  "Code": "DuplicateEntity"
}
```

The tools check before writing: `create_fleet` / `update_fleet`, `add_vessel` / `update_vessel`, `create_captain` /
`update_captain` (names unique within the caller's tenant), `create_employee`, `create_pipeline` (names unique within the
tenant), `create_prompt_template` (names unique on the server, built-in names included), and `create_playbook` /
`update_playbook` (file names unique within the tenant). Any other unique-constraint violation the database reports on
any tool (for example two concurrent creates of one name) is the same `Conflict` / `DuplicateEntity` with a generic
message such as `An employee with the same name or ID already exists.`; database provider text is never returned. The
REST equivalent is `409 Conflict` with `Data.Code` `DuplicateEntity` (see
[REST_API.md](REST_API.md#duplicate-entities)).

MCP tools do not return HTTP status codes (MCP uses JSON-RPC, not HTTP). A result with `isError: true` indicates failure; its text is the `ErrorCode` object for every typed error. On success, the response contains the requested data (entity object, status, list, etc.) without an `Error` field.

Every call needs a credential (see [Authentication](#authentication)). `armada mcp stdio` sends one for the client that started it and grants nothing of its own.

---

## Tools

### status

Get aggregate status of active work in Armada: captain counts by state, mission counts by status, active voyage counts
(`ActiveVoyages`, `InProgressVoyages`, `OpenVoyages`), and the 10 most recent events. It embeds no voyage list; page the
active voyages with progress through [list_voyage_progress](#list_voyage_progress). A global administrator sees every tenant; any other caller sees only its own tenant (the
same scoping as `GET /api/v1/status`).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {}
}
```

No parameters required.

**Response:** [ArmadaStatus](#armadastatus) object.

```json
{
  "TotalCaptains": 4,
  "IdleCaptains": 1,
  "WorkingCaptains": 2,
  "StalledCaptains": 1,
  "ActiveVoyages": 2,
  "InProgressVoyages": 1,
  "OpenVoyages": 1,
  "MemoryPressureDeferrals": 0,
  "MissionsByStatus": {
    "Pending": 3,
    "InProgress": 2,
    "Complete": 10,
    "Failed": 1
  },
  "RecentEvents": [],
  "TimestampUtc": "2026-03-07T12:34:56.789Z",
  "RemoteTunnel": {
    "Enabled": false,
    "State": "Disabled",
    "TunnelUrl": null,
    "InstanceId": "armada-1f2e3d4c5b6a",
    "LastError": null,
    "ReconnectAttempts": 0,
    "LatencyMs": null,
    "CapabilityManifest": {
      "ProtocolVersion": "2026-04-03",
      "ArmadaVersion": "2.1.0",
      "Features": [
        "remoteControl.handshake",
        "remoteControl.heartbeat",
        "status.health",
        "status.snapshot",
        "settings.remoteControl"
      ]
    }
  }
}
```

---

### token_usage_summary

For daily token heatmaps, supply explicit `fromUtc`/`toUtc` and `bucketMinutes: 1440`. Optional `sourceId` isolates a synthetic batch; `syntheticCount` reports included synthetic rows. Synthetic imports are available only through the global-admin REST endpoint, not MCP.

Summarize model token usage over a time window. Returns time buckets (each with a per-model breakdown), a whole-window per-model aggregate ordered most-used first, and grand totals. Use it to answer *"how many tokens has each model used?"* or *"what's our token usage over the last week?"*.

Counts are normalized across providers: `input` covers prompt tokens, `output` covers completion tokens, `cached` is the cache-read subset of input (informational), and `total` is input + output. Counts are measured where the runtime reports usage (for example Claude Code) and estimated from text length otherwise; `EstimatedCount` reports how many aggregated records were estimated.

Bounded (see [ENUMERATION.md](ENUMERATION.md)): at most 1000 buckets, so a window and `bucketMinutes` that would produce more fail with `ErrorCode` `InvalidArgument` and `Code` `CollectionLimitExceeded` before any record is read; `bucketMinutes` is at most 527040. `ByModel` and each bucket's `Models` list the `modelLimit` most-used models; the rest are summed into `OtherModels` (model `(other)`), `OtherModelCount` says how many, and `ModelCount` is the distinct model count, so totals always add up.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "sinceHours": { "type": "integer", "description": "Only include usage newer than this many hours (default 24; ignored when fromUtc is set)" },
    "fromUtc": { "type": "string", "description": "Explicit UTC window start (ISO-8601); overrides sinceHours" },
    "toUtc": { "type": "string", "description": "Explicit UTC window end (ISO-8601; default now)" },
    "bucketMinutes": { "type": "number", "description": "Time-bucket width in minutes; fractional allowed, e.g. 0.5 for 30-second buckets (default 60, at most 527040)" },
    "modelLimit": { "type": "integer", "description": "Most models broken out by name (default 10, 1 to 100); the rest are summed into otherModels" },
    "model": { "type": "string", "description": "Filter to one model" },
    "runtime": { "type": "string", "description": "Filter to one runtime (for example claudecode, codex, mux)" },
    "source": { "type": "string", "description": "Filter to one source: mission, chat, planning, or synthetic" },
    "sourceId": { "type": "string", "description": "Filter to one source ID, such as synthetic:<batchId>" },
    "vesselId": { "type": "string", "description": "Filter to one vessel (vsl_ prefix)" },
    "captainId": { "type": "string", "description": "Filter to one captain (cpt_ prefix)" },
    "harborId": { "type": "string", "description": "Filter to work that ran on one Harbor (hbr_ prefix)" }
  }
}
```

**Response:** grand totals plus `Buckets` (time series), `ByModel` (the top `ModelLimit` models, most-used first), and `OtherModels` (the sum of the rest, or null).

```json
{
  "FromUtc": "2026-05-01T00:00:00Z",
  "ToUtc": "2026-05-08T00:00:00Z",
  "BucketMinutes": 60,
  "RecordCount": 42,
  "EstimatedCount": 18,
  "InputTokens": 1200000,
  "OutputTokens": 340000,
  "CachedTokens": 90000,
  "TotalTokens": 1540000,
  "ModelLimit": 10,
  "ModelCount": 2,
  "OtherModelCount": 0,
  "OtherModels": null,
  "ByModel": [
    { "Model": "claude-sonnet-4", "InputTokens": 900000, "OutputTokens": 250000, "CachedTokens": 80000, "TotalTokens": 1150000 },
    { "Model": "gpt-5", "InputTokens": 300000, "OutputTokens": 90000, "CachedTokens": 10000, "TotalTokens": 390000 }
  ],
  "Buckets": [
    {
      "BucketStartUtc": "2026-05-01T00:00:00Z",
      "BucketEndUtc": "2026-05-01T01:00:00Z",
      "InputTokens": 20000, "OutputTokens": 5000, "CachedTokens": 1000, "TotalTokens": 25000,
      "Models": [
        { "Model": "claude-sonnet-4", "InputTokens": 20000, "OutputTokens": 5000, "CachedTokens": 1000, "TotalTokens": 25000 }
      ],
      "OtherModelCount": 0,
      "OtherModels": null
    }
  ]
}
```

> Also exposed over REST as `GET /api/v1/token-usage/summary`.

---

### papercut_summary

List friction that captains reported during missions ("papercuts"), collapsed into groups of the same vessel, category, and problem. Use the count and distinct-captain count to tell a one-off from a real defect, then promote a group to a backlog item or objective. All parameters are optional.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Filter to one vessel (vsl_ prefix)" },
    "category": { "type": "string", "description": "Filter to one category: BriefContradiction, ToolFailure, MissingDoc, BrokenLink, RepoFriction, TestFlake, EnvSetup, PlatformBug, Other" },
    "minSeverity": { "type": "string", "description": "Minimum severity: Low, Medium, or High" },
    "sinceHours": { "type": "integer", "description": "Only include reports newer than this many hours" },
    "ungrouped": { "type": "boolean", "description": "Return every report instead of groups (default false)" },
    "limit": { "type": "integer", "description": "Maximum rows returned (default 25, maximum 200)" },
    "scanLimit": { "type": "integer", "description": "Stored reports to scan before filtering (default 500, maximum 5000)" }
  }
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselId` | string | No | Filter to one vessel (prefix `vsl_`) |
| `category` | string | No | Filter to one category: `BriefContradiction`, `ToolFailure`, `MissingDoc`, `BrokenLink`, `RepoFriction`, `TestFlake`, `EnvSetup`, `PlatformBug`, `Other`. An unknown name returns an error. |
| `minSeverity` | string | No | Minimum severity to include: `Low`, `Medium`, or `High`. An unknown name returns an error. |
| `sinceHours` | integer | No | Only include reports newer than this many hours |
| `ungrouped` | boolean | No | Return every matching report instead of collapsing repeats into groups (default `false`) |
| `limit` | integer | No | Maximum rows returned (default 25, clamped to [1, 200]) |
| `scanLimit` | integer | No | Number of stored reports to scan before filtering (default 500, clamped to [1, 5000]) |

**Response (grouped, default):** `Scanned`, `Matched`, `GroupCount`, and a `Groups` array.

```json
{
  "Scanned": 500,
  "Matched": 42,
  "GroupCount": 7,
  "Groups": [ { "...": "..." } ]
}
```

**Response (with `ungrouped: true`):** `Scanned`, `Matched`, and a `Papercuts` array (most-recently-reported first).

---

### stop_server

Initiate a graceful shutdown of the Admiral server.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {}
}
```

No parameters required.

**Response:**

```json
{ "Status": "shutting_down" }
```

> **Note:** Requires the token of a global administrator.

---

### enumerate

Paginated enumeration of any entity type with filtering and sorting. This is the MCP equivalent of the `POST /api/v1/{entity}/enumerate` REST endpoints. Returns paginated results with total counts, page metadata, and query timing. The table below lists every entity type. A filter that the entity type does not read is refused with `UnknownFilter`.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "entityType": { "type": "string", "description": "Entity type to enumerate; the table below lists them all" },
    "maxResults": { "type": "integer", "description": "Most records to return (default 10, at most 1000; a larger number gets that)." },
    "skip": { "type": "integer", "description": "Records to pass over from the start of the list (default 0). Not with continuationToken." },
    "continuationToken": { "type": "string", "description": "ContinuationToken of the previous reply, to read the page after it. Keep every filter and the order the same." },
    "order": { "type": "string", "description": "Sort order: CreatedAscending, CreatedDescending" },
    "createdAfter": { "type": "string", "description": "ISO 8601 timestamp filter" },
    "createdBefore": { "type": "string", "description": "ISO 8601 timestamp filter" },
    "status": { "type": "string", "description": "Filter by status (entity-specific)" },
    "search": { "type": "string", "description": "Free-text search where supported (releases, deployments, incidents, runbooks, runbook_executions, memories, objectives; vessel name for vessel_health; reason, summary and notes for blackbox)" },
    "fleetId": { "type": "string", "description": "Filter by fleet ID (vessels)" },
    "vesselId": { "type": "string", "description": "Filter by vessel ID (missions, docks)" },
    "captainId": { "type": "string", "description": "Filter by captain ID (missions, events)" },
    "voyageId": { "type": "string", "description": "Filter by voyage ID (missions, events)" },
    "missionId": { "type": "string", "description": "Filter by mission ID (events)" },
    "conversationId": { "type": "string", "description": "Conversation ID (ath_ prefix; cli_permission_requests, and required for conversation_messages, conversation_tool_calls, proposals)" },
    "messageId": { "type": "string", "description": "Message whose tool calls to list (conversation_tool_calls)" },
    "turnId": { "type": "string", "description": "Running turn whose tool calls to list (conversation_tool_calls)" },
    "beforeSequence": { "type": "integer", "description": "Only messages before this sequence (conversation_messages)" },
    "sharedWithMe": { "type": "boolean", "description": "The conversations others share in your offices, instead of your own (conversations)" },
    "eventType": { "type": "string", "description": "Filter by event type (events only)" },
    "employeeId": { "type": "string", "description": "Employee the rows belong to, or the executive of conversations and conversation_folders" },
    "folderId": { "type": "string", "description": "Conversations directly in this folder, in its order" },
    "unfiled": { "type": "boolean", "description": "Only conversations outside folders" },
    "parentEmployeeId": { "type": "string", "description": "Only the direct reports of this one" },
    "duty": { "type": "string", "description": "A duty, such as Build (employees, employee_templates)" },
    "employee": { "type": "string", "description": "Employee ID or name: the missions it does" },
    "objectiveId": { "type": "string" },
    "releaseId": { "type": "string", "description": "Of publish_intents, propagations, outward_posts" },
    "lineageId": { "type": "string" },
    "rootKind": { "type": "string", "description": "What started the lineage" },
    "rootEmployeeId": { "type": "string", "description": "Executive a lineage runs under" },
    "rootLineageId": { "type": "string", "description": "Lineages under this root, or their guard trips" },
    "guard": { "type": "string", "description": "Guard of guard_events" },
    "subjectKind": { "type": "string", "description": "What a finding is about" },
    "severity": { "type": "string", "description": "Severity of findings" },
    "scope": { "type": "string", "description": "Of freezes and budgets" },
    "scopeId": { "type": "string", "description": "Employee or lineage of a freeze or budget" },
    "placedBy": { "type": "string", "description": "Who placed a freeze" },
    "standingOrderId": { "type": "string" },
    "action": { "type": "string", "enum": ["Wake", "Dispatch"], "description": "Of standing_orders" },
    "outcome": { "type": "string", "description": "Of wakes" },
    "source": { "type": "string", "description": "Of wakes or employee_templates" },
    "triggerId": { "type": "string" },
    "messageThreadId": { "type": "string" },
    "decisionId": { "type": "string", "description": "Captain selection decision whose candidates to list" },
    "tenantId": { "type": "string", "description": "captain_selection_candidate, global administrators only" },
    "parentMissionId": { "type": "string", "description": "Only the children of this mission" },
    "rootsOnly": { "type": "boolean", "description": "Only missions without a parent that are not a later stage" },
    "waitingGate": { "type": "string", "description": "Pending missions that wait on this gate, such as CaptainSlot" },
    "maxConcurrency": { "type": "integer", "description": "Captains with exactly this many mission slots" },
    "includeArchived": { "type": "boolean", "description": "Archived conversations too" },
    "includeDescription": { "type": "boolean", "description": "Add the full Description to mission/voyage rows (default false). Returns descriptionLength hint when false. Rows stay scalar: use mission_status / voyage_status for the full model." },
    "includeContext": { "type": "boolean", "description": "Include ProjectContext and StyleGuide on vessels (default false). Returns length hints when false." },
    "includeTestOutput": { "type": "boolean", "description": "Include TestOutput on merge queue entries (default false). Returns testOutputLength hint when false." },
    "includePayload": { "type": "boolean", "description": "Include full Payload on events (default false). Returns payloadLength hint when false." },
    "runId": { "type": "string", "description": "Fleet action run ID (far_ prefix), required for fleet_action_run_target; or for secret_uses a mission or check run" },
    "includeOutput": { "type": "boolean", "description": "Include RenderedText, OutputText and ErrorText on fleet_action_run_target (default false). Returns outputLength, errorLength and renderedLength hints when false." },
    "includeInactive": { "type": "boolean", "description": "Include soft-deleted built-in actions for fleet_action (default false)" },
    "loginId": { "type": "string", "description": "Return only captains bound to this runtime login (captains only)" },
    "runtime": { "type": "string", "description": "Return only runtime logins for this runtime (runtime_logins only)" },
    "harborId": { "type": "string", "description": "Return only runtime logins on this Harbor (runtime_logins only)" },
    "name": { "type": "string", "description": "Return only runtime logins whose name contains this text (runtime_logins only)" },
    "active": { "type": "boolean", "description": "Return only active (true) or inactive (false) runtime logins (runtime_logins only)" },
    "includeNotes": { "type": "boolean", "description": "Include Notes on runtime_logins rows (default false; returns notesLength hint when false)" },
    "includeUsage": { "type": "boolean", "description": "Include each runtime_logins row's compact usage summary (usage: five-hour and weekly percent used, reset times, remaining percent, band, observedUtc, stale); default false" },
    "sortBy": { "type": "string", "enum": ["CreatedUtc", "Name", "LastVerifiedUtc", "LoginExpiresUtc", "Usage"], "description": "Order runtime_logins rows by CreatedUtc (default), Name, LastVerifiedUtc, LoginExpiresUtc (unknown expiry last) or Usage (binding window percent used, unknown usage last); order sets the direction (runtime_logins only)" }
  },
  "required": ["entityType"]
}
```

| `entityType` value | Supported filters |
|---|---|
| `inbox` | Paging only; decisions first (see [Inbox items](#inbox-items-entitytype-inbox)) |
| `executives` (alias `executive`) | The filters of `employees`; only employees with an office |
| `conversations` (alias `conversation`) | `search` (titles), `employeeId`, `vesselId`, `objectiveId`, `sharedWithMe` (the conversations others share in your offices, instead of your own), `includeArchived`, and `folderId` (one folder, in its own order) or `unfiled` (only those outside folders); pinned first, then most recent activity |
| `conversation_folders` (alias `conversation_folder`) | `employeeId`; your folders in tree order, with counts |
| `conversation_messages` (alias `conversation_message`) | `conversationId` (required), `beforeSequence`; the newest page first, in order within the page |
| `conversation_tool_calls` (alias `conversation_tool_call`) | `conversationId` (required) and one of `messageId` (the calls of a stored message) and `turnId` (the calls the running turn has made so far), `order`; `InvalidArgument` with neither or both |
| `proposals` (alias `proposal`) | `conversationId` (required), `status` (Pending/Approved/Rejected/Expired/Executed/Failed/Stale), `order` |
| `cli_permission_rules` | `vesselId`, `captainId`, `employeeId`. Counted and paged in the database (caller's tenant plus every-tenant rules), newest first. |
| `cli_permission_requests` (alias `cli-permission-requests`) | `status` (Pending/Allowed/Denied/Expired/Cancelled), `missionId`, `conversationId`, `captainId`, `vesselId`; newest first (see [CLI permission requests](#cli-permission-requests-entitytype-cli_permission_requests)) |
| `objectives` (alias `objective`) | `status`, `vesselId`, `voyageId`, `missionId`, `search` |
| `fleets` | `createdAfter`, `createdBefore`, `order` |
| `vessels` | `fleetId`, `createdAfter`, `createdBefore`, `order`, `includeContext` |
| `captains` | `status` (Idle/Working/Stalled/Stopping/Quarantined/Analyzing), `loginId` (captains bound to that runtime login), `maxConcurrency`, `createdAfter`, `createdBefore`, `order`. Rows carry `LoginId` |
| `runtime_logins` (aliases `runtime-logins`, `runtime_login`, `logins`) | `status` (Unverified/SignedIn/SignedOut/Expired/Unreachable/Error), `runtime`, `harborId`, `name` (contains), `active`, `createdAfter`, `createdBefore`. Tenant scoped. Rows omit `Notes` unless `includeNotes` is true (`NotesLength` hint); never an API key. `includeUsage` true adds `Usage`, the compact usage summary (`FiveHourUsedPercent`, `FiveHourResetsUtc`, `WeeklyUsedPercent`, `WeeklyResetsUtc`, `RemainingPercent`, `Band`, `ObservedUtc`, `Stale`, `Status`, `SnapshotCount`; see REST_API.md RuntimeLoginUsageSummary), null otherwise. `sortBy` (1.6.0) orders by `CreatedUtc` (default), `Name`, `LastVerifiedUtc`, `LoginExpiresUtc` (unknown expiry last in both directions) or `Usage` (the higher of the five-hour and weekly percent used, unknown usage last in both directions, ranked over the whole match so pages are stable); `order` `CreatedAscending` is ascending. Every row carries `HostName`: the Harbor name, or `Admiral` |
| `missions` | `status`, `vesselId`, `captainId`, `voyageId`, `missionId`, `employee`, `parentMissionId`, `rootsOnly`, `waitingGate`, `search`, `createdAfter`, `createdBefore`, `order`, `includeDescription` |
| `voyages` | `status` (Building/Open/InProgress/Complete/Failed/Cancelled), `search`, `createdAfter`, `createdBefore`, `order`, `includeDescription` |
| `docks` | `vesselId`, `captainId`, `search`, `createdAfter`, `createdBefore`, `order` |
| `findings` | `status` (Open/Answered/Reopened/Disputed/Closed), `subjectKind`, `severity`, `employeeId` (author or addressee), `voyageId`, `missionId`, `vesselId`, `createdAfter`, `createdBefore`, `order`. Same scope as [REST](REST_API.md#findings), which has more filters |
| `events` | `eventType`, `captainId`, `missionId`, `vesselId`, `voyageId`, `search`, `createdAfter`, `createdBefore`, `order`, `includePayload` |
| `merge_queue` | `status` (Queued/Testing/Passed/Failed/Landed/Cancelled), `vesselId`, `missionId`, `search`, `createdAfter`, `createdBefore`, `order`, `includeTestOutput` |
| `harbors` | `createdAfter`, `createdBefore`, `order`. Counted and paged in the database within the caller's tenant, newest first, ties by id. |
| `freezes` | `status` (Active/Released), `scope`, `scopeId`, `placedBy` (Person/Manager/Guard), `createdAfter`, `createdBefore`, `order`. Active rows carry `HeldCount`, `RunningCount` and `MayRelease` |
| `guard_events` | `guard`, `employeeId`, `lineageId`, `rootLineageId`, `createdAfter`, `createdBefore`, `order`. Each row has its `Chain` |
| `budgets` | `scope` (Employee/Subtree/Lineage/Tenant), `scopeId`, `createdAfter`, `createdBefore`, `order`. Each row carries `Status` with how much is used. Setting and clearing one is a person's act and has no tool |
| `lineages` | `status` (Open/Frozen/Closed), `rootKind`, `rootEmployeeId`, `rootLineageId`, `createdAfter`, `createdBefore`, `order`. A person sees the lineages that run for them |
| `employees` | `status` (Active/Frozen/Retired), `duty`, `parentEmployeeId` (direct reports), `createdAfter`, `createdBefore`, `order`. The caller's scope applies in the database before counting. |
| `employee_revisions` | `employeeId` (required), `createdAfter`, `createdBefore`, `order`. Newest first. `NotFound` for an employee outside the caller's scope. |
| `agent_audit` | `employeeId`, `missionId`, `status` (the result: Started/Succeeded/Failed/NotPerformed), `createdAfter`, `createdBefore`, `order`. The calls of employees and peers that changed something, newest first, within the caller's scope (see [REST_API.md](REST_API.md#agent-audit)). |
| `playbooks` | `createdAfter`, `createdBefore`, `order`, `includeDescription` (the full `Content`; otherwise `ContentLength`) |
| `prompt_templates` | `createdAfter`, `createdBefore`, `order`, `includeDescription` (the full `Content`; otherwise `ContentLength`) |
| `pipelines` | `createdAfter`, `createdBefore`, `order` |
| `workflow_profiles` | Paging only |
| `check_runs` | Paging only |
| `releases` | `status`, `vesselId`, `search`, `createdAfter`, `createdBefore` |
| `deployments` | `status`, `vesselId`, `missionId`, `voyageId`, `search`, `createdAfter`, `createdBefore` |
| `incidents` | `vesselId`, `missionId`, `voyageId`, `search` |
| `runbooks` | `search` |
| `runbook_executions` (aliases `runbook-executions`, `runbookexecution`) | `search` |
| `project_profiles` | Paging only |
| `skills` | paginated browse ordered by name; visibility (tenant-wide plus own) applies in the database before counting. |
| `memories` | `search` (content, topic, tags), `vesselId` (vessel or source vessel), `voyageId`, `missionId`, `createdAfter`, `createdBefore`, `order`. Filtered, sorted and paged in the database within the caller's visibility. Without `order`, salience descending then newest first; with `order`, by created time. |
| `jobs` | Paging only |
| `model_endpoints` | `createdAfter`, `createdBefore`, `order`. Counted and paged in the database within the caller's visibility (tenant-wide endpoints plus the caller's own), newest first, ties by id. |
| `vessel_import_batch` (aliases `vessel_import_batches`, `vessel-import-batch`, `import_batches`) | `status` (Discovered/Importing/Completed/CompletedWithFailures/Failed/Discovering), `createdAfter`, `createdBefore`, `order`. Scoped to the caller's tenant. Items are not included; read a batch with items through `GET /api/v1/vessels/import/batches/{id}`. |
| `fleet_action` | `includeInactive`, `createdAfter`, `createdBefore`, `order` |
| `fleet_action_run` | `status` (Pending/Running/Completed/CompletedWithFailures/Cancelled/Failed), `createdAfter`, `createdBefore`, `order` |
| `fleet_action_run_target` | `runId` (required), `status` (Pending/Skipped/Running/Succeeded/Failed/Cancelled/TimedOut/Findings), `includeOutput` |
| `vessel_health` (aliases `vessel-health`, `health`) | `status` (overall status: Pass/Warn/Fail/NotApplicable/Unknown), `fleetId`, `search` (vessel name substring). Every active vessel appears, including never-evaluated ones. Rows are sorted by vessel name; for richer filters and sorting use `POST /api/v1/vessel-health/enumerate` |
| `chat_connections` (alias `chat_connection`) | `createdAfter`, `createdBefore`, `order`. How each Slack or Teams connection stands; never a token |
| `chat_links` (alias `chat_link`) | `employeeId`, `createdAfter`, `createdBefore`, `order`. The linked channels |
| `chat_people` (alias `chat_person`) | `createdAfter`, `createdBefore`, `order`. Linked chat accounts: a tenant admin sees the tenant's, anybody else only their own |
| `chat_posts` (alias `chat_post`) | `status` (Waiting/Sending/Sent/Undelivered; `InvalidArgument` otherwise), `createdAfter`, `createdBefore`, `order`. Tenant admins only, never an employee's run |
| `captain_selection_decision` | `missionId` (required), `status`, `createdAfter`, `createdBefore`. Why each captain was chosen or passed over |
| `captain_selection_candidate` | `decisionId` (required), `tenantId` (global administrators only) |
| `consults` (alias `consult`) | `status` (Queued/Running/Answered/Unanswered/Failed/Cancelled), `employeeId`, `createdAfter`, `createdBefore`, `order` |
| `messages` (alias `message`) | `employeeId`, `messageThreadId`, `createdAfter`, `createdBefore`, `order` |
| `message_threads` (alias `message_thread`) | `status` (Open/Frozen/Closed), `employeeId`, `createdAfter`, `createdBefore`, `order` |
| `agent_tasks` (alias `agent_task`) | `status` (Submitted/Working/InputRequired/AuthRequired/Completed/Failed/Canceled/Rejected), `employeeId`, `voyageId`, `missionId`, `objectiveId`, `createdAfter`, `createdBefore`, `order` |
| `standing_orders` (alias `standing_order`) | `status` (Draft/Active/Paused/Frozen), `employeeId`, `action` (Wake/Dispatch), `createdAfter`, `createdBefore`, `order` |
| `wakes` (alias `wake`) | `status` (Waiting/Claimed/Running/Ended), `outcome` (Quiet/Acted/Attention/Escalated/Failed/Skipped/Unreported), `source` (Schedule/Manual/Webhook/Event/GitHub/Once/Chat), `employeeId`, `standingOrderId`, `lineageId`, `createdAfter`, `createdBefore`, `order` |
| `triggers` (alias `trigger`) | `status` (Enabled/Disabled), `employeeId`, `createdAfter`, `createdBefore`, `order`. Never a signing secret |
| `trigger_fires` (alias `trigger_fire`) | `triggerId` (required), `status`, `createdAfter`, `createdBefore`, `order` |
| `escalations` (alias `escalation`) | `status` (Open/Answered/Cancelled), `employeeId`, `voyageId`, `missionId`, `createdAfter`, `createdBefore`, `order` |
| `disputes` (alias `dispute`) | `status` (Open/Decided/Cancelled), `employeeId`, `voyageId`, `missionId`, `createdAfter`, `createdBefore`, `order` |
| `team_connections` (alias `team_connection`) | `employeeId`, `createdAfter`, `createdBefore`, `order` |
| `reports` (alias `report`) | `status`, `employeeId`, `createdAfter`, `createdBefore`, `order` |
| `trials` (alias `trial`) | `status` (Running/Finished/Stopped), `employeeId`, `createdAfter`, `createdBefore`, `order` |
| `employee_templates` (alias `employee_template`) | `source` (BuiltIn/Library/Imported/Custom), `duty`, `createdAfter`, `createdBefore`, `order` |
| `employee_template_library` | Paging only |
| `hire_requests` (alias `hire_request`) | `status`, `employeeId` |
| `peers` (alias `peer`) | `status` (Active/Suspended/Removed), `createdAfter`, `createdBefore`, `order` |
| `artifacts` (alias `artifact`) | `missionId`, `employeeId`, `lineageId`, `conversationId`, `createdAfter`, `createdBefore`, `order` |
| `scratch_workspaces` (alias `scratch_workspace`) | `status` (Pending/Ready/Cleaned/Failed), `missionId`, `voyageId`, `employeeId`, `createdAfter`, `createdBefore`, `order` |
| `secrets` (alias `secret`) | `createdAfter`, `createdBefore`, `order`. Names and kinds, never a value |
| `secret_grants` (alias `secret_grant`) | `employeeId`, `createdAfter`, `createdBefore`, `order`. Who receives which secret |
| `secret_uses` (alias `secret_use`) | `employeeId`, `runId`, `createdAfter`, `createdBefore`, `order` |
| `reveals` (alias `reveal`) | `createdAfter`, `createdBefore`, `order`. Who was shown which token, when and why. A regular user sees only their own |
| `tool_servers` (alias `tool_server`) | `status` (Unknown/Healthy/Unhealthy/NotProbed), `createdAfter`, `createdBefore`, `order` |
| `registries` (alias `registry`) | `createdAfter`, `createdBefore`, `order`. How each key stands, never its value |
| `publish_intents` (alias `publish_intent`) | `status` (Intent/Pushed/Confirmed/Abandoned/Burned/Partial), `vesselId`, `releaseId`, `createdAfter`, `createdBefore`, `order` |
| `propagations` (alias `propagation`) | `status` (Open/Completed), `vesselId`, `employeeId`, `releaseId`, `createdAfter`, `createdBefore`, `order` |
| `outward_posts` (alias `outward_post`) | `status` (Sending/Posted/Failed/Unconfirmed), `vesselId`, `missionId`, `employeeId`, `releaseId`, `createdAfter`, `createdBefore`, `order` |
| `notification_endpoints` (alias `notification_endpoint`) | `createdAfter`, `createdBefore`, `order` |
| `blackbox` (aliases `black_box`, `blackbox_entries`, `blackbox-entries`) | `status` (the resolution: Open/Resolved/Duplicate/WontFix/ArmadaFixed; `InvalidArgument` otherwise), `search` (case-insensitive substring of the reason, summary and notes), `fleetId`, `vesselId`, `voyageId`, `missionId`, `captainId`, `createdAfter`, `createdBefore`, `order`. Rows are `BlackBoxEntrySummary` objects, visible to the caller exactly as with [list_blackbox_entries](#list_blackbox_entries), which takes the richer filters (phase, step, kind, triage, fingerprint, path, pinned, isCurrent). `Unavailable` when the black box is not running |

**Page contract (docs/ENUMERATION.md):** every `entityType` returns the same page shape as the REST enumerate routes:
`MaxResults`, `Skip`, `ContinuationToken`, `TotalRecords`, `Objects` (plus `Success` and `TotalMs`). Every list tool takes `maxResults`, `skip` and `continuationToken`
(`conversation_messages` pages by `continuationToken` or `beforeSequence` and has no `skip`): send the reply's `ContinuationToken` back with the same filter to read on, until it
is null. `maxResults` defaults to 10 and is normalized into 1..1000; a few entity types apply a lower documented maximum
from their REST twin, and the result's `MaxResults` always reports the size used. `skip` with
`continuationToken` is `InvalidArgument` with `Code` `PagingStyleMixed`. `pageNumber` and `pageSize` were removed in 2.0.0:
a call with one of them answers the removal notice and does nothing. A token of another list or
filter is `ContinuationTokenMismatch`, and a damaged one `ContinuationTokenInvalid`. A page past the end returns an empty `Objects` with accurate totals.
The caller's visibility is applied before counting, so `TotalRecords` is exact for the caller: for `pipelines`,
`playbooks`, `prompt_templates`, `workflow_profiles`, `project_profiles` and `skills` a regular user sees the
tenant-wide rows plus their own, a tenant admin the whole tenant, and the filter runs in the database before the page is
cut (previously the page was cut first and invisible rows were dropped afterwards, so pages came back short and the
totals counted rows the caller could not see). Objects never embed growing child lists: `missions` and `voyages` rows
(with or without `includeDescription`) carry scalar fields only; read a mission's playbook snapshots and assignment
blocker with `mission_status`, and a voyage's missions with `voyage_status`. Configuration lists on
`pipelines` (`Stages`) and `workflow_profiles` / `project_profiles` (`LanguageHints`, `RequiredInputs`, `ExpectedArtifacts`,
`Environments`, `EmployeeOverrides`, `Skills`) hold at most 256 entries each (every write path rejects more).

| Include flag | Applies to | Default | Description |
|---|---|---|---|
| `includeDescription` | missions, voyages, prompt_templates, playbooks | `false` | Add the full Description to the scalar row fields (the full `Content` for templates and playbooks, otherwise `ContentLength`). Returns `descriptionLength` hint when false. The row never embeds the full Mission or Voyage model. |
| `includeContext` | vessels | `false` | Include ProjectContext and StyleGuide. Returns length hints when false. |
| `includeTestOutput` | merge_queue | `false` | Include TestOutput. Returns `testOutputLength` hint when false. |
| `includePayload` | events | `false` | Include full Payload. Returns `payloadLength` hint when false. |
| `includeOutput` | fleet_action_run_target | `false` | Include RenderedText, OutputText and ErrorText. Returns `outputLength`, `errorLength` and `renderedLength` hints when false. |

**Example: page 2 of in-progress missions, 25 per page:**

```json
{
  "entityType": "missions",
  "status": "InProgress",
  "maxResults": 25,
  "skip": 25
}
```

**Response:** [EnumerationResult](#enumerationresult) object.

```json
{
  "Success": true,
  "MaxResults": 25,
  "Skip": 25,
  "ContinuationToken": "eyJ2IjoxLCJsIjoi...",
  "TotalRecords": 87,
  "Objects": [ { "Id": "msn_...", "..." : "..." }, "..." ],
  "TotalMs": 1.23
}
```

> **Note:** When enumerating `missions`, the `DiffSnapshot` field is excluded from results to keep payloads compact. Use `get_mission_diff` to retrieve the full diff for a specific mission.

#### Inbox items (`entityType` `inbox`)

`enumerate` with `entityType` `inbox` returns one page of the operator's inbox: everything across the fleet that
requires a human's attention or action right now, decisions first. Call it to answer a user asking *"Is there
anything waiting on me?"*, *"Is there anything that needs my attention?"*, or *"Do I have any action items from Armada
work?"*. It replaces the removed `inbox` tool (D-012), which returned every item in one result.

**What qualifies.** Two kinds of item appear:

- **Awaiting your decision (human-in-the-loop):** a mission in `Review` (approve or deny), a deployment in `PendingApproval`, a pending proposal you may approve, or a pending CLI permission request (a captain waiting to run one of its own tools, such as a shell command).
- **Failed and needs intervention (human-out-of-the-loop):** a failed mission, a mission whose work could not be merged (landing failed), a failed merge, a failed or verification-failed deployment, a stalled captain, or the latest actionable background task failure.

Purely informational events (completions, normal progress) are deliberately excluded: the inbox answers *"what needs me?"*, not *"what happened?"* (use `enumerate` or the Activity log for history). An empty page (`TotalRecords` 0) means nothing currently needs the operator. Operational items are scoped like other reads (global admin: everything; tenant admin: the tenant; regular user: own items); a proposal is listed for the people who may approve it, and one whose deadline has passed is left out. `Id` is what `answer_inbox_item` takes, and `Options` names the answers. Every item is returned (no category is capped), so `TotalRecords` is the true number of items needing attention; only pending CLI permission requests stop at 1000, since they expire within minutes. Items are ordered by kind (what waits for a decision, then problems, then notices), newest first within a kind.

**Item kinds and severity:**

| `Kind` | Meaning | Severity |
|---|---|---|
| `review` | Mission awaiting your review/approval | `Warning`, or `Critical` if the review deadline has passed |
| `landing_failed` | Mission produced work that could not be merged | `Critical` |
| `failed` | Mission failed | `Warning` |
| `escalation` | An employee asked a person a question it could not settle | `Critical`, `Warning` or `Info`: a critical question, a blocking or high one, any other |
| `question` | An executive asks the person in a conversation (`questionSet`). It is answered there, never with `answer_inbox_item` | `Warning` |
| `dispute` | An author disputes a finding, and a person or the author's manager must decide | `Warning`, or `Info` while a manager holds a dispute that stopped a review |
| `guard_freeze` | A guard froze an employee or a chain of work that ran away | `Critical` |
| `lineage_renewal` | A chain of work reached its age limit and waits for a person to let it go on | `Critical` |
| `model_alert` | A model crossed a scorecard threshold (see [Model Alerts](#model-alerts)) | `Info` |
| `wake_attention` | A wake of a standing order found something a person must look at. The order is held until you answer `resume` or `pause`; the item id is the wake | `Warning` |
| `background_job_failed` | Latest actionable failed attempt of background work; follow `Href` to the related workflow and retry | `Warning` |
| `budget_warning` | A budget that warns is used up; work goes on | `Info` |
| `org_alert` | Something about an organization its owners should know, such as a question nobody answered for a day; it goes when the condition ends | `Info` |
| `selection_blocked` | Pending mission waiting 15 minutes or more for captain selection for an operator-actionable reason; follow `Href` to the mission's Captain selection section | `Warning` |
| `turn_waiting` | Another person's message to an executive has waited 5 minutes or more because no captain may answer it, or its captain's login is signed out; for the tenant's admins, and `Href` is `/captains` | `Warning` |
| `card_changed` | Remote employee whose changed Agent Card waits for a person to accept it; it takes no work until then | `Warning` |
| `merge_failed` | Queued merge failed testing or landing | `Critical` |
| `deployment_approval` | Deployment waiting for your approval before it runs | `Warning` |
| `deployment_failed` | Deployment failed or failed verification | `Critical` |
| `stalled_captain` | Captain is stalled and may need recovery or a dock reclaim | `Warning` |
| `release_approval` | Version of a release, or a withdrawal, that waits for a person; no tool answers it | `Warning` |
| `key_expiry` | Registry key near its end, refused by its registry, or expired; for tenant admins | `Info`, or `Warning` in its last three days, when expired or refused |
| `propagation_left` | Repositories that a release's update left for a person | `Warning` |
| `proposal` | A proposal waiting for your approval (`Href` is the conversation, `/conversations/<conversationId>`) | `Warning` |
| `cli_permission` | CLI permission request waiting for an approver; visible to global admins, the tenant's tenant admins, and the owner of the conversation or mission (`Href` is `/conversations/<conversationId>` for the caller's own conversation, otherwise `/server?tab=cli-permissions&request=<id>`) | `Warning` |

Background failures are scoped to the same tenant/user rules as Jobs. Only the latest attempt per tenant, user, kind and name qualifies; a newer queued/running/successful/cancelled attempt supersedes the previous failure. Expected usage-capture discards (`SettingsGenerationChanged`, `CaptureDisabled`, `NoMembers`) and successful captures do not appear. No approve/reject decision is needed for these items. Terminal outcomes remain available through `enumerate` for `events` (`job.succeeded`, `job.failed`, `job.cancelled`). Existing job status and cancellation operations remain available for workflows and clients.

Each object on the page is an `InboxItem` with `Kind`, `Severity`, `Title`, `Detail`, `EntityType`, `EntityName`
(display name of the referenced entity; use it instead of parsing `Title`), `EntityId`, and a dashboard `Href`.
Deployment items also carry `EnvironmentName` and `DeploymentTitle`, and their `Title` reads
"Deploy to <environment>: <title>". `cli_permission` items carry `CliPermission` (the request, with the caller's
`CanDecide`) and `ExpiresUtc`. `Severity` is `Critical`, `Warning`, or `Info`.

```json
{ "entityType": "inbox", "maxResults": 25 }
```

```json
{
  "Success": true,
  "MaxResults": 25,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 1,
  "Objects": [
    {
      "Kind": "landing_failed",
      "Severity": "Critical",
      "Title": "Landing failed: Add JWT validation",
      "Detail": "The work could not be landed.",
      "EntityType": "mission",
      "EntityName": "Add JWT validation",
      "EntityId": "msn_1a2b3c",
      "Href": "/missions/msn_1a2b3c"
    }
  ]
}
```

> Also exposed over REST as `POST /api/v1/inbox/enumerate` and in the CLI as `armada inbox`.

#### CLI permission requests (`entityType` `cli_permission_requests`)

`enumerate` with `entityType` `cli_permission_requests` returns one page of CLI permission requests, newest first, with
`TotalRecords`. Filters: `status` (`Pending`, `Allowed`, `Denied`, `Expired`, or `Cancelled`; any other value is an
`InvalidArgument` error), `missionId`, `conversationId` (conversation, `ath_`), `captainId`, and `vesselId`; paging is
`maxResults` (1 to 1000, default 10), `skip` and `continuationToken`. Visibility is the same as `get_cli_permission_request` (see
[CLI Permissions](#cli-permissions)); each request carries the tool name, redacted `InputText`, `SummaryText`,
`SuggestedRule`, captain, vessel, mission or conversation, `Status`, `ExpiresUtc`, and the caller's `CanDecide` and
`CanRemember`. It replaces the removed `list_cli_permission_requests` tool (D-017), whose `limit` stopped at 1000.
REST: `POST /api/v1/cli-permissions/requests/enumerate`.

```json
{ "entityType": "cli_permission_requests", "status": "Pending", "maxResults": 25 }
```

`entityType` `cli_permission_rules` (filters `vesselId` and `captainId`) replaces the removed
`list_cli_permission_rules` tool (D-013).

---

## Fleet Actions

Fleet action tools apply one action across many vessels. A **Command** action runs `commandText` in each vessel's working directory (tenant admin only); a **Mission** action dispatches one voyage per vessel from `promptTemplate`. All tools act in the caller's tenant. Errors come back as `{ "Error": "...", "ErrorCode": "...", "StatusCode": 400|403|404|409 }` rather than as thrown tool errors (`ErrorCode` `InvalidArgument`, `Forbidden`, `NotFound`, or `Conflict` respectively; `Unavailable` without a `StatusCode` when fleet actions are not available on the server). These tools never return captured output; use `enumerate` with `entityType` `fleet_action_run_target`, a `runId`, and `includeOutput: true` when you need it. See [FLEET_ACTIONS.md](FLEET_ACTIONS.md) for behavior and the REST equivalents in [REST_API.md](REST_API.md#fleet-actions).

Templates may use `{{vessel.name}}`, `{{vessel.id}}`, `{{vessel.defaultBranch}}`, `{{vessel.workingDirectory}}`, `{{vessel.buildCommand}}` and `{{health.summary}}`. Any other `{{name}}` is rejected and the error names it.

### create_fleet_action

Create a reusable action.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Display name (1-200 characters) |
| `description` | string | No | Description |
| `kind` | string | No | `Command` (default) or `Mission` |
| `commandText` | string | Command | Shell command template |
| `promptTemplate` | string | Mission | Prompt template |
| `pipelineId` | string | No | Pipeline for Mission dispatch |
| `employee` | string | No | Employee name applied at dispatch (Mission kind) |
| `timeoutSeconds` | int | No | Per-target timeout, 5-7200 (default from settings) |
| `defaultConcurrency` | int | No | 1-32, default 4 |
| `requiresCleanWorkingTree` | bool | No | Skip dirty working trees; default true for Command |
| `requiredTools` | string[] | No | Executable names required on the host (at most 256) |
| `inputs` | object[] | No | Typed runtime inputs (at most 256; each `allowedValues` at most 256). `type` is `string`, `semver`, `enum`, or `package` (a shell-safe package identifier) |
| `outputParser` | string | No | Registered parser ID, or `auto` for the parser matching the vessel's audit command |
| `scanSourceActionKey` | string | No | Built-in key or ID of the scan action whose latest result `{{scan.summary}}` cites |
| `applicabilityCommand` | string | No | Shell check run in each working directory first; a non-zero exit skips the vessel (`NotApplicable`). Requires tenant admin |
| `applicabilityCommandWindows` | string | No | PowerShell variant of the applicability check |
| `commandWindows` | string | No | Windows variant of `commandText` |
| `requiresNetwork` | boolean | No | The action needs the network |
| `duty` | string | No | Duty of a Mission action, such as `Build` |
| `missionMode` | string | No | Mission kind: `Implementation` (default), or `Audit` / `Research` for report-only actions (read-only, one stage, nothing lands, the report is the target output) |

A list over its limit is `InvalidArgument` with `Code` `CollectionLimitExceeded` (also on `update_fleet_action` and
`run_fleet_action`, where `vesselIds` may hold at most 1000 entries and `inputValues` at most 256).

**Response:** the created [FleetAction](REST_API.md#fleet-action-models).

### update_fleet_action

Partial update; only supplied fields change. Same parameters as `create_fleet_action` plus required `actionId` (`fac_`). An empty string clears `description`, `pipelineId` and `employee`.

**Response:** the updated FleetAction.

### delete_fleet_action

| Parameter | Type | Required | Description |
|---|---|---|---|
| `actionId` | string | Yes | Fleet action ID (`fac_`) |

Built-in actions are soft-deleted and never re-seeded. **Response:** `{ "Deleted": true, "ActionId": "fac_..." }`.

### run_fleet_action

Optional `approvalOptions` uses the same fields as `dispatch`: `approveAll`, `timeoutSeconds`, and `timeoutDecision`. It applies to saved and ad hoc Mission actions and is forwarded to each target voyage. Automatic approval requires an administrator's credential; a captain's run token cannot enable it. REST/SDK callers use `Overrides.ApprovalOptions` instead of this MCP argument.

Start a run. Pass `actionId` for a saved action, or the inline definition fields for an ad hoc run.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselIds` | string[] | Unless `fromRunId` | Target vessel IDs in the caller's tenant (1-500; more than 1000 entries is `CollectionLimitExceeded`). One unknown or cross-tenant vessel rejects the whole request (404). |
| `fromRunId` | string | No | Follow-up run: target the vessels of this earlier run (`far_`) whose status is in `fromTargetStatuses`, for example a fix after a scan. Do not combine with `vesselIds` |
| `fromTargetStatuses` | string[] | No | Statuses selected from `fromRunId` (default `Findings` and `Failed`) |
| `inputValues` | object | No | Values for the action's declared inputs |
| `actionId` | string | No | Saved action ID (`fac_`). Omit for ad hoc. |
| `concurrency` | int | No | 1-32; defaults to the action's `defaultConcurrency` |
| `name`, `kind`, `commandText`, `promptTemplate` | string | Ad hoc | Inline definition |
| `pipelineId`, `timeoutSeconds`, `requiresCleanWorkingTree` | | No | Overrides for a saved action, or part of the ad hoc definition |
| `commandWindows`, `applicabilityCommand`, `applicabilityCommandWindows`, `missionMode`, `outputParser`, `requiredTools`, `requiresNetwork`, `scanSourceActionKey` | | No | Part of the ad hoc definition, as in `create_fleet_action` |

**Response:**

```json
{ "RunId": "far_...", "ActionId": "fac_...", "Kind": "Mission", "Status": "Pending", "TargetCount": 5, "Concurrency": 2 }
```

### fleet_action_run_status

| Parameter | Type | Required | Description |
|---|---|---|---|
| `runId` | string | Yes | Run ID (`far_`) |

**Response:** `{ "Run": FleetActionRun }` with the target counts (`TargetCount`, `SucceededCount`, `FailedCount`, `SkippedCount`, `CancelledCount`). Targets are not embedded: page them with `enumerate` (`entityType` `fleet_action_run_target`, `runId`, `maxResults`, `skip`, `continuationToken`, optional `status`). Target summaries carry `Status`, `SkipReason`, `FailureReason`, `ExitCode`, `VoyageId`, `DurationMs`, and `OutputLength` / `ErrorLength` / `RenderedLength` hints instead of text.

### cancel_fleet_action_run

| Parameter | Type | Required | Description |
|---|---|---|---|
| `runId` | string | Yes | Run ID (`far_`) |

Pending targets are cancelled, running commands are killed, and unlanded voyages of a Mission run are cancelled. **Response:** the updated FleetActionRun. Returns an error with `StatusCode` 409 when the run already finished.

---

## Captain Selection

These tools mirror the [REST captain-selection routes](REST_API.md#captain-selection) and use the same scoped service:
the mission or decision is authorized before paging, unseen resources return the structured not-found error, and
internal account keys are never accepted or returned.

| Tool | Arguments | Purpose |
|---|---|---|
| `get_captain_selection` | `missionId` | Current admitted attempt, latest retained decision, recovery permissions and `CanManageRecovery` |
| `get_captain_selection_history` | `missionId`, optional `query` (`maxResults`, `skip`, `continuationToken`, `trigger`, `outcome`, `fromUtc`, `toUtc`) | Paged retained decisions; filters apply before counts |
| `get_captain_selection_decision` | `decisionId`, optional `tenantId` (global administrators), `maxResults`, `skip`, `continuationToken` | Immutable decision, recorded policy, candidate page and runtime model evidence |
| `preview_captain_selection` | `missionId`, optional `maxResults`, `skip`, `continuationToken`; or, without `missionId` (1.6.0), `target` (a [captain target](#captain-targets)), `employee`, `vesselId`, `tier`, `maxResults` | Read-only evaluation of a Pending mission, or of who would run work for a target now and the runner-up (`MissionId` empty, `SelectedLoginId`, `SelectedBand`, `SelectedAvailablePercent`), with `CandidateCount` (every candidate considered) and `EligibleCount` (how many could be picked now) counted across all pages; no capture, write, claim or launch. A captain, login or vessel outside the caller's scope is not found. Candidates carry optional `ActiveMissionCount` and `MaxConcurrency` (1.7.0); a full captain the mission would run on reports `AtCapacity` with its expected free slot in `NextReconsiderUtc` |
| `preview_employee_priorities` | optional `employee` (id or name), `duty` (default: the employee's first), `captainPriorities` (unsaved matchers, at most 256), `priorityAvailability`, `priorityExhaustion`, `vesselId`, `tier`, `tenantId` (global administrators) | The same count for an employee's captain priorities (2.0.0). Same body as REST `POST /api/v1/captain-selection/employee-priorities/preview`; `NotFound` for an employee outside the caller's scope |
| `authorize_captain_selection_recovery` | `missionId`, `recovery` (`expectedRevision`, `allowFallback`, `reserveException`, `reason`) | Audited recovery permissions; tenant or system administrator; stale revision is a conflict |
| `get_usage_selection_settings` | none | Effective server-wide policy, live revision and override metadata (global administrator) |
| `update_usage_selection_settings` | `settings`, optional `expectedRevision` | Replace the live policy (global administrator); environment overrides stay read-only |

`enumerate` also accepts the entity types `captain_selection_decision` and `captain_selection_candidate` with the same
scoping. See the [v1.3.0 note](#v130-configurable-captain-selection) above for argument details.

## Runtime Logins

A runtime login (`rlg_` prefix) is one vendor account for one harness on one host (the Admiral or a Harbor); a captain
bound to it (`loginId`) runs as that account, and a captain without one uses the host default login as in 1.5.0. These
tools mirror the [REST runtime login routes](REST_API.md#runtime-logins) through the same tenant-scoped service: a login
of another tenant is the structured not-found error. Account emails follow `RuntimeLogins.IdentityDisplay` (`Full`, or
`Masked` such as `p***@example.com`). No tool returns an API key: `apiKey` is write-only, and responses carry only
`HasApiKey` and the four-character `ApiKeyPreview` (the `apiKey` property is absent, not null). Every login carries
`HostName` (the Harbor name, or `Admiral`). List logins with `enumerate` and `entityType` `runtime_logins`.

All of these are operator tools (see [Captain tools and operator tools](#captain-tools-and-operator-tools)).
`get_runtime_login` and `get_runtime_logins_summary` need captain read permission; the others need tenant admin (captain write).

| Tool | Kind | Arguments | Purpose |
|---|---|---|---|
| `get_runtime_login` | Operator | `loginId` | One login: host, mode, directory, observed account, status, expiry |
| `get_runtime_logins_summary` | Operator | optional `runtime`, `harborId`, `name` (contains), `active` | Every matching login aggregated in one read (1.6.0): `Total`, `Active`, `SignedIn`, `ByStatus`, `ByRuntime`, `ByHost`, `AttentionCount` and `Attention` (at most 25, most urgent first), `ClosestWeekly` and `ClosestFiveHour`. Same body as REST `GET /api/v1/runtime-logins/summary` |
| `create_runtime_login` | Operator | `name`, `runtime` (required; not ApiEndpoint or Custom), optional `harborId`, `mode` (`HostDefault`, `ConfigDirectory` default, `ApiKey`), `configDirectory`, `apiKey`, `maxConcurrentMissions` (1 to 64), `notes`, `active` | Create a login in the caller's tenant; it starts `Unverified`. An `ApiKey` login without `configDirectory` gets the managed directory on its host when the key is written; a `configDirectory` the Admiral host cannot use is refused |
| `update_runtime_login` | Operator | `loginId`, then any create field | Omitted fields keep their values; an empty string clears `configDirectory`, `harborId` and `notes`; `maxConcurrentMissions` 0 clears the cap; `active` false drains the login |
| `delete_runtime_login` | Operator | `loginId`, optional `replacementLoginId` or `unbind` | Delete; bound captains move to the replacement (same runtime and host) or return to the host default login |
| `verify_runtime_login` | Operator | `loginId` | Probe the login on its host now and record the observed status |
| `get_runtime_login_sign_in` | Operator | `loginId` | The sign-in command per shell (POSIX, PowerShell) and notes; the operator runs it, then verifies. `NoteDetails` (1.6.0) carries each note's stable `Key`, English `Template` (an i18n catalog phrase) and `Parameters`, so clients can localize it; `Notes` stays English |
| `open_runtime_login_terminal` | Operator | `loginId` | Open a terminal running the sign-in command on the login's host desktop (only when the sign-in guidance reports `CanOpenTerminal`); returns `Opened`, and `Message` with the `Command` to run by hand when no terminal started. `Conflict` (`RuntimeLoginUnsupportedOnHost`) when the host cannot open terminals, `InvalidArgument` for an API-key login |
| `discover_runtime_logins` | Operator | optional `harborId` | Untracked login locations on the Admiral host or a Harbor, ready to adopt (read-only) |

Errors carry a stable `Code`: `RuntimeLoginMismatch` (`InvalidArgument`: runtime or host change while captains are bound,
or a replacement that does not fit them), `RuntimeLoginInUse` (`Conflict`: delete with bound captains and no option; the
message names them), `RuntimeLoginBusy` (`Conflict`: a change that needs the login idle while missions run),
`DuplicateEntity` (`Conflict`: name taken for the host and runtime), `RuntimeLoginOperationsUnavailable`
(`Unavailable`: this Admiral has no host-side login operations, or the tools are not registered) and
`RuntimeLoginUnavailable` (`Unavailable`: the login's host cannot be reached).

```json
{ "name": "create_runtime_login", "arguments": { "name": "Personal", "runtime": "ClaudeCode", "configDirectory": "~/.armada/logins/personal" } }
```

### Captain targets

`dispatch` (per mission and voyage-wide), `create_mission`, pipeline stages and
`preview_captain_selection` take a `captainTarget` object:

| Field | Description |
|---|---|
| `kind` | `Captain` (needs `captainId`), `Login` (needs `loginId`: any captain on that login) or `Runtime` (needs `runtime`, optional `model`: any captain of that runtime) |
| `captainId`, `loginId`, `runtime`, `model` | The matching fields for the kind; a field the kind does not use, or a missing required one, is `InvalidArgument` |
| `strategy` | `FirstAvailable`, `MostRemainingAllowance` (shown as Lowest usage, measured per login), `MostUsedAllowance` (shown as Drain one login first) or (1.7.0) `Fastest` (the lowest observed stage duration for the employee; captains without enough completed stages of it come after); omit for the server setting |
| `strict` | Wait for a matching captain instead of falling back (default false) |

```json
{ "kind": "Runtime", "runtime": "ClaudeCode", "strategy": "MostRemainingAllowance" }
```

A `Captain` or `Login` target whose id does not name a captain or runtime login in the caller's tenant is
`InvalidArgument` with a message naming the field and the id (for example `captainTarget.LoginId: runtime login
'rlg_x' was not found in this tenant.`), and nothing is stored. The same check applies on create and update to
employee `captainPriorities` and `ladder` matchers (`captainId`, `loginId`), pipeline stage targets and
`dispatch` `captainAssignments` rows.

## Memory

Durable agent memory. The Technical Writer (duty Record) uses these tools to persist and consolidate what a voyage produced; other employees use `search_memory` to recall it. Memories are classified as **Episodic** (what happened), **Semantic** (standalone facts), or **Procedural** (how-to). Working memory is never stored. All memory tools are scoped to the authenticated caller.

Since 2.0.0 the same tools read and write an employee's notes as well (`memoryScope` `Employee`, `Team` or `Organization`;
see [EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md)). A run writes only its own notes and may leave `employee` out; it searches the
tenant memories it could read in 1.x plus every note its employee reads. A refusal carries `code` `MemoryNotAllowed`,
`MemoryPrivateConversation` (`Forbidden`), `MemoryVersionConflict` or `MemoryPinLimit` (`Conflict`).

### search_memory

Search memories (use before writing, to consolidate against existing ones). Ordered by salience, newest first.

- `search` (string) - substring across content, topic, tags
- `type` (string) - `Episodic`, `Semantic`, or `Procedural`
- `topic` (string) - exact topic/grouping
- `vesselId` (string) - associated or originating vessel
- `memoryScope` (string) - `Tenant`, `Employee`, `Team`, or `Organization`
- `pinned` (boolean) - only pinned (true) or unpinned (false) notes
- `employee` (string) - for a person: the employee (id or name) whose notes, and what it reads, to search; ignored for a run
- `maxResults` (integer), `skip`, `continuationToken`

Returns a paged `EnumerationResult` of memories.

### get_memory

Read one memory (full content). Args: `memoryId` (required).

### create_memory

Create a memory, or update it in place when a memory with the same `key` already exists (idempotent consolidation). Args: `content` (required); optional `type` (default `Semantic`), `topic`, `key`, `summary`, `salience` (0.0-1.0, default 0.5), `tags` (at most 256; more is `InvalidArgument` with `code` `CollectionLimitExceeded`), `sourceKind`, `sourceVoyageId`, `sourceMissionId`, `sourceVesselId`, `sourceDetail`, `vesselId`, `scope`. For a note: `memoryScope` (`Tenant` when omitted, a 1.x memory;
`Employee`, `Team` for a manager, `Organization` for the root), `employee` (the owner; a run's own employee when omitted),
`pinned`, `fromUntrusted`, and `expectedVersion` to replace a keyed note only at the version read.

### update_memory

Update an existing memory by id; only supplied fields change; increments `version`. Args: `memoryId` (required), then any of `type`, `topic`, `key`, `summary`, `content`, `salience`, `tags`, `vesselId`, `sourceDetail`, `scope`, `pinned`, `fromUntrusted`, `expectedVersion`. `expectedVersion` is required for a note, and a note that changed since is refused with `MemoryVersionConflict`; for a tenant memory it is checked when given.

### delete_memory

Delete a memory that has become stale or is no longer relevant. Args: `memoryId` (required).

---

## Triggers

Added in 2.0.0. `create_trigger`, `update_trigger`, `delete_trigger` and `test_trigger` exist so that an employee can ask
for a trigger: no authority kind covers one, so an employee's call becomes a proposal that a person approves, and the
card shows the address, the target and the authority the trigger would carry. A person's own token is refused with
`PersonOnly`, as on REST. `enumerate` lists `triggers` (filters `employeeId`, `status` `Enabled` or `Disabled`) and
`trigger_fires` (`triggerId` required, `status` an outcome); a fire's summary and payload are wrapped as outside text. A trigger that
dispatches takes `pipeline`, or `workEmployee` and `workDuty` for who does the work
([TRIGGERS.md](TRIGGERS.md#who-does-the-work)).

## Freezes and Lineages

Added in 2.0.0. `freeze` with `cancel` takes the place of `stop_all`. The rules are in
[FREEZES.md](FREEZES.md) and [GUARDS.md](GUARDS.md).

### freeze

Hold an employee, subtree, lineage, tenant or the server until a person releases the freeze. A person may freeze an executive
whose office they belong to and anything under it; a tenant admin the tenant; an employee's run only the employees below it.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `scope` | string | Yes | `Employee`, `Subtree`, `Lineage`, `Tenant` or `Server` (global admin) |
| `scopeId` | string | With the first three scopes | Employee or lineage ID |
| `tenantId` | string | No | Another tenant, with scope `Tenant` (global admin) |
| `reason` | string | Yes | Why; shown to everyone it holds |
| `cancel` | boolean | No | Also stop what runs now (default false). Its missions end `Cancelled`, with what they did kept on their branches |

**Response:** the `Freeze`, the `Work` it holds, and `Failures`, the stops that were not confirmed.

### preview_freeze

Takes `scope`, `scopeId` and `tenantId`. Lists the work a freeze would hold, and the running work that `cancel` would stop.
Changes nothing.

### unfreeze

| Parameter | Type | Required | Description |
|---|---|---|---|
| `freezeId` | string | Yes | Freeze ID (`frz_` prefix) |
| `reason` | string | No | Why |
| `action` | string | No | `Release` (default) or `CloseLineage`. For a guard's freeze, which only a signed-in person settles |
| `limit` | integer | No | A higher limit for the lineage. For a guard's freeze, which only a signed-in person settles |

Releases a freeze, and the work it held starts again. It takes an approver of the frozen scope: the owner of its executive,
a member of its office who may approve, or a tenant admin; a global admin for a freeze of the server. Anyone else gets
`Forbidden` with a message that names the executive whose approvers may. A run or the captain of an executive gets `Code` `PersonOnly`,
and so does every token for a freeze that a guard placed, since MCP takes no session.

### explain_guard

| Parameter | Type | Required | Description |
|---|---|---|---|
| `guard` | string | No | One guard, for example `HopLimit`: the `Guard` of a `GuardTripped` refusal. None for all |
| `employeeId` | string | No | Employee, by ID or name. A run that names neither an employee nor a lineage asks about itself |
| `lineageId` | string | No | Lineage ID (`lin_` prefix) |

Returns, for each guard, the limits that apply, where each comes from, how much is used, what the guard does and what to do
instead. Changing a limit and releasing a guard's freeze have no tool: both are a person's acts.

### get_lineage

Takes `lineageId` (required, `lin_` prefix). Returns the lineage with the totals of its root, its missions, the lineages it
caused, the freeze that holds it and its guard events.

### Standing orders

`create_standing_order`, `update_standing_order`, `pause_standing_order`, `resume_standing_order` and
`wake_standing_order` set and act on standing orders, with the fields of `POST /api/v1/standing-orders` and a
`standingOrderId`. A `Dispatch` order takes `pipeline`, or `workEmployee` and `workDuty` for who does the work
([STANDING_ORDERS.md](STANDING_ORDERS.md#who-does-the-work)). An employee's run may set its own orders, and orders of the employees below it with a retune.
`armada_submit_wake_outcome` is for the turn of a wake only: `outcome` (`Quiet`, `Acted`, `Attention`, `Escalated`,
`Failed`), `summary`, `condition` (Attention and Escalated), and optionally `wakeId`, `nextWakeMinutes` or `nextWakeUtc`.
`schedule_wake` has the calling employee woken once, 1 minute to 30 days from now, with a `note` to itself and either
`afterMinutes` or `atUtc`; `forPerson` says whether a person asked for the check, and so always gets the
reply, or it is the employee's own idea. `cancel_wake` cancels one of its own that still waits. After three `Quiet` ones in a row in a
conversation the time is moved later: `dueUtc` in the answer is the actual time, and `summary` says so
([backoff](STANDING_ORDERS.md#one-time-wakes)). `enumerate` of `wakes` with the status
`Waiting` lists them.
A second outcome, or one from another run, answers `WakeOutcomeRefused`. `enumerate` takes `standing_orders` and `wakes`.
See [STANDING_ORDERS.md](STANDING_ORDERS.md).

### assign_work

For the run of an employee only. Assigns work to one of the caller's direct reports and returns the task (`tsk_` prefix).
See [AGENT_TASKS.md](AGENT_TASKS.md).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `employee` | string | This or `employees` | The direct report, by id or name |
| `employees` | string[] | This or `employee` | Several direct reports: one task each, joined by `join` |
| `join` | string | No | `All` (default), `Any` or `Quorum`; only with `employees` |
| `quorum` | integer | For `Quorum` | How many reports must complete |
| `timeLimitMinutes` | integer | No | When the fan-out gives up, 1 to 10080; default 1440 |
| `kind` | string | Yes | `Question`, `Objective`, `Mission` or `Voyage` |
| `title` | string | No | Short title; defaults to the first line of `instructions` |
| `instructions` | string | For `Question` and `Mission` | What to do or answer |
| `objectiveId` | string | For `Objective` | The objective (`obj_` prefix) |
| `vesselId` | string | For `Mission` and `Voyage` | The vessel (`vsl_` prefix) |
| `pipeline` | string | No | Pipeline id or name for a `Voyage` |

A `Mission` or a `Voyage` is dispatched at once and needs the caller's `Dispatch` authority: without it the answer is
`Forbidden` with `Code` `AuthorityRequired` and the authority detail. A `Question` or an `Objective` goes to an employee that
runs turns (the `Manage` duty, or an office). Someone who is not a direct report gets `Code` `NotDirectReport`, and an
assignment nested deeper than `guards.delegationDepth`, or one naming more reports than `guards.fanOutWidth`, gets
`GuardTripped`. With `employees` the answer is `fanOut` and `tasks`. It takes an `idempotencyKey`.

### consult_employee

For the run of an employee only. Asks another employee a question and waits for the answer. See
[CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `employee` | string | Yes | Whom to ask, by id, name or handle |
| `question` | string | Yes | At most 8,000 characters |
| `references` | string[] | No | Ids, branches and file paths it is about, at most 20 |

Returns `Consult` (`cns_` prefix) and a `Message` in words. A `Consult` that is still `Queued` or `Running` is answered
later. It takes an `idempotencyKey`. Refused with `NoLine`, `ConsultUnsupported`, `Frozen` or `GuardTripped` (`Guard`,
`Limit`, `Used`).

### get_consult

Takes `consultId` (required, `cns_` prefix). Returns the consult with its answer. The list is `enumerate` with
`entityType: "consults"`.

### send_message

For the run of an employee only; a person uses the REST API or the CLI. Sends a message to other employees, or answers a
thread.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `to` | string[] | For a new thread | Employees by id, name or handle, at most 20 |
| `messageThreadId` | string | No | The thread it answers (`mth_` prefix) |
| `subject` | string | No | Subject of a new thread; defaults to the first line of `body` |
| `body` | string | Yes | At most 16,000 characters |
| `urgency` | string | No | `Normal` (default) or `Urgent` |

Returns the message with its thread and recipients. It takes an `idempotencyKey`. Refused with `Frozen`, `NoLine`,
`ThreadClosed` or `GuardTripped`. The lists are `enumerate` with `entityType: "messages"` (filter `messageThreadId`) and
`"message_threads"`.


### escalate

For the run of an employee only. Asks the level above and returns the escalation (`esc_` prefix). In a conversation, use
[`ask_user`](#ask_user) for what the person there should answer. A run with `blocking` ends,
and its mission waits for the answer. See [ESCALATIONS.md](ESCALATIONS.md).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `question` | string | Yes | The question |
| `context` | string | No | What is known, what was tried, and what depends on the answer |
| `options` | array | No | Two to six objects with `label` and `detail` |
| `recommendation` | integer | With `options` | Number of the option recommended, from 1 |
| `severity` | string | No | `Normal`, `High` or `Critical` |
| `blocking` | boolean | No | Whether the work waits |
| `language` | string | No | Language of the question, `en` by default |

### get_escalation

Takes `escalationId` (required, `esc_` prefix). Returns the escalation with its steps. The list is `enumerate` with
`entityType: "escalations"`.

### answer_escalation

For the run of the employee that holds the escalation. Takes `escalationId`, and `option` (from 1), `answer`, or both. With `passUp` it goes to the
next level instead: `reason` is then required, and `question`, `options`, `recommendation` and `language` replace the old ones.
One that reached a person gets `Code` `PersonOnly`: a person answers it signed in, over REST or in Needs You.

### get_dispute

Takes `findingId` (required, `fnd_` prefix). Returns the dispute with both positions. The list is `enumerate` with
`entityType: "disputes"`.

### decide_dispute

For the run of the employee that holds the dispute. Takes `findingId`, `decision` (`Uphold`, `Overrule`, `AmendPlan`, `AmendSpecification` or
`Escalate`) and `reason`, all required. A decided dispute answers `DisputeDecided`.

### get_agent_task

Takes `taskId` (required, `tsk_` prefix). Returns the task with its history. The list is `enumerate` with
`entityType: "agent_tasks"`.

### read_incoming

For the run of an employee only. Returns one page of its inbox: open items, urgent first and then oldest, or with `state`
the `Pending`, `Delivered` or `Done` ones. Takes `employee` (a direct report's inbox, for a manager), `state`, `kind`,
`urgency`, `maxResults` (1 to 100, default 25), `skip` and `continuationToken`. A run's prompt carries at most 50 items; the rest are read here.
See [REPORTS_AND_BRIEFS.md](REPORTS_AND_BRIEFS.md).

### ack_incoming_item

For the run of an employee only. Takes `itemId` (required, `eib_` prefix) and marks the item `Done` with the outcome
`Acknowledged`, so no later run is handed it.

### file_report

For the run of an employee only. Files a report and returns it (`rpt_` prefix). Takes `kind` (`Status`, `Incident`,
`Decision`, `Handoff`, `Brief`), `health`, `audience` (`Manager`, `Chain`, `Owner`), `title` (required), `body`, `metrics`,
`issues`, `decisions` and `wakeId`. Only a root executive files a `Brief`, which Armada opens with counted figures. It takes
an `idempotencyKey`.

### get_report

Takes `reportId` (required). Returns the report if the caller may read it. The list is `enumerate` with
`entityType: "reports"`.

### create_notification_endpoint, update_notification_endpoint, delete_notification_endpoint, test_notification_endpoint

For tenant admins; an executive's call becomes a proposal. `create_notification_endpoint` takes `name`, `url`, `events`,
`minSeverity`, `credentialSecret` (a vault secret by id or name), `cooldownSeconds` and `active`, and returns the endpoint
with its signing secret, once. `update_notification_endpoint` takes `endpointId` and the fields that change, and
`rotateSecret`. `delete_notification_endpoint` and `test_notification_endpoint` take `endpointId`. The list is `enumerate`
with `entityType: "notification_endpoints"`. See [NOTIFICATIONS.md](NOTIFICATIONS.md).

### file_finding

For the run of an employee. Raises a finding about what the run works from and returns it (`fnd_` prefix). It goes to whoever
made it. Reviewers report defects in the work they review in their verdict or result instead. The states and answers are in
[REST_API.md](REST_API.md#findings).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `subjectKind` | string | Yes | `Change`, `Plan`, `Specification`, `Instructions`, `Report` or `Release` |
| `scenario` | string | Yes | The situation, the requirement it breaks, and the expected and actual behavior |
| `severity` | string | No | `Blocking` (default) or `NonBlocking` |
| `requiredFix` | string | No | The correction asked for |
| `evidence` | string | No | What shows it |
| `missionId` | string | No | Mission that made what it is about. Defaults to the plan, specification or work the run builds on |
| `slice` | int | No | Slice of the plan, from 1. Defaults to the slice the run builds |
| `artifactId` | string | No | Artifact it is about; the release id for `Release` |
| `file`, `line` | string, int | No | Affected place |

A blocking finding about a plan holds the slices that build on it and starts an amendment run of the planner.

### dispose_finding

Answers a finding addressed to the caller. Returns the finding.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `findingId` | string | Yes | Finding (`fnd_` prefix) |
| `disposition` | string | Yes | `Fixed`, `Rejected`, `Deferred` or `Duplicate` |
| `reason` | string | Unless `Fixed` | Why |
| `commitHash` | string | For `Fixed` on a change | The commit that fixes it |
| `objectiveId` | string | No | For `Deferred`: the objective that holds it. Left out, one is created |
| `duplicateOfFindingId` | string | For `Duplicate` | The finding that says the same |

An employee answers a plan finding as `Fixed` only through `armada_amend_plan`.

### verify_finding

Checks the answer to a finding the caller raised. `Verified` closes it. `Reopened` needs `evidence`, and reopening a rejected
finding, or a blocking one that was deferred, makes it a dispute.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `findingId` | string | Yes | Finding (`fnd_` prefix) |
| `result` | string | Yes | `Verified` or `Reopened` |
| `evidence` | string | For `Reopened` | What was checked |

### armada_amend_plan

For the planner's amendment run of one finding only. Changes slices that have not started and answers the finding as `Fixed`;
the slices that waited go on.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `findingId` | string | Yes | The finding the run answers (`fnd_` prefix) |
| `reason` | string | Yes | What was wrong with the plan and what the change does about it |
| `changes` | array | Yes | `{slice, title, description, ownedPaths, readsPaths}`, one for each slice; only `slice` is required, and what is left out stays |

**Response:** `Finding` and `ChangedMissionIds`.

---

## Hiring

Added in 2.0.0. The rules are in [HIRING.md](HIRING.md). `create_employee` is for people only; an employee's run hires
with `hire_employee`.

### hire_employee

Hire an employee. Takes the fields of `HireRequest` in camel case: `name` (required), `templateId` (id or name),
`title`, `description`, `duties`, `instructions` or `promptTemplateName`, `parentEmployeeId`, `defaultCaptainId`, `captainPriorities`, `authority` and
`reason`. A run needs `Hire` authority over the manager, hires under itself or below it, and grants at most what it
holds. Past the `headcount` or `hireRate` guard, or without the authority in a conversation, the hire becomes a hire
request (`outcome` `Requested`, with `hireRequestId`); past `treeDepth` or `span` it is refused (`Conflict`, `Code`
`GuardTripped`).

**Response:** a `HireResult`: `outcome`, `employee`, `revision`, `authority`, `hireRequestId`, `guard`, `message`.

### preview_hire

Takes the same arguments and returns a `HirePreview`: the employee as it would be stored, each authority item as asked and
as granted, every hire guard with its limit and count, and the outcome. Changes nothing.

`enumerate` lists `employee_templates` (filters `source`, `duty`, dates), `employee_template_library` and `hire_requests`
(filters `employeeId`, `status`).

---

## Publishing

Added in 2.0.0. The rules are in [PUBLISHING.md](PUBLISHING.md). An employee's call needs the authority named below and becomes a
proposal without it. No tool of this section returns a secret value. `enumerate` lists `registries`, `publish_intents`, `propagations` and `outward_posts` (filters `status`, `vesselId`,
`employeeId`, `releaseId`, dates; `outward_posts` also `missionId`).

| Tool | Arguments | Authority |
|---|---|---|
| `post_outward` | `kind`, `vesselId`, `target`, `text` (required), `releaseId` | `PostOutward` on the channel |
| `post_to_chat` | `channel`, `text` (required), `mention`, `to`, `replyTo` (a post `cho_`, or a message `che_` it was woken for, in the same channel) | `UseChat` for the channel, `PostOutward` where people from outside read it ([CHAT.md](CHAT.md#employees-write-first)) |
| `open_dependent_updates` | `releaseId` (required), `packages` | `Dispatch` for any vessel |
| `start_release_workflow` | `vesselId`, `releaseId` (required) | `Publish` |
| `preview_release` | `vesselId` (required), `employeeId` | None. Starts nothing |
| `propose_version` | `releaseId`, `version`, `reason` (required) | The release's employee, while the version is open |
| `check_published` | `registryId`, `package`, `version` (required) | None |
| `claim_publish_intent` | `releaseId` (required) | The release's Publish stage |
| `publish_package` | `intentId` (required) | The Publish stage of a brokered registry. Every condition is checked first |
| `armada_submit_release` | `version`, `summary` (required), `versionReason`, `notes`, `artifacts`, `evidence` | A Release stage. Its claims are not proof: Armada asks the registry |
| `propose_withdrawal` | `releaseId`, `reason` (required) | None. A person decides |
| `add_registry`, `update_registry`, `remove_registry` | `name`, `kind`, `url`; or `registryId` (required) | A tenant admin's harness |
| `probe_registry` | `registryId` (required) | A person's harness |

No tool starts or approves a release. Those are a person's acts.

Chat is read with `enumerate` (`chat_connections`, `chat_links`, `chat_people`, `chat_posts`) and written with `post_to_chat`. No tool
connects Slack or Teams, links a channel or links a chat account: those acts stay with a signed-in person, and MCP takes no session
([CHAT.md](CHAT.md#over-mcp)).

---

## Tool Servers

Added in 2.0.0. The fields and rules are in [TOOL_SERVERS.md](TOOL_SERVERS.md). Each tool needs a tenant admin; a call from an
employee's run becomes a proposal. `enumerate` lists `tool_servers` (filters `status`, dates).

| Tool | Arguments |
|---|---|
| `register_tool_server` | `name`, `transport`, `effectClass` (required), `description`, `command`, `arguments`, `url`, `environment`, `headers`, `allowedTools`, `hosts` |
| `update_tool_server` | `toolServerId` (id or name) and the fields that change |
| `remove_tool_server`, `probe_tool_server` | `toolServerId` |
| `grant_tool_server`, `revoke_tool_server_grant` | `employeeId`, `toolServerId` |

`armada_submit_report` and `armada_submit_triage` submit the result of a `Research` and a `Triage` stage. Only that stage's
own run can call them; see [DUTIES.md](DUTIES.md#duties-without-code).

---

## CLI Permissions

CLI tool permissions govern a CLI captain's own tools (shell commands, web fetches, file tools outside the accepted
edits), not Armada's MCP tools. Under the `ApproveInArmada` policy a Claude Code or Mux (1.5.0 or later) captain sends each permission prompt to
`cli_permission_prompt`, which creates a CLI permission request (`cpr_`) that an approver allows or denies; a matching
rule (`cpl_`) decides without asking. The REST equivalents, the request and rule shapes, the rule syntax, and the
access rules are in [REST_API.md](REST_API.md#cli-permissions); the policy resolution and per-runtime flags are in
[CAPTAINS.md](CAPTAINS.md#cli-tool-permissions). Errors are `McpToolError`s: `NotFound` (missing, or not visible to the
caller), `Forbidden` (the caller may not act), `InvalidArgument` (bad enum value or rule pattern), `Conflict` (the
request is no longer pending).

Who may call what:

| Tool | Caller |
|---|---|
| `cli_permission_prompt` | Only a captain with its own run token; every other caller gets `Forbidden` |
| `enumerate` (`cli_permission_requests`), `get_cli_permission_request` | Any authenticated person: global admins see every request, tenant admins their tenant, other users requests from their own conversations and missions. Captain sessions get an empty page (and `NotFound` by id) |
| `decide_cli_permission_request` | A global admin, a tenant admin of the request's tenant, or the owner when `Permissions.AllowOwnerApproval` is true; `AllowAndRemember` needs an admin. Needs a harness token that its owner lent the approval: run tokens and other tokens get `Forbidden`, so a captain can never approve its own prompt |
| `enumerate` (`cli_permission_rules`) | Any authenticated person (the caller's tenant plus rules for every tenant; captain sessions get an empty page) |
| `create_cli_permission_rule`, `update_cli_permission_rule`, `delete_cli_permission_rule` | TenantAdmin: global admins (any tenant, or every tenant), tenant admins (their own tenant) |
| `set_captain_cli_permission_policy` | TenantAdmin: a global admin or a tenant admin of the captain's tenant; never a captain session |
| `set_employee_cli_permission_policy` | TenantAdmin: a global admin or a tenant admin of the employee's tenant; never a captain session |

In a conversation, `cli_permission_prompt` bypasses the proposal gate (an approver answers it instead), the readers
(`enumerate` and `get_cli_permission_request`) run like other read-only tools, and the decide, rule, and policy tools are refused outright with `Forbidden`
(never proposed), so a captain cannot get its own prompts approved through a proposal.

### cli_permission_prompt

The permission prompt tool for CLI captains: the target of Claude Code's `--permission-prompt-tool
mcp__armada__cli_permission_prompt`. Armada adds that flag itself on `ApproveInArmada` launches; people never call this
tool.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `tool_name` | string | Yes | Tool that needs permission (for example `Bash`); at most 256 characters |
| `input` | object | Yes | The tool's input as the CLI sent it |
| `tool_use_id` | string | No | Tool use identifier |

The call resolves the session (the conversation, checked against the token's owner, or the mission with its voyage,
vessel, and dock) and evaluates the applicable rules (the tenant's `Global` rules and rules for every tenant, the
mission's `Vessel` rules, the captain's `Captain` rules, the employee's `Employee` rules). A matching deny rule denies and a matching allow rule allows
at once; both are recorded. Otherwise a `Pending` request is stored (input redacted), a `CliPermission` card is posted
when the session is a conversation, `cli_permission.requested` is announced, and the call waits until an approver
decides, `Permissions.PromptParkSeconds` pass (the run is stopped with its work kept and the request stays open; a run dispatched with `Approve` is allowed instead), the turn or mission ends (`Cancelled`), or the caller
cancels the call (`Cancelled` at once: the server cancels the tool's handler when the client sends
`notifications/cancelled` for it, as Claude Code does when a tool call is interrupted). A connection that drops without a
cancel is resolved when the turn or mission ends, or is parked. The same call made again after an answer gets that answer.

**Response:** the answer in the shape Claude Code reads from the tool result text. Allowed (the original input,
unchanged):

```json
{ "behavior": "allow", "updatedInput": { "command": "npm test", "description": "Run the tests" } }
```

Denied (by an approver, a rule, or cancellation), and the text of a call whose run is being stopped to wait:

```json
{ "behavior": "deny", "message": "An approver in Armada denied this Bash call (cpr_abc123). Reason: not on this branch. Do not retry the same call; continue without it or explain what you need." }
```

A session whose mission or conversation no longer exists gets `NotFound`.

### get_cli_permission_request

| Parameter | Type | Required | Description |
|---|---|---|---|
| `requestId` | string | Yes | Request ID (`cpr_`) |

**Response:** the [CliPermissionRequest](REST_API.md#clipermissionrequest).

### decide_cli_permission_request

Allow once, allow and remember, or deny a pending request; the waiting captain continues with the answer, and a run that was stopped to wait starts again with it.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `requestId` | string | Yes | Request ID (`cpr_`) |
| `decision` | string | Yes | `AllowOnce`, `AllowAndRemember` (admins; also stores an allow rule), `AllowForConversation` (the admin owner of the conversation; also sets the conversation to `Bypass`), or `Deny` |
| `message` | string | No | Returned to the captain with a denial; recorded with an allow |
| `rulePattern` | string | No | Rule for `AllowAndRemember`, for example `Bash(git status:*)`; defaults to the request's `SuggestedRule` |
| `ruleScope` | string | No | `Global`, `Vessel`, `Captain`, or `Employee` (default `Captain`) for that rule |

**Response:** the decided CliPermissionRequest. `Conflict` when it is no longer pending.

### create_cli_permission_rule

| Parameter | Type | Required | Description |
|---|---|---|---|
| `pattern` | string | Yes | Rule in Claude Code permission rule syntax, for example `Bash(npm run test:*)`, `WebFetch(domain:example.com)`, `Edit(src/**)` |
| `action` | string | Yes | `Allow` or `Deny` (deny rules win) |
| `scope` | string | No | `Global` (default; every captain of the tenant), `Vessel`, `Captain`, or `Employee` |
| `vesselId` | string | Vessel | Vessel for a `Vessel` rule |
| `captainId` | string | Captain | Captain for a `Captain` rule |
| `employeeId` | string | Employee | Employee for an `Employee` rule |
| `tenantId` | string | No | Tenant for a `Global` rule (global admins); omit for every tenant. A tenant admin's rules always belong to their tenant |
| `description` | string | No | Optional note |

A vessel, captain or employee outside the caller's scope answers `NotFound`. **Response:** the created
[CliPermissionRule](REST_API.md#clipermissionrule).

### update_cli_permission_rule

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ruleId` | string | Yes | Rule ID (`cpl_`) |
| `pattern` | string | Yes | Rule pattern |
| `action` | string | Yes | `Allow` or `Deny` |
| `description` | string | No | Optional note (omit to clear) |

Scope and target cannot change (delete and recreate). Rules for every tenant need a global admin. **Response:** the
updated CliPermissionRule.

### delete_cli_permission_rule

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ruleId` | string | Yes | Rule ID (`cpl_`) |

**Response:** `{ "deleted": true, "ruleId": "cpl_..." }`.

### set_captain_cli_permission_policy

Set or clear a captain's CLI tool permission policy. `Bypass` runs the CLI with its permission-bypass flag (for example
`--dangerously-skip-permissions`): the captain can run any command as the Admiral's user. For turns a captain-level
`Bypass` applies only when `Permissions.TurnDefaultPolicy` is `Bypass`. The policy of the employee that runs on the
captain wins over it.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `captainId` | string | Yes | Captain ID (`cpt_`) |
| `policy` | string | No | `Refuse`, `ApproveInArmada`, or `Bypass`; omit to clear (inherit) |

**Response:** the [Captain](REST_API.md#captain) with `CliPermissionPolicy`.

### set_employee_cli_permission_policy

Set or clear an employee's CLI tool permission policy. It wins over the policy of the captain the employee runs on.
`Bypass` runs the CLI with its permission-bypass flag.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `employeeId` | string | Yes | Employee ID (`emp_`) |
| `policy` | string | No | `Refuse`, `ApproveInArmada`, or `Bypass`; omit to inherit the captain's policy, then the server default |

**Response:** the updated [Employee](#employee).

---

## Stage Outcomes

A stage outcome (`sto_`) records one stage attempt: who ran it, what was observed, what Armada did next, and the
suspected cause of a shortfall, assigned by the first enabled failure-cause rule (`fcr_`) that matches or by a person.
The REST equivalents, the outcome and rule shapes, the match semantics, and the built-in rules are in
[REST_API.md](REST_API.md#stage-outcomes-and-failure-cause-rules); the tools enforce the same access rules through the
same service. Errors are `McpToolError`s: `NotFound` (missing, or another tenant's), `Forbidden` (the caller may not
act, or a captain session), `InvalidArgument` (bad enum value, date, or an invalid rule: no name, a name over 200
characters, no criterion, cause `None`, or an invalid `textPattern`), `Conflict` (a duplicate rule name, or drafting
from an outcome without a cause).
A run of an employee cannot read these records (`Forbidden`), and a change that an executive asks for in a conversation
waits as a proposal for a person.

| Tool | Caller |
|---|---|
| `list_stage_outcomes`, `get_stage_outcome`, `classify_stage_outcome`, `draft_failure_cause_rule` | Any authenticated person: global admins every tenant, everyone else their own tenant |
| `reclassify_stage_outcomes` | TenantAdmin: global admins (any tenant, or every tenant), tenant admins (their own tenant) |
| `list_failure_cause_rules`, `get_failure_cause_rule` | Any authenticated person (the caller's tenant plus rules for every tenant; global admins see all) |
| `create_failure_cause_rule`, `update_failure_cause_rule`, `delete_failure_cause_rule` | Any authenticated person for their tenant's rules; rules for every tenant and built-in rules need a global admin |

### list_stage_outcomes

| Parameter | Type | Required | Description |
|---|---|---|---|
| `tenantId` | string | No | Tenant filter (global admins only; ignored otherwise) |
| `missionId`, `voyageId`, `vesselId`, `captainId` | string | No | Filters |
| `employee`, `model` | string | No | Exact, case-insensitive |
| `duty` | string | No | Only stages of this duty |
| `suspectedCause` | string | No | `Protocol`, `InstructionFollowing`, `ToolUse`, `Context`, `Capability`, `NotTheModel`, `Unknown`, `Mixed`, `OwnershipViolation`, or `None` |
| `causeSource` | string | No | `None`, `Rule`, `Judge`, or `Manual` |
| `disposition` | string | No | `Completed`, `Relaunched`, `OutputRepair`, `TieredUp`, `Failed`, `Interrupted`, `Cancelled`, or `Pending` |
| `isEvaluation` | boolean | No | Evaluation attempts only (true) or production only (false) |
| `fromUtc`, `toUtc` | string | No | Ended at or after / before (ISO 8601 UTC) |
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 25) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `EnumerationResult<StageOutcome>` (`objects`, `totalRecords`, `continuationToken`), newest first.

### get_stage_outcome

| Parameter | Type | Required | Description |
|---|---|---|---|
| `outcomeId` | string | Yes | Outcome ID (`sto_`) |

**Response:** the StageOutcome.

### classify_stage_outcome

| Parameter | Type | Required | Description |
|---|---|---|---|
| `outcomeId` | string | Yes | Outcome ID (`sto_`) |
| `cause` | string | No | The cause to set by hand (any cause except `None`); omit to clear the manual cause and re-apply the rules |
| `note` | string | No | Evidence (at most 2000 characters kept) |

**Response:** the updated StageOutcome (`causeSource` `Manual` and `classifiedByUserId` the caller when a cause was set).

### reclassify_stage_outcomes

Takes the `list_stage_outcomes` filters (paging ignored) and re-applies the enabled rules to every match; outcomes
classified by hand are left alone. **Response:** `{ "examined": 12, "changed": 3, "skippedManual": 1 }`.

### draft_failure_cause_rule

| Parameter | Type | Required | Description |
|---|---|---|---|
| `outcomeId` | string | Yes | Outcome ID (`sto_`) |

**Response:** an unsaved FailureCauseRule with the outcome's cause and tenant, priority 5, and a match on its failure
kind, runtime failure kind, stage-check status and reason, disposition, and employee. Nothing is stored; edit it and pass
it to `create_failure_cause_rule`. `Conflict` when the outcome's cause is `None`.

### list_failure_cause_rules

| Parameter | Type | Required | Description |
|---|---|---|---|
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 100) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `EnumerationResult<FailureCauseRule>` in evaluation order (priority, then name, then id), built-in rules
included, paged in the database. Each `match` list holds at most 256 entries; `create_failure_cause_rule` and
`update_failure_cause_rule` reject more with `InvalidArgument`, `Code` `CollectionLimitExceeded`.

### get_failure_cause_rule

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ruleId` | string | Yes | Rule ID (`fcr_`) |

### create_failure_cause_rule

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Unique per tenant, at most 200 characters |
| `cause` | string | Yes | Any cause except `None` |
| `match` | object | Yes | `employees`, `runtimes`, `failureKinds`, `runtimeFailureKinds`, `stageCheckStatuses`, `stageCheckReasons`, `dispositions` (string arrays of enum names) and `textPattern` (regular expression); at least one criterion |
| `description` | string | No | What the rule recognizes and why |
| `priority` | integer | No | Evaluation order, lowest first (default 100; built-ins use 10 to 111) |
| `enabled` | boolean | No | Default true |
| `tenantId` | string | No | Global admins: the tenant, or omit for every tenant. Everyone else's rules belong to their tenant |

**Response:** the created FailureCauseRule.

### update_failure_cause_rule

Takes `ruleId` (required) and any of `name`, `description`, `priority`, `enabled`, `cause`, `match`; omitted fields keep
their stored values, and `match` replaces the whole match. Rules for every tenant and built-in rules need a global admin;
an edited built-in is never overwritten by seeding. **Response:** the updated FailureCauseRule.

### delete_failure_cause_rule

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ruleId` | string | Yes | Rule ID (`fcr_`) |

**Response:** `{ "deleted": true, "ruleId": "fcr_...", "isBuiltIn": false }`. A deleted built-in rule is stored again the
next time the Admiral starts; disable it (`enabled` false) to keep it out of classification.

---

## Handoff Artifacts

A handoff artifact (`hoa_`) is the durable, versioned record one stage attempt hands to the next stage: numbered
findings (file, line, severity, required fix), acceptance criteria, required actions, check results (passed, failed,
skipped with a reason, could not run), commit references, protocol lines, the full stage output and the full diff (or
where to regenerate it). Armada stores one per stage attempt when the stage completes, linked to its stage outcome;
`attemptId` names the attempt (mission id and launch time, null on artifacts stored before 1.5.0). At launch the next stage
receives a budgeted rendering of it whose pointer names `get_handoff_artifact` and the artifact id when the captain has
Armada MCP tools, followed by the earlier stages of its chain, newest first. The shapes, the budget and the delivery
order are in
[REST_API.md](REST_API.md#handoff-artifacts); the tools enforce the same access rules through the same service.

| Tool | Caller |
|---|---|
| `get_handoff_artifact`, `list_handoff_artifacts` | Any authenticated person: global admins every tenant, everyone else their own tenant. A captain session (a mission's run token) sees its own voyage, or its own mission and the stage it depends on. Ask sessions get `Forbidden` |

Errors are `McpToolError`s: `NotFound` (missing or out of scope), `Forbidden` (a conversation) and `InvalidArgument`
(arguments that do not parse). A missing required argument is refused by the MCP layer before the tool runs.

### get_handoff_artifact

| Parameter | Type | Required | Description |
|---|---|---|---|
| `artifactId` | string | Yes | Artifact ID (`hoa_`) |

**Response:** the complete HandoffArtifact, with `output` and `diff`. `findings`, `acceptanceCriteria` and
`completionLines` hold at most 256 entries: a longer list keeps its first 255 and ends with a marker entry naming how
many more there were (a `completionLines` marker starts with `[ARMADA:TRUNCATED]`); the full text stays in `output`.
`requiredActions` holds at most 8, `checkResults` at most 1 and `commitReferences` at most 20.

### list_handoff_artifacts

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID (`msn_`) |
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 25) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `EnumerationResult<HandoffArtifact>` (`objects`, `totalRecords`, `continuationToken`), newest first, without
`output` and `diff` (their lengths stay).

## Stage Submissions

A captain submits its stage output as typed JSON instead of (or as well as) marker lines. Each duty has
one submit tool; its `inputSchema` is generated from the submission models, and the call is checked at once with the
same rules the text parsers apply (the review lenses, affected case, Spec Conflict and PASS evidence rules; the report
sections and the block rule of the checking duties; the plan validator). An invalid call stores nothing and returns
`accepted: false` with the errors in order (at most 20, with JSON path, line and position for a wrong type; types are
never coerced), so the model fixes them and calls again in the same run. An accepted call is stored on the mission
attempt; submitting again replaces it.

At completion the latest submission of the attempt is appended to the mission output as a block (an
`[ARMADA:SUBMISSION]` line and an `armada-submission` fence), and every decision about the stage reads it: the plan
that fans out, the verdict that lands or sends work back, the completion line, the verifier block, and the handoff
findings. A submission always wins over a marker line, section or plan block the captain also wrote; the disagreement is
logged. Without a submission, or when a block in the output does not validate, the marker text decides as before.

| Tool | Duty (built-in employee) | Caller |
|---|---|---|
| `armada_submit_plan` | Plan (Principal Architect) | Only the captain of a running mission (`Assigned` or `InProgress`), with that mission's run token; for its own mission only |
| `armada_submit_verdict` | Judge (Code Reviewer) | Same |
| `armada_submit_result` | Build, Test, Lint, ReviewUsability, Specify, Record, Operate, SecurityReview, Document and the other duties with a plain result | Same |
| `armada_submit_report` | Research | Same |
| `armada_submit_triage` | Triage | Same |
| `armada_submit_release` | Release (Release Engineer) | Same |
| `get_mission_submissions` | Any | Any authenticated person, with the handoff artifact access rules |

A call from a caller without a mission's run token, or from a conversation, is `Forbidden`. A tool that does not match
the mission's duty (a Build stage calling `armada_submit_verdict`) returns `accepted: false` naming the right tool. The
`ARMADA_MCP_TOOL_SCOPE` of every duty includes its submit tool. API endpoint captains are offered the same tool natively
(see [CAPTAINS.md](CAPTAINS.md#apiendpoint)).

### armada_submit_plan

The arguments are the plan itself: `contractVersion` (5, or 4 without the slice fields), `requirements`, `decisions` and `missions`, as in the
example and field table of the plan contract. `contractVersion`, `missions`, and each mission's `title` and `description`
are required by the schema; the plan validator checks the rest. Contract v5 adds optional fields to a mission: `duty`,
`employee`, `captainTarget`, `tier`, `estimate` (`files`, `steps`, `contextTokens`) and `verifier`. An error names the slice
and the field, for example `missions[2].estimate`. See [WORK_BREAKDOWN.md](WORK_BREAKDOWN.md).

### armada_submit_verdict

| Parameter | Type | Required | Description |
|---|---|---|---|
| `verdict` | string | Yes | `PASS`, `FAIL`, `NEEDS_REVISION` or `SPEC_CONFLICT` (exact case) |
| `correctness`, `blastRadius`, `sourceFidelity` | string | Yes | The three review lenses |
| `summary` | string | No | One or two sentences explaining the verdict |
| `findings` | array | No | `{file, line, severity, scenario, requiredFix}`; `severity` is `blocking` or `non_blocking`, `scenario` is required. FAIL and NEEDS_REVISION need a blocking finding with a file or a concrete scenario; PASS cannot carry one |
| `specConflict` | string | For SPEC_CONFLICT | The quoted criterion and the evidence it cannot be satisfied as written |
| `verifications` | array | When the instructions list findings the reviewer raised earlier | `{findingId, result, evidence}`; `result` is `Verified` or `Reopened` (2.0.0) |
| `evidence` | object | For PASS | `checksRun` (commands and results) and `inspectedFiles`; a PASS needs a check or an inspected file |

### armada_submit_result

| Parameter | Type | Required | Description |
|---|---|---|---|
| `status` | string | Yes | `complete`, or `blocked` (the duties Test, Lint and ReviewUsability only) |
| `summary` | string | Yes | Brief plain-text summary |
| `sections` | array | Per duty | `{heading, body}`; the report sections the contract of the duty lists (for example Coverage Added, Negative Paths and Residual Risks for Test) |
| `findings` | array | For blocked | As for the verdict; `blocked` needs a blocking finding with a file or a concrete scenario |
| `dispositions` | array | When the instructions list findings to answer | `{findingId, disposition, reason, commit, objectiveId, duplicateOf}`, one for each (2.0.0). A rework or amendment that leaves one out gets one repair, then fails |
| `verifications` | array | When the instructions list findings the stage raised earlier | As for the verdict |
| `evidence` | object | No | `checksRun` and `inspectedFiles` |

**Response (every submit tool):** `StageSubmitResult`: `accepted`, `kind`, `submissionId` (`sbm_`, when accepted), `errors`
and `message`.

### get_mission_submissions

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID (`msn_`) |

**Response:** the mission's `StageSubmission` records, newest first: `id`, `missionId`, `attemptId`, `employee`, `kind`
(`Plan`, `Verdict`, `Result`, `Report`, `Triage`, `Release`), `source` (`Mcp`, or `Native` for an API endpoint captain without MCP access), `submission`
(the typed plan, verdict or result) and `createdUtc`.

## Evaluate

Evaluate runs probe-only mechanical probes (output contract, served context, ASCII and format rules, tool calling,
speed, determinism) against a captain through its own runtime, or against a model endpoint through the API endpoint
runtime, and records a run (`mpr_`) with one result per probe: `Passed`, `Failed`, or `CouldNotRun` with the reason (a
probe a runtime cannot run is never `Failed`). Depth `Quick` (the default) runs only those probes. Depth `Full` adds a
fixture battery run (packs default to those matching the languages of the tenant's repositories; employees default to all
the captain is allowed), then an evaluator captain (default: the highest-tier idle captain of a different model family; a
same-family one only when no other is idle, with a warning in the report) grades the battery attempts that need a
subjective grade and writes strengths and weaknesses from the mechanical counts only. Every count the evaluator cites
must match; a reply that does not parse or cites a wrong count is rejected with the reason and the mechanical report is
kept. The run carries a `report` (per-employee counts, the narrative, evaluator, warnings, `complete`); a complete report
is also recorded as an advisory model profile revision. A cancelled or timed-out Full run ends `Cancelled` with a partial
report marked incomplete and its open battery mission cancelled. Full has its own token budget
(`evaluation.fullRunTokenBudget`) and timeout (`evaluation.fullRunTimeoutMinutes`) and holds the per-inference-host
evaluation slot for its whole run. Runs are tagged as evaluation, never count in stage outcomes, scorecards or alerts,
and change no routing, employee captain lists, prompts or captain settings. The
REST equivalents and the run shape are in [REST_API.md](REST_API.md#evaluate-model-probe-runs); the tools enforce the
same access rules through the same service. Errors are `McpToolError`s: `NotFound` (missing, or another tenant's),
`Forbidden` (not an admin for a captain, a Full Evaluate or a cancel, or a captain session), `InvalidArgument` (not
exactly one id, an unknown depth or status, an unknown pack, an employee the captain is not allowed, a run count outside 1
to 10). A run of an employee cannot read them (`Forbidden`), and an `evaluate_captain` or `cancel_model_probe_run` that an
executive asks for in a conversation waits as a proposal for a person.

| Tool | Caller |
|---|---|
| `evaluate_captain` with `captainId` | Global admin, or a tenant admin of the captain's tenant |
| `evaluate_captain` with `modelEndpointId` | Quick: anyone who can read the endpoint; Full: a global admin or a tenant admin |
| `get_model_probe_run`, `list_model_probe_runs` | Any authenticated person: global admins every tenant, everyone else their own tenant |
| `cancel_model_probe_run` | Global admin, or a tenant admin of the run's tenant |

### evaluate_captain

| Parameter | Type | Required | Description |
|---|---|---|---|
| `captainId` | string | One of | Captain to evaluate (`cpt_`) |
| `modelEndpointId` | string | One of | Model endpoint to evaluate (`mep_`) |
| `depth` | string | No | `Quick` (default) or `Full` |
| `evaluatorCaptainId` | string | No | Full only: evaluator captain (`cpt_`, same tenant); default the highest-tier idle captain of another model family |
| `packs` | string[] | No | Full only: battery packs; default those matching the tenant's repository languages |
| `employees` | string[] | No | Full only: employees to score; default all the captain is allowed |
| `runCount` | integer | No | Full only: runs of each battery task (1-10, default 3) |

**Response:** the queued ModelProbeRun; the probes run in the background. Poll `get_model_probe_run`.

### get_model_probe_run

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Run ID (`mpr_`) |

**Response:** the ModelProbeRun with `results`.

### list_model_probe_runs

| Parameter | Type | Required | Description |
|---|---|---|---|
| `captainId`, `modelEndpointId` | string | No | Filters |
| `status` | string | No | `Queued`, `Running`, `Completed`, `Failed`, or `Cancelled` |
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 25) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `EnumerationResult<ModelProbeRun>` (without results), newest first.

### cancel_model_probe_run

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Run ID (`mpr_`) |

**Response:** the ModelProbeRun after the cancellation (it may still be stopping); a finished run is returned unchanged.

---

## Model Profiles

A model profile (`mdl_`) is the model as served: runtime, provider, model and served context, shared by every captain and
Harbor that runs it. Armada creates profiles when it records a captain's runtime and model (stage outcomes and Quick
Evaluate runs) and sets the captain's `modelProfileId`. Each profile keeps immutable revisions (`mdv_`: runtime version,
model digest, sampling, tool configuration, `compatibleWith`, `firstSeenUtc`); a new runtime major version, model digest
or sampling starts a new revision and a runtime minor or patch release pools into the current one. Profiles are advisory:
they do not set a captain's tier or change routing. `update_model_profile` changes the mutable parts; marking revisions
compatible is REST only ([REST_API.md](REST_API.md#model-profiles)). An executive may read profiles in a conversation, and an update it asks for there waits as a proposal for a person. A mission gets `Forbidden`. Errors are `McpToolError`s: `NotFound` (missing, or another tenant's); a non-integer page argument is refused by the schema before the tool runs.

| Tool | Caller |
|---|---|
| `get_model_profile`, `list_model_profiles`, `get_model_scorecard` | Any authenticated person: global admins every tenant, everyone else their own tenant |

### get_model_profile

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Model profile ID (`mdl_`) |

**Response:** the ModelProfile with `identity`, `capabilities`, `rendering`, `notes` and `revisions` (oldest first).

### list_model_profiles

| Parameter | Type | Required | Description |
|---|---|---|---|
| `runtime`, `provider` | string | No | Filters (case-insensitive) |
| `model` | string | No | Only models whose name contains this text (case-insensitive) |
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 25) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `EnumerationResult<ModelProfile>` (without revisions), newest first.

### update_model_profile

Update the mutable parts of a profile, as `PUT /api/v1/model-profiles/{id}`. A section left out keeps its value; inside
a section, a null value uses the global setting. Admins only (`TenantAdmin`).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Profile ID (`mdl_`) |
| `capabilities` | object | No | `toolsAvailable`, `mcpAvailable` |
| `rendering` | object | No | `template` (`Current`, `Lean`, `Compact`), `repeatContractAtEnd`, `maxFilesPerMission` |
| `recovery` | object | No | `maxResumes` 0-10, `unclassifiedResumes` 0-3, `transientGraceMinutes` 0-120, `judgeReworkRounds` 1-5, `outputRepairAttempts` 0-3, `tierUpAfterResumes` |
| `timeouts` | object | No | `stallThresholdMinutes`, `toolWaitHardLimitMinutes`, `maxRuntimeMinutes`, `firstOutputMinutes` |
| `tiering` | object | No | `tier`: `Economy`, `Standard`, `Premium`, or null to clear. The suggested tier is read-only |
| `notes` | string | No | At most 4000 characters; empty clears |

**Response:** the profile with `effectiveRecovery` and `effectiveTimeouts`.

### get_model_scorecard

The read-only scorecard of one (profile, employee), optionally one vessel, computed from stage outcomes, token usage and
timing. Same rules and shape as `GET /api/v1/model-profiles/{id}/scorecard`
([REST_API.md](REST_API.md#model-scorecard)): revision groups (pooled only when marked compatible), metrics as count of
denominator with a 95% Wilson interval, unavailable metrics with a reason, and the exclusions each attribution rule
applied. The profile is resolved before the other arguments are validated, so another tenant's profile is `NotFound`
and an out-of-range window on a visible profile is `InvalidArgument`.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Model profile ID (`mdl_`) |
| `employee` | string | No | Employee, for example `Software Engineer` (case-insensitive) |
| `duty` | string | No | Only stages of this duty |
| `workspaceKind` | string | No | Only stages that worked in this kind of workspace: `Dock`, `Scratch` or `None` |
| `vesselId` | string | No | Only stages on this vessel |
| `windowDays` | integer | No | Window length in days (1-365, default 30) |
| `windowMissions` | integer | No | Window length in missions (1-500, default 50) |

**Response:** a ModelScorecard (`profileId`, `identity`, `employee`, `windowDays`, `windowMissions`, `windowLimitedBy`,
`windowStartUtc`, `windowEndUtc`, `missions`, `attempts`, `truncated`, `exclusions`, `groups`).

---

## Model Alerts

Scorecard thresholds crossed for a (model profile, revision group, employee, vessel or all vessels, rule), raised as inbox
items (kind `model_alert`) with suggested actions. Same rules, defaults and shapes as REST `/api/v1/model-alerts`
([REST_API.md](REST_API.md#model-alerts)): evaluation reads scorecard data only, alerts are deduplicated per condition and
resolve themselves when the condition no longer holds, and a suggested action changes something only when applied. The
alert is resolved before the other arguments are validated, so another tenant's alert is `NotFound`. An
executive may read alerts in a conversation, and a change it asks for there waits as a proposal for a person. A mission gets
`Forbidden`.

| Tool | Caller |
|---|---|
| `list_model_alerts`, `get_model_alert`, `get_model_alert_thresholds` | Any authenticated person: global admins every tenant, everyone else their own tenant |
| `evaluate_model_alerts`, `apply_model_alert_action`, `ignore_model_alert` | A global admin, or a tenant admin of the alert's tenant (`Forbidden` otherwise) |
| `update_model_alert_thresholds` | Global admins only (the thresholds are server settings) |

### list_model_alerts

| Parameter | Type | Required | Description |
|---|---|---|---|
| `status` | string | No | `Open` or `Resolved` (default both) |
| `profileId` | string | No | Model profile ID (`mdl_`) |
| `employee` | string | No | Employee (case-insensitive) |
| `duty` | string | No | Duty |
| `includeIgnored` | boolean | No | Include alerts hidden by Ignore (default true) |
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 25) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `EnumerationResult<ModelAlert>`, most recently raised first, each with `suggestedActions` and `actions`.

### get_model_alert

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Model alert ID (`mal_`) |

**Response:** the ModelAlert (`rule`, `status`, `title`, `detail`, `count`, `of`, `value`, `threshold`, `revisionGroup`,
`employee`, `vesselId`, `ignoredUntilUtc`, `actions`, `suggestedActions`).

### evaluate_model_alerts

No parameters. Runs one evaluation pass now (a tenant admin's tenant, or every tenant for a global admin).

**Response:** a ModelAlertEvaluation (`pairs`; `targets` with every rule's `state`, counts, threshold and reason, where inactive
rules are `Unavailable` and rules below their minimum `MinimumNotMet`; `raised`, `stillOpen`, `resolved`).

### get_model_alert_thresholds

No parameters. **Response:** `defaults` (every value set) and per-employee `overrides`.

### update_model_alert_thresholds

| Parameter | Type | Required | Description |
|---|---|---|---|
| `defaults` | object | No | `firstPassMinRate`, `firstPassMinMissions`, `tierUpsInARow`, `protocolRepairMaxRate`, `protocolRepairMinAttempts`, `costMedianMultiplier`, `costMinAccepted` (null uses the built-in default) |
| `overrides` | array | No | Per-employee overrides: `employee` plus any of the default fields (null keeps the default) |

**Response:** the stored thresholds. `InvalidArgument` for a value out of range or an employee listed twice.

### apply_model_alert_action

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Model alert ID (`mal_`) |
| `action` | string | Yes | `MoveDown`, `RemoveFromEmployee`, `CompactTemplate` (always unavailable), `Reevaluate` or `Ignore` |
| `days` | integer | No | For `Ignore`: days to hide the alert (1-365, default 7) |

**Response:** a ModelAlertApplyResult (`record`, `alert`). `InvalidArgument` for an unknown or unavailable action.

### ignore_model_alert

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Model alert ID (`mal_`) |
| `days` | integer | No | Days to hide the alert (1-365, default 7) |

**Response:** a ModelAlertApplyResult.

---

## Fixture Battery

The fixture battery runs data-defined packs of fixed tasks (`battery/<pack>/battery-pack.json`; schema in
[battery/README.md](../battery/README.md)) against a captain. Each task goes through real dispatch on the pack's fixture
vessel under the built-in `ModelEvaluation` pipeline, after the fixture is reset, and is graded per its manifest. A task
whose toolchain the Harbor lacks is `CouldNotRun`, never `Failed`. Rubric-graded tasks are `PendingEvaluation` with the
raw output stored. Runs (`bat_`) record the seed, sampling settings, run count, battery version and configuration
revision. Battery voyages and missions are dispatched with `isEvaluation` set, so their stage outcomes are tagged
`IsEvaluation` and never count in production stage outcomes; the flag, not the pipeline, decides the tag. The REST equivalents are in
[REST_API.md](REST_API.md#fixture-battery), and the tools enforce the same rules through the same service.

Errors are `McpToolError`s:

- `NotFound`: missing, or another tenant's captain or run.
- `Forbidden`: not an admin for `run_battery`, or a captain session.
- `InvalidArgument`: no packs, an unknown or malformed pack, a bad run count, or a missing fixture vessel without
  `createFixtureVessel`.

| Tool | Caller |
|---|---|
| `list_battery_packs` | Any authenticated person |
| `run_battery` | Global admin, or a tenant admin of the captain's tenant |
| `run_reviewer_battery` | Global admin or tenant admin, in their own tenant |
| `get_battery_run`, `list_battery_results` | Any authenticated person: global admins every tenant, everyone else their own tenant |

### Battery pack management

These tools share the REST pack management service and return the same typed payloads and errors.
All arguments below are required strings. Reads and validation require an authenticated person; writes require
a global admin. A run of an employee cannot read packs or runs (`Forbidden`), and a change or a `run_battery` that an executive asks for
in a conversation waits as a proposal for a person.

| Tool | Arguments | Result |
|------|-----------|--------|
| `get_battery_pack` | `packId` | `BatteryPackDetail`: raw `ManifestJson`, validated `Info`, relative file tree |
| `read_battery_pack_file` | `packId`, `path` | `BatteryPackTextFile`: path and UTF-8 content |
| `write_battery_pack_file` | `packId`, `path`, `content` | Updated `BatteryPackDetail` |
| `delete_battery_pack_file` | `packId`, `path` | Updated `BatteryPackDetail` |
| `create_battery_pack` | `packId`, `manifestJson` | New `BatteryPackDetail`; creates fixture/ and tasks/ |
| `update_battery_pack_manifest` | `packId`, `manifestJson` | Updated `BatteryPackDetail`, including validation errors |
| `delete_battery_pack` | `packId` | `{ Deleted: true }` |
| `validate_battery_pack` | `packId` | `BatteryPackInfo`, without writing |

Pack ids are lowercase safe slugs (`[a-z0-9][a-z0-9._-]*`). Paths cannot be absolute, contain dot segments, or
follow symlinks. Editable files must be under fixture/ or tasks/; battery-pack.json uses the manifest tool and
cannot be deleted separately. UTF-8 text is capped at 1 MiB and the management tree at 256 entries. Parseable
manifest JSON is saved even when validation fails; invalid JSON is refused. In-process active packs refuse
mutation with Conflict; the guard cannot lock external writers or concurrent run startup.

### list_battery_packs

| Parameter | Type | Required | Description |
|---|---|---|---|
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 100) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `EnumerationResult<BatteryPackInfo>`, ordered by pack directory name; only the page's manifests are read.
Malformed packs are listed with `valid: false` and their `errors` (at most 256). Every manifest list holds at most 256
entries; a pack with more is malformed and lists the first 256 tasks and toolchain entries with `taskCount` and
`toolchainCount`.

### run_reviewer_battery

Measure whether the reviewers catch defects: queue one battery run for each verifying employee on each captain it uses. What the
reviews find enters the track record (`get_employee_track_record`). It uses real captains and their allowance. See
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#do-the-reviewers-catch-defects).

| Argument | Default | |
|---|---|---|
| `employees` | every verifying employee | IDs or names |
| `captainIds` | the captains each employee uses | IDs |
| `packs` | `["review"]` | Packs with review tasks |
| `runCount` | 3 | 1 to 10 runs of each task |
| `createFixtureVessel` | false | Create the fixture vessel when there is none |
| `preview` | false | Start nothing and say which runs it would start |

Returns `ReviewerBatteryResult`: `reviewsPerRun`, and `runs` with the `runId` of each employee on each captain, or a `skippedReason`.

### run_battery

| Parameter | Type | Required | Description |
|---|---|---|---|
| `packs` | string[] | Yes | Pack ids, for example `["csharp"]` (at most 256) |
| `captainId` | string | Yes | Captain to run the tasks (`cpt_`) |
| `runCount` | integer | No | Runs of each task (1-10, default 3) |
| `seed` | integer | No | Seed to record (default: picked at random) |
| `createFixtureVessel` | boolean | No | Create the pack's fixture vessel if it does not exist yet (default false) |
| `promptVariant` | string | No | `Current`, `Lean`, or `Compact`: the employee prompt variant every task renders with (default: the captain's own setting) |
| `pipeline` | string | No | Pipeline name to run each Build task under as a full voyage. Default: the built-in `ModelEvaluation` pipeline with `captainId` alone |
| `captainOverrides` | object[] | With `pipeline` | `{ employeeName, captainId }` for each employee of the pipeline, applied strictly. Every captain must be visible to the caller |

With `pipeline`, only the packs' Build tasks run, each as a voyage through every stage of the pipeline staffed by
`captainOverrides`, graded on the final branch. This measures a mixed pipeline, for example Opus as the Principal Architect, Qwen
as the Software Engineer and QA Engineer, and GPT as the Code Reviewer. The run records the pipeline and the staffing in its configuration.

**Response:** the queued BatteryRun. The tasks run in the background; poll `get_battery_run`.

### get_battery_run

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Run ID (`bat_`) |

**Response:** the BatteryRun with its outcome counts. The per-task results are not embedded; page them with
`list_battery_results`.

### list_battery_results

| Parameter | Type | Required | Description |
|---|---|---|---|
| `runId` | string | Yes | Run ID (`bat_`) |
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 10) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |
| `status` | string | No | Outcome filter: `Passed`, `Failed`, `CouldNotRun`, `PendingEvaluation` |
| `order` | string | No | `CreatedDescending` (default) or `CreatedAscending` |

**Response:** `EnumerationResult<BatteryTaskResult>` paged in the database: one result per task attempt, with the
grader's evidence (the first 256 false positives, with `falsePositiveCount`) and the raw output. `NotFound` for a
missing run or another tenant's run.

### list_battery_runs

| Parameter | Type | Required | Description |
|---|---|---|---|
| `tenantId` | string | No | Tenant filter (global admins only) |
| `captainId` | string | No | Captain filter (`cpt_`) |
| `status` | string | No | `Queued`, `Running`, `Completed`, `Failed`, `Cancelled` |
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 25) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `EnumerationResult<BatteryRun>`, newest first, without per-task results.

### cancel_battery_run

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Run ID (`bat_`) |
| `reason` | string | No | Reason recorded on the run (at most 500 characters) |

Stops the run as a stopped Full Evaluate does: no further task is dispatched, the open mission is cancelled, and the
run ends `Cancelled`. Waits up to 10 seconds, then returns the run (still `Running` while its open mission stops). A
finished run is returned unchanged. Global admins and tenant admins of the run's tenant (`Forbidden` otherwise).

---

## Reliability

Pipeline reliability reads, with the same rules and shapes as [REST_API.md](REST_API.md#reliability).

### get_mission_attempts

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID (`msn_`) |

**Response:** `MissionAttemptHistory`: the recovery counters (including, from 1.7.0, recoveries per cause:
`modelTimeoutRecoveries`, `processExitRecoveries`, `admiralRestartRecoveries`, `hostLostRecoveries`), tier-up state, employee and mode, and every attempt
oldest first (captain, model, disposition, failure kind, runtime failure kind, contract repair kind, `isRepair`,
`tieredUp`, `nextCaptainId`, Judge verdict, timing). `NotFound` when the mission is missing or out of scope.

### get_reliability_summary

| Parameter | Type | Required | Description |
|---|---|---|---|
| `tenantId` | string | No | Tenant filter (global admins only) |
| `model`, `employee`, `duty`, `vesselId` | string | No | Filters |
| `includeEvaluation` | boolean | No | Include battery and evaluation attempts (default false) |
| `fromUtc`, `toUtc` | string | No | Window (ISO 8601 UTC; default the last 14 days, at most 90) |
| `sort` | string | No | `Attempts` (default), `CompletionRate`, `UnclassifiedRate`, `Repairs`, `TierUps`, `Failures`, `Model`, `EmployeeName` |
| `descending` | boolean | No | Default true |
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 50) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `ReliabilitySummary` with rows per (model, employee) and totals.

### list_gate_reports

| Parameter | Type | Required | Description |
|---|---|---|---|
| `maxResults`, `skip` | integer | No | Paging (page size 1-100, default 10) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |

**Response:** `EnumerationResult<GateReport>`, newest first. Global and tenant admins. Uploading is REST only
(`POST /api/v1/reliability/gate-reports`, global admins).

### get_gate_report

| Parameter | Type | Required | Description |
|---|---|---|---|
| `id` | string | Yes | Report ID (`gate-`) or `latest` |

**Response:** one `GateReport`. `NotFound` when none is stored.

---

## Black Box

A black box entry (`bbx_`) records where, how and why a mission or voyage failed, with evidence and the advisor's
analysis (findings, a triage verdict, configuration recommendations and ranked recovery paths). The REST equivalents,
the entry and record shapes, and every limit are in [REST_API.md](REST_API.md#black-box); concepts are in
[BLACKBOX.md](BLACKBOX.md). Every tool calls `IBlackBoxService` as the MCP caller, so tenant scope and visibility match
REST: a global admin sees every tenant, a tenant admin their tenant, and a regular user their own entries; an entry the
caller cannot see is `NotFound` with `Code` `BlackBoxNotFound`, never `Forbidden`.

**Naming the entry.** Tools that act on one entry take `entryId` (`bbx_`), or `missionId` / `voyageId` for that mission's
or voyage's **current** entry. One of the three is required (`InvalidArgument` otherwise). `mission_status` and
`voyage_status` carry `LastBlackBoxEntryId`, so a client can find the entry from the mission.

**Errors** are `McpToolError`s with the black box code in `Code`:

| `ErrorCode` | `Code` | When |
|---|---|---|
| `NotFound` | `BlackBoxNotFound` | The entry, the mission's or voyage's entry, the object, the recovery path or the recommendation does not exist or is not visible |
| `NotFound` | `BlackBoxObjectMissing` | The object's row exists but the store lost its bytes |
| `Conflict` | `BlackBoxDeleting` | The entry is being deleted |
| `Conflict` | `BlackBoxObjectCorrupt` | The object's bytes do not match its SHA-256 |
| `Conflict` | `BlackBoxConfirmationRequired` | A confirmed recovery or recommendation run without a valid `confirmToken` (missing, expired, used, another caller's, or the mission or plan changed), or a `dataLossRisk` path without `acknowledgeDataLoss` |
| `Unavailable` | `BlackBoxStoreUnavailable` | The storage target is unreachable |
| `Unavailable` | `BlackBoxActionsUnavailable` | A confirmed run on a host with no action executor wired |
| `Unavailable` | null | The black box is not available on this server |
| `InvalidArgument` | null, or `CollectionLimitExceeded` | A missing or invalid argument (format, section, resolution, order, offset, length, a note body outside 1 to 8000 characters, a search query outside 1 to 200); more than 1000 `entryIds` is `CollectionLimitExceeded` |
| `Forbidden` | null | The tool's permission level, or a recovery step whose tool the caller could not call directly |

```json
{
  "Error": "Black box entry bbx_doesnotexist_0000000000 not found.",
  "ErrorCode": "NotFound",
  "Code": "BlackBoxNotFound",
  "StatusCode": null
}
```

**Permissions** (`McpToolAuthorizationRegistry`, resource `BlackBox`):

| Tool | Level |
|---|---|
| `get_blackbox`, `read_blackbox_section`, `list_blackbox_objects`, `read_blackbox_object`, `list_blackbox_entries`, `search_blackbox`, `list_blackbox_notes`, `get_blackbox_bundle`, `list_blackbox_hotspots`, `list_blackbox_fingerprints`, `list_blackbox_resilience_gaps`, `get_blackbox_fingerprint_trend` | Authenticated |
| `annotate_blackbox`, `resolve_blackbox`, `pin_blackbox` | Authenticated |
| `run_blackbox_recovery`, `apply_blackbox_recommendation` | Authenticated; each recorded step is then authorized as its own tool (`restart_mission`, `retry_landing`, `update_vessel` and the other supported tools are TenantAdmin) |
| `get_blackbox_retention`, `delete_blackbox_entries`, `reanalyze_blackbox` | TenantAdmin |
| `get_blackbox_storage`, `purge_blackbox`, `run_blackbox_gc`, `export_blackbox_fixture` | AdminOnly |

**Conversations.** The 14 read tools (`get_blackbox`, `read_blackbox_section`, `list_blackbox_objects`,
`read_blackbox_object`, `list_blackbox_entries`, `search_blackbox`, `list_blackbox_notes`, `get_blackbox_bundle`,
`list_blackbox_hotspots`, `list_blackbox_fingerprints`, `list_blackbox_resilience_gaps`, `get_blackbox_fingerprint_trend`,
`get_blackbox_retention`, `get_blackbox_storage`) are declared as reads, so they run directly inside a
conversation (still subject to their permission level). The write tools become proposals there.

### get_blackbox

Start here when asked why something failed.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry, or the current entry of a mission or voyage |
| `format` | string | No | `summary` (default, about 2 KB), `brief` or `json` |
| `redactHosts` | boolean | No | Strip absolute paths, host names and user names from the brief (default false) |

**Response:** `summary` returns a `BlackBoxDigest`: where it failed (phase, step, host, source file and method), how
(mechanism), status before and after, why (the top findings), the triage verdict and confidence, the Armada resilience
angle, and the top recovery paths. The resilience fields: `TriageSuspected` (the `ArmadaDefect` verdict rests on the
handoff and landing prior `BBX-PRIOR-ARMADA` alone), `ResilienceInScope` (the failure is in Armada's own handoff and
landing), `SelfHealable` (`Yes`, `No` or `Unknown`: could Armada have healed it by itself), `SelfHealingProposal` (what
Armada could have done), `DetectionGap` (why Armada did not catch it earlier), `ResilienceSeverity` (escalated by
recurrence) and `TopProposedChange` (the most impactful proposed Armada change, its `MissionBrief` left out; read the
`Resilience` section for it). When `ResilienceInScope` is true, first assess whether Armada could have handled it. `brief` returns `{ EntryId, ContentType, Brief }` (the Markdown FIX THIS brief, rendered live; there is one brief per
entry).
`json` returns the full `BlackBoxRecord`.

```json
{ "missionId": "msn_mvu1fjp0_9Wd6Uuyp262", "format": "summary" }
```

```json
{
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "SubjectType": "Mission",
  "MissionId": "msn_mvu1fjp0_9Wd6Uuyp262",
  "VoyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
  "Title": "Retry landings deferred on a dirty checkout",
  "VesselName": "demo-api",
  "Attempt": 1,
  "CaptureMode": "Backfill",
  "State": "Analyzed",
  "Phase": "Execution",
  "Step": "ProcessCrash",
  "Host": "Admiral",
  "SourceFile": null,
  "SourceLine": null,
  "Method": null,
  "Kind": "Crash",
  "Reason": "Captain process exited with code 134 after 4m12s while running dotnet test (Test.Automated aborted: Fatal error. System.AccessViolationException in SQLitePCL.raw.sqlite3_step). Retry once the test host is stable.",
  "Mechanism": null,
  "StatusBefore": null,
  "StatusAfter": "Failed",
  "Triage": "Transient",
  "TriageConfidence": "Low",
  "TriageSuspected": false,
  "ResilienceInScope": false,
  "SelfHealable": "No",
  "SelfHealingProposal": null,
  "DetectionGap": null,
  "ResilienceSeverity": "Low",
  "TopProposedChange": null,
  "Summary": "Mission \"Retry landings deferred on a dirty checkout\" (msn_mvu1fjp0_9Wd6Uuyp262) failed during Execution at step ProcessCrash (kind Crash). The captain's process exited with code unknown before finishing. Triage: Transient (low confidence). Suggested next step: restart the mission (bbx-exec-006.restart).",
  "Why": [
    { "RuleId": "BBX-EXEC-006", "Statement": "The captain's process exited with code unknown before finishing.", "Confidence": "Medium", "EvidenceRefs": [ "mechanism.exitCode", "evidence/agent-output.txt" ] }
  ],
  "RecoveryPaths": [
    {
      "Id": "bbx-exec-006.restart",
      "Rank": 1,
      "Title": "Restart the mission",
      "Preconditions": [],
      "Steps": [
        {
          "Order": 1,
          "Description": "Restart msn_mvu1fjp0_9Wd6Uuyp262.",
          "McpCommand": "restart_mission {\"missionId\": \"msn_mvu1fjp0_9Wd6Uuyp262\"}",
          "RestCommand": "POST /api/v1/missions/msn_mvu1fjp0_9Wd6Uuyp262/restart",
          "CliCommand": "armada mission restart msn_mvu1fjp0_9Wd6Uuyp262",
          "Action": { "Tool": "restart_mission", "Arguments": { "missionId": "msn_mvu1fjp0_9Wd6Uuyp262" } },
          "DataLossRisk": false
        }
      ],
      "Action": { "Tool": "restart_mission", "Arguments": { "missionId": "msn_mvu1fjp0_9Wd6Uuyp262" } },
      "Risk": "Low",
      "DataLossRisk": false,
      "ExpectedOutcome": "A fresh process runs the mission.",
      "RuleId": "BBX-EXEC-006"
    }
  ],
  "ConflictedFileTotal": 0,
  "ObjectCount": 5,
  "Resolution": "Resolved",
  "CreatedUtc": "2026-10-29T21:11:05.310433Z"
}
```

`format` `brief`:

```json
{
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "ContentType": "text/markdown",
  "Brief": "# FIX THIS: Retry landings deferred on a dirty checkout (mission msn_mvu1fjp0_9Wd6Uuyp262)\n\nYou are asked to FIX THIS. This brief is a self-contained black box entry from Armada, a multi-agent orchestration system. ...\n\n## Summary\n\n..."
}
```

`InvalidArgument` for another `format`; `NotFound` (`BlackBoxNotFound`) when there is no entry.

### read_blackbox_section

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `section` | string | Yes | `Subject`, `Status`, `Site`, `Mechanism`, `Classification`, `Workspace` (dirty paths, checkout), `Conflict` (conflicted files and the missions that landed them), `Scope`, `Configuration` (each setting and where it came from), `Attempts`, `Evidence` (the object index), `Analysis` (findings, triage, recovery paths, recommendations), `Resilience` (the `Analysis` with only `Resilience` and `Triage`: whether Armada could have healed it, the detection gap and invariant, code pointers at the build commit, proposed Armada changes as mission briefs, the regression test), `Handoff` (the handoff and landing trail: ordered steps, automatic recoveries Armada already tried, dock transitions, target movement), `Related`, `Voyage`, `Redaction` or `Truncation` (case-insensitive) |

**Response:** a `BlackBoxSectionResult`: the record with the header fields and the requested section; the other
sections are null (`Attempts` is an empty list, and `Redaction` and `Truncation` are always present).

```json
{ "entryId": "bbx_mvu1ftcv_zcdofOBmjhY", "section": "Mechanism" }
```

```json
{
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "Section": "Mechanism",
  "Record": {
    "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
    "SchemaVersion": 1,
    "RulesVersion": 1,
    "CaptureMode": "Backfill",
    "State": "Analyzed",
    "CreatedUtc": "2026-10-29T21:11:05.310433Z",
    "Subject": null,
    "Status": null,
    "Site": null,
    "Mechanism": { "ExceptionType": null, "ExceptionMessage": null, "StackFrames": [], "ExitCode": null, "RuntimeFailureKind": null, "FailingCommand": null, "CommandExitCode": null, "CommandOutputTail": null, "GitOperation": null, "GitStderrTail": null },
    "Classification": null,
    "Workspace": null,
    "Conflict": null,
    "Scope": null,
    "Configuration": null,
    "Attempts": [],
    "Evidence": null,
    "Analysis": null,
    "Related": null,
    "Voyage": null,
    "Redaction": { "RulesApplied": [], "RedactedCount": 0 },
    "Truncation": { "Fields": [], "FieldTotal": 0, "TimedOut": false, "Notes": [] }
  }
}
```

### list_blackbox_objects

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `maxResults`, `skip` | integer | No | Paging (page size 1-1000, default 10; out-of-range values are normalized) |
| `continuationToken` | string | No | `ContinuationToken` of the previous reply |
| `order` | string | No | `CreatedDescending` (default) or `CreatedAscending` |

**Response:** `EnumerationResult<BlackBoxObjectSummary>` (`Name`, `ContentType`, `ContentEncoding`, `SizeBytes` stored,
`UncompressedBytes`, `Sha256`, `IsMissing`, `CreatedUtc`):

```json
{
  "Success": true,
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 5,
  "Objects": [
    { "Name": "brief.md", "ContentType": "text/markdown", "ContentEncoding": "gzip", "SizeBytes": 2720, "UncompressedBytes": 6450, "Sha256": "0d9b1fd5d99d9bb7a46a0f68703c085c971a22d630d2dc9c73deda2c84a7d9d0", "IsMissing": false, "CreatedUtc": "2026-10-29T21:11:39.855168Z" },
    { "Name": "evidence/events.json", "ContentType": "application/json", "ContentEncoding": "gzip", "SizeBytes": 303, "UncompressedBytes": 892, "Sha256": "5e24fe18f6c54c862503ff3203ef61ff55bd21ad5fcb5f96e5140441fa70f326", "IsMissing": false, "CreatedUtc": "2026-10-29T21:11:39.855526Z" },
    { "Name": "record.json", "ContentType": "application/json", "ContentEncoding": "gzip", "SizeBytes": 3165, "UncompressedBytes": 11635, "Sha256": "942dfae0729b7a51a2a59c67441fa499513fbd9378e060fb28b0bbe29b88aed2", "IsMissing": false, "CreatedUtc": "2026-10-29T21:11:39.854618Z" }
  ],
  "TotalMs": 0
}
```

(Trimmed to three of the five objects.) The stored `brief*.md` objects are snapshots written at capture and analysis;
`get_blackbox` `format` `brief` renders the brief live with the newest notes.

### read_blackbox_object

Read a chunk of one object without flooding context.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `name` | string | Yes | Object name, unencoded (for example `evidence/git-status.txt`) |
| `offset` | integer | No | Byte offset (default 0; not negative) |
| `length` | integer | No | Bytes to read, 1-65536 (default 65536, 64 KB) |

**Response:** a `BlackBoxObjectChunk`: `Content` (UTF-8 text for text objects, cut back to a character boundary;
base64 otherwise, with `Encoding` `utf-8` or `base64`), `Offset`, `Length` (bytes returned), `TotalBytes`, `Sha256`, and
`NextOffset` while more remains (null at the end). Call again with `offset` = `NextOffset` to page through a large log.

```json
{ "entryId": "bbx_mvu1ftcv_zcdofOBmjhY", "name": "brief.md", "length": 400 }
```

```json
{
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "Name": "brief.md",
  "ContentType": "text/markdown",
  "Offset": 0,
  "Length": 400,
  "TotalBytes": 6450,
  "NextOffset": 400,
  "Encoding": "utf-8",
  "Content": "# FIX THIS: Retry landings deferred on a dirty checkout (mission msn_mvu1fjp0_9Wd6Uuyp262)\n\nYou are asked to FIX THIS. This brief is a self-contained black box entry from Armada, a multi-agent orchestration system. It records where, how and why a mission failed, with evidence.\n\nBefore changing anything, triage the failure. Decide which one it is, and say why, quoting the evidence below:\n\n1. **User",
  "Sha256": "0d9b1fd5d99d9bb7a46a0f68703c085c971a22d630d2dc9c73deda2c84a7d9d0"
}
```

`InvalidArgument` without `name`, for a negative `offset` or a `length` outside 1-65536; `NotFound`
(`BlackBoxNotFound`, or `BlackBoxObjectMissing` when the store lost the bytes); `Conflict` (`BlackBoxObjectCorrupt`);
`Unavailable` (`BlackBoxStoreUnavailable`).

### list_blackbox_entries

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselId`, `voyageId`, `missionId`, `captainId`, `fleetId` | string | No | Id filters |
| `subjectType` | string | No | `Mission` or `Voyage` |
| `phase` | string | No | `Dispatch`, `Provision`, `Execution`, `Completion`, `Review`, `Handoff`, `Landing`, `MergeQueue`, `Recovery`, `Voyage`, `External` |
| `step` | string | No | `BlackBoxStepEnum` name (for example `DirtyCheckout`) |
| `kind` | string | No | `MissionFailureKindEnum` name |
| `triage` | string | No | `Unknown`, `UserConfig`, `MissionBrief`, `Transient`, `ArmadaDefect`, `External` |
| `resolution` | string | No | `Open`, `Resolved`, `Duplicate`, `WontFix`, `ArmadaFixed` |
| `state` | string | No | `Captured`, `Enriched`, `Analyzed`, `EnrichmentFailed`, `ObjectMissing` |
| `fingerprint` | string | No | Entries of the same failure mode |
| `pinned`, `isCurrent` | boolean | No | Pinned or current entries only (true), or the others (false) |
| `path` | string | No | Repository path recorded in any file role |
| `resilienceScope` | boolean | No | Entries in Armada's handoff and landing scope (true) or outside it (false) |
| `createdAfter`, `createdBefore` | string | No | ISO 8601 (inclusive / exclusive) |
| `maxResults`, `skip`, `continuationToken`, `order` | | No | Paging (1-1000, default 10), `CreatedDescending` (default) or `CreatedAscending` |

The `BlackBoxEnumerateRequest` fields the schema does not list (`harborId`, `captureMode`) are also accepted.
**Response:** `EnumerationResult<BlackBoxEntrySummary>`, newest first:

```json
{ "vesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "isCurrent": true, "maxResults": 5 }
```

```json
{
  "Success": true,
  "MaxResults": 5,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 3,
  "Objects": [
    {
      "Id": "bbx_mvu1ftew_95PyT7WmtrV",
      "SubjectType": "Voyage",
      "MissionId": null,
      "VoyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
      "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv",
      "CaptainId": null,
      "MissionTitle": "Harden landing retries",
      "VesselName": "demo-api",
      "Attempt": 1,
      "IsCurrent": true,
      "Phase": "Voyage",
      "Step": "SettlementFailed",
      "FailureKind": "Crash",
      "StatusBefore": null,
      "StatusAfter": "Failed",
      "Triage": "Transient",
      "Fingerprint": "bcb7be821991076ba7d7551c9c5714b099bddaa13843c800b1bd4ee271e37329",
      "CaptureMode": "Backfill",
      "State": "Analyzed",
      "Resolution": "Open",
      "Pinned": false,
      "ReasonExcerpt": "Mission msn_mvu1fjp0_9Wd6Uuyp262 failed: Captain process exited with code 134 after 4m12s while running dotnet test ...",
      "TotalBytes": 9199,
      "ObjectCount": 5,
      "CreatedUtc": "2026-10-29T21:11:05.382585Z",
      "ExpiresUtc": "2027-04-27T21:11:05.382585Z"
    }
  ],
  "TotalMs": 0
}
```

(Trimmed to one row.)

### search_blackbox

Full-text search (case-insensitive substring) over the reason, summary and notes of the visible entries.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `query` | string | Yes | 1-200 characters |
| filters and paging | | No | As [list_blackbox_entries](#list_blackbox_entries) |

```json
{ "query": "SQLitePCL", "maxResults": 5 }
```

**Response:** `EnumerationResult<BlackBoxEntrySummary>` (rows as above). `InvalidArgument` for an empty or over-long
query.

### list_blackbox_notes

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `maxResults`, `skip`, `continuationToken`, `order` | | No | Paging (1-1000, default 10) |

**Response:** `EnumerationResult<BlackBoxNote>`, newest first. Every recovery dry run and run adds a note:

```json
{
  "Success": true,
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 2,
  "Objects": [
    {
      "Id": "bbn_mvu1gjz0_6I5xZubo4wF",
      "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
      "TenantId": "default",
      "UserId": "default",
      "AuthorKind": "Operator",
      "Body": "Ran recovery path bbx-exec-006.restart (Restart the mission): succeeded. 1. restart_mission: ok ({\"id\":\"msn_mvu1fjp0_9Wd6Uuyp262\", ...)",
      "CreatedUtc": "2026-10-29T21:11:39.804858Z"
    },
    {
      "Id": "bbn_mvu1gjri_gmnRF09pl9P",
      "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
      "TenantId": "default",
      "UserId": "default",
      "AuthorKind": "Operator",
      "Body": "Reproduced locally: the test host crashes in SQLitePCL under parallel suites. Restarting after pinning the native library.",
      "CreatedUtc": "2026-10-29T21:11:39.5342Z"
    }
  ],
  "TotalMs": 0
}
```

### get_blackbox_bundle

A maintainer bundle: up to `max` of the newest matching entries grouped by fingerprint (highest resilience severity
first, then most frequent), each group with its brief, proposed Armada changes and regression test, to produce Armada
missions on the Armada vessel. By default (no `allFailures`, `triage` or `resilienceScope`) it holds the Armada
resilience gaps: entries in handoff and landing scope triaged `ArmadaDefect`.

| Parameter | Type | Required | Description |
|---|---|---|---|
| filters | | No | The [list_blackbox_entries](#list_blackbox_entries) filters |
| `max` | integer | No | Entries, 1-50 (default 50) |
| `format` | string | No | `Markdown` (default) or `Json` |
| `redactHosts` | boolean | No | Strip absolute paths, host names and user names (default false) |
| `allFailures` | boolean | No | Bundle every failure instead of the resilience gaps (default false) |

**Response:** `{ Format, EntryCount, FingerprintCount, Content, Truncated }`; `Content` is capped at 1 MB. With
`format` `Json`, `Content` is a camelCase JSON document (`preamble`, `entryCount`, `fingerprintCount`, `groups`; each group adds `severity`, `selfHealable`, `proposedChanges` and `regressionTest`):

```json
{
  "Format": "Json",
  "EntryCount": 3,
  "FingerprintCount": 3,
  "Content": "{\n  \"preamble\": \"These are 3 Armada black box entries in 3 failure modes, grouped by fingerprint (most frequent first). You are asked to improve Armada itself. ...\",\n  \"entryCount\": 3,\n  \"fingerprintCount\": 3,\n  \"groups\": [ ... ]\n}",
  "Truncated": false
}
```

### list_blackbox_hotspots

Directories that recur in failures, most files first.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselId` | string | No | Vessel filter |
| `role` | string | No | `Conflicted` (the default when omitted), `DirtyInCheckout`, `OutOfScope`, `ChangedByMission`, `ChangedByConflictingMission`, `BoundaryViolation` |
| `createdAfter`, `createdBefore` | string | No | ISO 8601 |
| `maxResults`, `skip`, `continuationToken`, `order` | | No | Paging (1-1000, default 10) |

**Response:** `EnumerationResult<BlackBoxHotspot>` (`VesselId`, `Directory`, `FileCount`, `EntryCount`, `LastSeenUtc`):

```json
{
  "Success": true,
  "MaxResults": 5,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 2,
  "Objects": [
    { "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "Directory": "src/Armada.Server/Routes", "FileCount": 12, "EntryCount": 1, "LastSeenUtc": "2026-10-29T21:11:05.310433Z" },
    { "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "Directory": "src/Armada.Core/Services", "FileCount": 8, "EntryCount": 1, "LastSeenUtc": "2026-10-29T21:11:05.310433Z" }
  ],
  "TotalMs": 0
}
```

### list_blackbox_fingerprints

Failure modes (entries grouped by fingerprint), by count, then last seen. Compare one mode's entries with
`list_blackbox_entries {fingerprint}`.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselId` | string | No | Vessel filter |
| `resolution` | string | No | Count only entries with this resolution |
| `createdAfter`, `createdBefore` | string | No | ISO 8601 |
| `maxResults`, `skip`, `continuationToken`, `order` | | No | Paging (1-1000, default 10) |

```json
{
  "Success": true,
  "MaxResults": 5,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 3,
  "Objects": [
    { "Fingerprint": "0c0d4699f8052fede78fbc067119a0dd57940124eefd9ae8b0bfc8df8d7a0149", "Count": 1, "OpenCount": 1, "FirstSeenUtc": "2026-10-29T21:11:05.377352Z", "LastSeenUtc": "2026-10-29T21:11:05.377352Z", "LatestEntryId": "bbx_mvu1ftep_b5OtDr4leub", "Phase": "Handoff", "Step": "DependencyCancelled", "FailureKind": "DependencyFailed" }
  ],
  "TotalMs": 0
}
```

(Trimmed to one row.)

### list_blackbox_resilience_gaps

Armada resilience gaps: failure modes (fingerprints) in Armada's own handoff and landing that the black box triaged
`ArmadaDefect`, most severe first within the page (then occurrences, then last seen). Use it to pick the Armada
missions that make handoff and landing more resilient.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselId` | string | No | Vessel filter |
| `resolution` | string | No | Count only entries with this resolution |
| `phase` | string | No | `Handoff`, `Landing`, `MergeQueue`, `Recovery`, `Provision`, `Completion` or `Review` (default: the whole scope) |
| `createdAfter`, `createdBefore` | string | No | ISO 8601 |
| `maxResults`, `skip`, `continuationToken`, `order` | | No | Paging (page size at most 50; larger values are capped) |

**Response:** `EnumerationResult<BlackBoxResilienceGap>`: `Fingerprint`, `Phase`, `Step`, `FailureKind`, `Occurrences`,
`OpenCount`, `FirstSeenUtc`, `LastSeenUtc`, `LatestEntryId`, `LatestMissionId`, `LatestMissionTitle`, `VesselName`,
`ArmadaVersions`, `Severity` (escalated by recurrence: 1 Medium, 3 High, 5 or two Armada versions Critical),
`SelfHealable`, `Suspected`, `DetectionGap`, `TopProposedChange` (its `MissionBrief` left out) and `RuleIds`. Scoped
to what the caller can see; `InvalidArgument` when `createdAfter` is after `createdBefore`.

```json
{
  "Success": true,
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 1,
  "Objects": [
    {
      "Fingerprint": "9c1f0e6d2a7b4c3e8f5a1d0b6c2e7f4a9b3d8c1e5f0a2b7c4d9e6f3a8b1c5d2e",
      "Phase": "Landing",
      "Step": "TargetIntegration",
      "FailureKind": "LandingConflict",
      "Occurrences": 3,
      "OpenCount": 3,
      "FirstSeenUtc": "2026-10-27T09:14:02.110000Z",
      "LastSeenUtc": "2026-10-29T21:11:05.310433Z",
      "LatestEntryId": "bbx_mvu1ftew_95PyT7WmtrV",
      "LatestMissionId": "msn_mvu1fjp0_9Wd6Uuyp262",
      "LatestMissionTitle": "Retry landings deferred on a dirty checkout",
      "VesselName": "demo-api",
      "ArmadaVersions": [ "2.1.0" ],
      "Severity": "High",
      "SelfHealable": "Yes",
      "Suspected": false,
      "TopProposedChange": { "Rank": 1, "Title": "Recreate a missing dock worktree from the branch before landing", "Severity": "High", "RuleId": "BBX-LAND-002", "MissionBrief": null },
      "DetectionGap": "The dock was reclaimed or its directory removed while the mission still had to land ...",
      "RuleIds": [ "BBX-LAND-002", "BBX-PRIOR-ARMADA" ]
    }
  ],
  "TotalMs": 0
}
```

(`TopProposedChange` trimmed.)

### get_blackbox_fingerprint_trend

| Parameter | Type | Required | Description |
|---|---|---|---|
| `fingerprint` | string | Yes | From an entry or `list_blackbox_fingerprints` |

**Response:** occurrences per Armada version, ordered by first sighting, with open and `ArmadaFixed` counts (at most
1000 entries and 100 versions; `Truncated` when cut):

```json
{
  "Fingerprint": "bcb7be821991076ba7d7551c9c5714b099bddaa13843c800b1bd4ee271e37329",
  "Phase": "Voyage",
  "Step": "SettlementFailed",
  "Total": 1,
  "Truncated": false,
  "Versions": [
    { "ArmadaVersion": "2.1.0+5de469cff2709733b1ffb68fbc45d1303e9e41be", "Count": 1, "OpenCount": 1, "ArmadaFixedCount": 0, "FirstSeenUtc": "2026-10-29T21:11:05.382585Z", "LastSeenUtc": "2026-10-29T21:11:05.382585Z" }
  ]
}
```

### get_blackbox_retention

No arguments. TenantAdmin: a tenant admin sees their tenant's counts, a global admin every tenant.

```json
{
  "Policy": { "RetentionDays": 180, "ResolvedRetentionDays": 30, "KeepLatestPerMission": true, "MaxEntriesPerVessel": 1000, "MaxTotalBytes": 1073741824, "DeleteWithMission": false, "DeleteWithVessel": true, "GcIntervalMinutes": 60, "GcBatchSize": 200, "OrphanGraceHours": 24 },
  "TotalEntries": 3,
  "TotalBytes": 28653,
  "PinnedEntries": 0,
  "DeletingEntries": 0,
  "ExpiredEntries": 0,
  "LastRun": null,
  "NextRunUtc": "2026-10-29T22:10:34.41649Z"
}
```

### get_blackbox_storage

No arguments. AdminOnly. The configured target for new entries, its health, `FallbackToDatabase`, entries and bytes per
target (`Usage`, where existing entries are) and `ActiveMigrationId`:

```json
{
  "Target": "Database",
  "Health": { "Target": "Database", "Healthy": true, "Message": "Database store reachable.", "LatencyMs": 0, "CheckedUtc": "2026-10-29T21:12:14.102016Z" },
  "FallbackToDatabase": true,
  "Usage": [ { "Target": "Disk", "Entries": 3, "Bytes": 28653 } ],
  "ActiveMigrationId": null
}
```

(Captured after a storage migration moved every entry to `Disk` while the configured target stayed `Database`.)

### annotate_blackbox

Add a note (recorded with `AuthorKind` `Agent`). Annotate what you found and what you did, so the next reader does not
repeat it.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `body` | string | Yes | Note text, 1-8000 characters |

```json
{ "entryId": "bbx_mvu1ftcv_zcdofOBmjhY", "body": "Agent: confirmed the crash is in the test host, not the mission change." }
```

```json
{
  "Id": "bbn_mvu1hafs_7Ea3fazlj3b",
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "TenantId": "default",
  "UserId": "default",
  "AuthorKind": "Agent",
  "Body": "Agent: confirmed the crash is in the test host, not the mission change.",
  "CreatedUtc": "2026-10-29T21:12:14.104947Z"
}
```

### resolve_blackbox

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `resolution` | string | Yes | `Open` (reopens), `Resolved`, `Duplicate`, `WontFix` or `ArmadaFixed` |
| `note` | string | No | What fixed it (up to 2000 characters) |
| `link` | string | No | The landed commit, a pull request or a mission (up to 1000 characters) |

```json
{ "missionId": "msn_mvu1fjp0_9Wd6Uuyp262", "resolution": "Resolved", "note": "Landed after restart.", "link": "msn_mvu1fjp0_9Wd6Uuyp262" }
```

**Response:** the updated `BlackBoxEntry` (`Record` null), with `Resolution`, `ResolutionNote`, `ResolutionLink`,
`ResolvedUtc` and the recomputed `ExpiresUtc`; emits `blackbox.resolved`. `InvalidArgument` for another resolution.

### run_blackbox_recovery

Run one recovery path recorded in the entry's analysis. It never takes a free-form command: only the recorded steps
run (tools `retry_landing`, `restart_mission`, `cancel_mission`, `unstick_dock`, `repair_dock`, `update_vessel`,
`update_mission`, targeting the entry's own mission, vessel or dock), each authorized as if you had called that tool.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `pathId` | string | Yes | Recovery path id from the analysis (for example `bbx-land-001.stash-retry`) |
| `dryRun` | boolean | No | Default **true**: return the plan and a `confirmToken` without acting |
| `confirmToken` | string | When `dryRun` is false | The token from the dry run (`bbc_...`, 10 minutes, single use) |
| `acknowledgeDataLoss` | boolean | For a `dataLossRisk` path | `true` after the user confirmed (paths that use `cancel_mission` or `unstick_dock`) |

The token binds the entry, the path, the caller, the plan and the mission's current version. Pass `dryRun: false`
explicitly to run: a call with a `confirmToken` but no `dryRun` is another dry run. Every dry run and run is annotated on
the entry (`AuthorKind` `Agent`) and emits `blackbox.recovery_run`.

Dry run:

```json
{ "entryId": "bbx_mvu1ftcv_zcdofOBmjhY", "pathId": "bbx-exec-006.restart", "dryRun": true }
```

```json
{
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "PathId": "bbx-exec-006.restart",
  "DryRun": true,
  "ConfirmToken": "bbc_55295476af829b0bce6827f00e3ef896",
  "ConfirmTokenExpiresUtc": "2026-10-29T21:22:14.120578Z",
  "Plan": [
    {
      "Order": 1,
      "Description": "Restart msn_mvu1fjp0_9Wd6Uuyp262.",
      "McpCommand": "restart_mission {\"missionId\": \"msn_mvu1fjp0_9Wd6Uuyp262\"}",
      "RestCommand": "POST /api/v1/missions/msn_mvu1fjp0_9Wd6Uuyp262/restart",
      "CliCommand": "armada mission restart msn_mvu1fjp0_9Wd6Uuyp262",
      "Action": { "Tool": "restart_mission", "Arguments": { "missionId": "msn_mvu1fjp0_9Wd6Uuyp262" } },
      "DataLossRisk": false
    }
  ],
  "StepResults": [],
  "Succeeded": true,
  "Refused": false,
  "UnmetPreconditions": [],
  "Message": "Would run: restart_mission {\"missionId\": \"msn_mvu1fjp0_9Wd6Uuyp262\"}. Confirm with confirmToken before 2026-10-29 21:22:14Z."
}
```

Confirm:

```json
{ "entryId": "bbx_mvu1ftcv_zcdofOBmjhY", "pathId": "bbx-exec-006.restart", "dryRun": false, "confirmToken": "bbc_55295476af829b0bce6827f00e3ef896" }
```

**Response:** `DryRun` false and `StepResults` (`Order`, `Tool`, `Succeeded`, `Message`); the first failed step stops
the run and the rest report "Not run", and a manual step is reported, not run. Step preconditions (for example
`restart_mission` needs a Failed, LandingFailed or Cancelled mission, not one already Pending) are checked on the dry
run and on the confirm: when one is not met, `Refused` is `true`, `Succeeded` `false` and `UnmetPreconditions` names the
step; a refused dry run has no `ConfirmToken` and a refused confirm runs nothing. Without a token (or with a used, expired
or foreign one):

```json
{
  "Error": "A confirmToken is required: do a dry run of this recovery path first (dryRun true) and confirm with the token it returns.",
  "ErrorCode": "Conflict",
  "Code": "BlackBoxConfirmationRequired",
  "StatusCode": null
}
```

`InvalidArgument` without `pathId`, or when a step names an unsupported tool or another subject; `NotFound` for an
unknown path; `Forbidden` when you could not call a step's tool directly; `Unavailable`
(`BlackBoxActionsUnavailable`) without an action executor.

### apply_blackbox_recommendation

Apply one configuration recommendation recorded in the analysis (`recommendationId`, for example
`bbx-land-001.landing-mode`) to prevent the failure next time. It runs only the recorded `applyAction` (for example an
`update_vessel` patch), authorized as that tool. Same flow as `run_blackbox_recovery`: dry run first, tell the user what
will change, then call with `dryRun: false` and the token.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `recommendationId` | string | Yes | Recommendation id from the analysis |
| `dryRun` | boolean | No | Default true |
| `confirmToken` | string | When `dryRun` is false | The token from the dry run |

**Response:** `{ EntryId, RecommendationId, DryRun, ConfirmToken, ConfirmTokenExpiresUtc, Action, Succeeded, Message }`.
An unknown recommendation:

```json
{
  "Error": "Recommendation nope is not recorded on black box entry bbx_mvu1ftcv_zcdofOBmjhY.",
  "ErrorCode": "NotFound",
  "Code": "BlackBoxNotFound",
  "StatusCode": null
}
```

`InvalidArgument` for an advice-only recommendation (no `applyAction`); `Conflict` (`BlackBoxConfirmationRequired`)
without a valid token.

### pin_blackbox

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `pinned` | boolean | No | `true` (default) to pin, `false` to unpin |

**Response:** the updated `BlackBoxEntry` (`Record` null). Garbage collection never deletes a pinned entry: pinning
clears `ExpiresUtc` and unpinning recomputes it.

### delete_blackbox_entries

Delete entries by id. This cannot be undone: pin entries you want to keep instead. TenantAdmin.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryIds` | string[] | Yes | Entries to delete (`bbx_`), at most 1000 |

```json
{ "entryIds": [ "bbx_doesnotexist_0000000000" ] }
```

```json
{ "Requested": 1, "Deleted": 0, "Pending": 0, "BytesFreed": 0, "Skipped": [ "bbx_doesnotexist_0000000000" ] }
```

Missing or invisible ids are skipped. More than 1000 ids is `InvalidArgument` with `Code` `CollectionLimitExceeded`
before anything is deleted. An entry whose store delete fails stays `Deleting` (counted in `Pending`) and is retried by
garbage collection.

### purge_blackbox

Delete every entry matching the filters, oldest first. AdminOnly. Run the dry run, show the user the counts, and only
then purge with `dryRun` false.

| Parameter | Type | Required | Description |
|---|---|---|---|
| filters | | No | The [list_blackbox_entries](#list_blackbox_entries) filters |
| `dryRun` | boolean | No | Default **true**: report without deleting |
| `includePinned` | boolean | No | Also delete pinned entries (default false) |
| `maxEntries` | integer | No | 1-100000 (default 10000) |

```json
{ "DryRun": true, "Matched": 0, "Deleted": 0, "Pending": 0, "SkippedPinned": 0, "BytesFreed": 0, "SampleEntryIds": [] }
```

### run_blackbox_gc

One garbage collection pass now (expiry, quotas, cascades, retried deletes, orphan sweep). AdminOnly. `dryRun`
(default **false**) lists the candidates without deleting.

```json
{
  "DryRun": true,
  "StartedUtc": "2026-10-29T21:12:14.136134Z",
  "FinishedUtc": "2026-10-29T21:12:14.141594Z",
  "DurationMs": 5,
  "Expired": 0,
  "Evicted": 0,
  "Cascaded": 0,
  "RetriedDeletes": 0,
  "OrphansRemoved": 0,
  "ObjectsMissing": 0,
  "BytesFreed": 0,
  "Failures": 0,
  "CandidateEntryIds": [],
  "Errors": []
}
```

### export_blackbox_fixture

Export an entry as a sanitized regression fixture (record without secrets, tenant and user ids, host paths or
repository URL, plus the rule ids and triage the advisor produces now), to add under
`src/Test.Shared/Fixtures/BlackBox` with a test. AdminOnly.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` / `missionId` / `voyageId` | string | One of them | The entry |
| `name` | string | No | Fixture name (file name without `.json`) |

```json
{
  "Name": "exec-006-process-crash",
  "Description": "Black box fixture for Execution / ProcessCrash.",
  "Source": "msn_mvu1fjp0_9Wd6Uuyp262",
  "RulesVersion": 1,
  "ExpectedRuleIds": [ "BBX-EXEC-006" ],
  "ExpectedTriage": "Transient",
  "Record": { "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY", "Subject": { "TenantId": null, "UserId": null, "VesselRepoUrl": "https://example.invalid/demo-api.git" } }
}
```

(`Record` trimmed.)

### reanalyze_blackbox

Re-run enrichment and analysis with the current rules (rewrites `record.json` and the briefs). TenantAdmin. Takes
`entryId`, `missionId` or `voyageId`. **Response:** the re-analyzed `BlackBoxEntry`; emits `blackbox.analyzed`.

### Resources and prompts

The Admiral's MCP server also serves black box **resource templates** and **prompts**,
registered when the black box is running. Every read runs as the MCP caller through `IBlackBoxService`.

| URI template | MIME type | Content |
|---|---|---|
| `armada://blackbox/{entryId}/brief.md` | `text/markdown` | The FIX THIS brief, rendered live |
| `armada://blackbox/{entryId}/record.json` | `application/json` | The record, camelCase (the `record.json` serializer) |
| `armada://blackbox/{entryId}/objects/{name}` | the object's | The first 64 KB of one object. URL-encode a name with a folder (`evidence%2Fgit-status.txt`). A text object longer than 64 KB ends with a `[first N of M bytes; read the rest with read_blackbox_object offset N]` line; a binary object is returned as a base64 `blob` |
| `armada://missions/{missionId}/blackbox` | `application/json` | The digest (what `get_blackbox` `format` `summary` returns) of the mission's current entry, camelCase |

A read of an entry, object or mission the caller cannot see (missing, or in another tenant) is the MCP resource-not-found
error, JSON-RPC code `-32002`, whose `data` carries the `uri` and the same typed error a black box tool returns
(`errorCode` `NotFound`, `code` `BlackBoxNotFound` or `BlackBoxObjectMissing`). Any other black box error (an entry being
deleted, a corrupt object, an unavailable store) is `-32602` with the same `data` shape:

```json
{ "jsonrpc": "2.0", "id": 33, "error": { "code": -32002, "message": "Black box entry bbx_missing not found.", "data": { "uri": "armada://blackbox/bbx_missing/record.json", "error": "Black box entry bbx_missing not found.", "errorCode": "NotFound", "code": "BlackBoxNotFound" } } }
```

`resources/list` is empty (there are no fixed resources); discover the templates with `resources/templates/list`:

```json
{ "jsonrpc": "2.0", "id": 32, "method": "resources/templates/list" }
```

```json
{
  "jsonrpc": "2.0",
  "result": {
    "resourceTemplates": [
      { "uriTemplate": "armada://blackbox/{entryId}/brief.md", "name": "blackbox_brief", "description": "The FIX THIS brief of a black box entry, as Markdown.", "mimeType": "text/markdown" },
      { "uriTemplate": "armada://blackbox/{entryId}/record.json", "name": "blackbox_record", "description": "The versioned record (record.json) of a black box entry.", "mimeType": "application/json" },
      { "uriTemplate": "armada://blackbox/{entryId}/objects/{name}", "name": "blackbox_object", "description": "The first 64 KB of one object of a black box entry (URL-encode a name with a folder, for example evidence%2Fgit-status.txt). Page a larger object with the read_blackbox_object tool.", "mimeType": "text/plain" },
      { "uriTemplate": "armada://missions/{missionId}/blackbox", "name": "mission_blackbox", "description": "The summary (digest) of a mission's current black box entry: where, how and why it failed, triage and the top recovery paths.", "mimeType": "application/json" }
    ]
  },
  "id": 32
}
```

`resources/read`:

```json
{ "jsonrpc": "2.0", "id": 33, "method": "resources/read", "params": { "uri": "armada://missions/msn_mvu1fjp0_9Wd6Uuyp262/blackbox" } }
```

```json
{
  "jsonrpc": "2.0",
  "result": {
    "contents": [
      {
        "uri": "armada://missions/msn_mvu1fjp0_9Wd6Uuyp262/blackbox",
        "mimeType": "application/json",
        "text": "{\n  \"entryId\": \"bbx_mvu1ftcv_zcdofOBmjhY\",\n  \"subjectType\": \"Mission\",\n  \"missionId\": \"msn_mvu1fjp0_9Wd6Uuyp262\",\n  \"phase\": \"Execution\",\n  \"step\": \"ProcessCrash\",\n  \"triage\": \"Transient\",\n  ...\n}"
      }
    ]
  },
  "id": 33
}
```

A read of an entry or object that does not exist, or that the caller may not see, fails with the JSON-RPC error `-32002`. A
malformed address is `-32602`.

**Prompts.** `prompts/list` returns `review_blackbox` (arguments `missionId`, required, and `goal`: explain, fix,
prevent, fix Armada, compare or clean up, default explain) and `explain_blackbox` (`missionId`). Both expand to one
`user` message that carries the consumption flow below and the safety guidance.

```json
{ "jsonrpc": "2.0", "id": 37, "method": "prompts/get", "params": { "name": "review_blackbox", "arguments": { "missionId": "msn_mvu1fjp0_9Wd6Uuyp262", "goal": "fix it" } } }
```

```json
{
  "jsonrpc": "2.0",
  "result": {
    "description": "Review the black box of mission msn_mvu1fjp0_9Wd6Uuyp262",
    "messages": [
      {
        "role": "user",
        "content": {
          "type": "text",
          "text": "Review the black box for mission msn_mvu1fjp0_9Wd6Uuyp262 and fix it.\n\n1. Call get_blackbox {missionId: \"msn_mvu1fjp0_9Wd6Uuyp262\", format: \"summary\"} first.\n2. First assess whether Armada's own handoff and landing could have handled the failure: when the summary says ResilienceInScope, read read_blackbox_section {section: \"Resilience\"} (and Handoff for the step timeline and the recoveries Armada already tried), state whether Armada could have healed it, the detection gap and the proposed Armada change with its test, and offer Draft an Armada fix mission, before concluding it is the user's configuration or a transient.\n3. Read only the other sections the goal needs with read_blackbox_section (Conflict, Workspace, Analysis), and page evidence with read_blackbox_object instead of loading it whole.\n4. Map the goal to tools: explain (get_blackbox summary or brief, sections, objects); fix or recover (run_blackbox_recovery with a ranked path: dry run, then confirm); prevent (apply_blackbox_recommendation: dry run, then confirm); fix Armada (the Resilience section's top proposed change as a mission on the Armada vessel, or get_blackbox_bundle and list_blackbox_resilience_gaps for the recurring gaps); compare (list_blackbox_entries {fingerprint}, search_blackbox, list_blackbox_resilience_gaps); clean up (resolve_blackbox, pin_blackbox, delete_blackbox_entries).\n\nRead the black box summary first. Quote evidence, not guesses. State the triage verdict and whether you agree. If you act, use only recovery paths or recommendations from the entry, do a dry run, tell the user what will happen, and confirm before running anything marked dataLossRisk. Annotate the entry with what you did.\n"
        }
      }
    ]
  },
  "id": 37
}
```

`explain_blackbox` asks for what happened, the quoted evidence, the triage verdict and whether you agree, whether
Armada's handoff and landing could have handled it (the Resilience section, offering Draft an Armada fix mission), an opinion
clearly marked as such, and the recorded recovery paths and recommendations, and says "Do not run anything."

### Reviewing a black box and taking action

The flow for any MCP client asked to "review the black box for mission X and take action":

```
User:  Review the black box for mission msn_abc and fix it.
Agent: get_blackbox {missionId: "msn_abc", format: "summary"}
       -> where, how, why, triage UserConfig (High), recovery paths [bbx-land-001.stash-retry, bbx-land-001.pull-request]
Agent: read_blackbox_section {entryId, section: "Workspace"}                  (dirty paths, checkout)
Agent: read_blackbox_object {entryId, name: "evidence/git-status.txt"}        (64 KB at a time)
       -> ..., NextOffset: 65536; read_blackbox_object {entryId, name, offset: 65536} until NextOffset is null
Agent: run_blackbox_recovery {entryId, pathId: "bbx-land-001.pull-request", dryRun: true}
       -> "Would run: update_vessel {...}, then retry_landing {...}"; ConfirmToken bbc_...
Agent: (tells the user, or proceeds if told to act)
       run_blackbox_recovery {entryId, pathId: "bbx-land-001.pull-request", dryRun: false, confirmToken: "bbc_..."}
       -> per-step results; the entry is annotated automatically with what ran and the outcome
Agent: resolve_blackbox {entryId, resolution: "Resolved", note: "...", link: "msn_abc landed at <sha>"}
```

| Goal | Tools |
|---|---|
| Explain it | `get_blackbox` (summary or brief), `read_blackbox_section`, `read_blackbox_object` |
| Fix it, recover it | `run_blackbox_recovery` with a ranked path: dry run, then confirm |
| Prevent it | `apply_blackbox_recommendation` (a configuration patch): dry run, then confirm |
| Fix Armada | `read_blackbox_section {section: "Resilience"}` (the proposed Armada changes as mission briefs), `list_blackbox_resilience_gaps` or `get_blackbox_bundle`, then a mission on the Armada vessel |
| Compare | `list_blackbox_entries {fingerprint}`, `list_blackbox_fingerprints`, `list_blackbox_resilience_gaps`, `get_blackbox_fingerprint_trend`, `search_blackbox` |
| Clean up | `resolve_blackbox`, `pin_blackbox`, `delete_blackbox_entries` |

**Safety rules.** `run_blackbox_recovery` and `apply_blackbox_recommendation` run only actions recorded in the entry,
never free-form commands; each step is authorized as if the caller called that tool directly; a dry run is required
first, and the confirm token binds the entry, the path, the caller and the mission's current version, so a mission
that changed since the dry run must be re-checked; steps that can lose work are marked `dataLossRisk` and are refused
without `acknowledgeDataLoss: true`; every run is annotated on the entry and emits `blackbox.recovery_run`. The action
tool descriptions and both prompts carry this guidance (`McpBlackBoxTools.SafetyGuidance`):

> Read the black box summary first. Quote evidence, not guesses. State the triage verdict and whether you agree. If you
> act, use only recovery paths or recommendations from the entry, do a dry run, tell the user what will happen, and
> confirm before running anything marked dataLossRisk. Annotate the entry with what you did.

`dryRun` of `run_blackbox_recovery` defaults to true even with a token, so the confirmed call must pass `dryRun: false`. The
resources and prompts are served over HTTP only. `get_blackbox_retention` needs a tenant admin and `get_blackbox_storage` a
global admin, also inside a conversation.

---


## Conversations

These tools manage conversations with executives (`ath_`) over MCP, the same operations the dashboard, TUI, and mobile app
offer through [the REST API](REST_API.md#conversations): list, read, start, rename, pin, archive, and delete
conversations, send messages and wait for the reply, stop or summarize a turn, run quick actions, and approve or deny
the actions Armada proposes. Every tool acts as the calling user on that user's own conversations; another user's
private conversation answers `NotFound`, exactly as if it did not exist.
Errors are `McpToolError`s: `InvalidArgument` (a required field is missing), `NotFound`, `Forbidden`, `Conflict` (a
turn is already running, or the proposal was already decided), and `Unavailable` (the turn could not be started, or the
server cannot run conversations).

What these tools do not return is read with [enumerate](#enumerate): `executives`, `conversations`,
`conversation_messages`, `conversation_tool_calls` and `proposals`. The work a conversation started is read by lineage
(`enumerate` with `entityType: "lineages"`, and `get_lineage`).

A conversation is private to the person who started it. With `shared` on, the executive's owner and the members of its
office read it as well; writing in it, changing it and deciding what it proposes stay with the person who started it.

A captain answering inside a conversation may call `enumerate` and `get_conversation`; every other tool here is refused with
`Forbidden` and never proposed, so a captain cannot approve its own proposals, start turns, or change conversations (see
[conversation turn calls](#conversation-turn-calls)).

### get_conversation

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | Yes | Conversation ID (`ath_`) |

**Response:** `ConversationDetail`: the conversation, `trackedWorkCount`, `pendingProposalCount`,
`pendingCliPermissionCount`, and `activeTurn` (the running turn's progress with `toolCallCount`, or null). It embeds no
collections: read them with [enumerate](#enumerate) (`conversation_messages`, `conversation_tool_calls`, `proposals`, and
`lineages` for the work it started).

### create_conversation

| Parameter | Type | Required | Description |
|---|---|---|---|
| `title` | string | No | Title; Armada names the conversation from its first message otherwise |
| `employeeId` | string | No | Executive (`emp_`) to talk to; the built-in one otherwise |
| `folderId` | string | No | Folder (`cfl_`) of yours, for the same executive, to start it in |
| `vesselId` | string | No | Vessel the conversation is about |
| `objectiveId` | string | No | Objective the conversation is focused on |
| `shared` | boolean | No | Let the executive's owner and the members of its office read it (default `false`) |
| `captainId` | string | No | Captain that answers; the server's default captain of executives otherwise. A captain the caller cannot see is `NotFound` |
| `harborId` | string | No | Harbor (hbr_) in your tenant that runs every turn, so the captain works on that Harbor's machine; turns fail while it is not connected. A Harbor outside your tenant is `NotFound` |
| `workingDirectory` | string | No | Folder the captain runs in, on the machine that runs the turn; a leading `~` is that machine's home directory. At most 1024 characters; a temporary scratch folder otherwise |

**Response:** the new `Conversation`.

### update_conversation

Only the fields supplied change.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | Yes | Conversation ID |
| `title` | string | No | New title |
| `vesselId` | string | No | Vessel the conversation is about; an empty string clears it |
| `objectiveId` | string | No | Objective the conversation is focused on; an empty string clears it |
| `shared` | boolean | No | Let the executive's owner and the members of its office read it |
| `cliPermissionPolicy` | string | No | Command policy of the captain's own tools: `Refuse`, `ApproveInArmada`, or `Bypass` (an administrator's, and only from a signed-in session); an empty string clears it |
| `captainId` | string | No | Captain that answers from now on |
| `clearCaptain` | boolean | No | `true` to go back to the server's default captain of executives |
| `pinned` | boolean | No | Pin or unpin |
| `archived` | boolean | No | Archive or unarchive |
| `harborId` | string | No | Harbor (hbr_) that runs every turn from now on; an empty string clears it |
| `workingDirectory` | string | No | Folder the captain runs in on the machine that runs the turn; an empty string clears it |

**Response:** the updated `Conversation`.

### delete_conversation

Permanently deletes the conversation and its messages, stopping its turn if one is running. This cannot be undone.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | Yes | Conversation ID |

**Response:** `{ "status": "Deleted", "conversationId": "ath_..." }`.

### send_conversation_message

Sends a message; the conversation's captain answers in the background.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | Yes | Conversation ID |
| `content` | string | Yes | Message text |
| `showThinking` | boolean | No | Include the captain's reasoning in the reply |
| `waitSeconds` | integer | No | Seconds to wait for the reply, 0 to 600 (default 0) |

**Response:** with `waitSeconds` 0, the started turn (`202` body of the REST call). Otherwise
`{ "completed": true, "turn": {...}, "recentMessages": ConversationMessagePage }` once the turn ends or the wait runs out
(`completed` is `false` then; read the reply later with `enumerate`, `entityType: "conversation_messages"`). While a turn
runs the message waits: `turnId` is null, `queuePosition` is its place, and the next turn answers everything that waits.
With `waitSeconds` the call returns once nothing runs or waits. `Conflict` when the executive is retired or 50 messages
wait already.

### ask_user

For a turn of a conversation only. Asks the person in that conversation 1 to 4 questions, which they answer on a card. Use it
to offer choices, to get a yes or no or a decision before going on, or when the person asks for multiple choice. It needs no
approval and no authority, and goes to the person directly, also when the executive has a manager. `escalate` is for questions up the
management chain.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `questions` | array | Yes | 1 to 4 questions |
| `questions[].question` | string | Yes | The question, at most 1000 characters |
| `questions[].kind` | string | Yes | `SingleChoice`, `MultiChoice`, `YesNo` or `OpenText`. Each also takes free text |
| `questions[].header` | string | No | Its subject in a few words, at most 60 characters |
| `questions[].options` | array | `SingleChoice`, `MultiChoice` | 2 to 6 objects with `label` (at most 200 characters) and an optional `detail` (at most 500). Refused for the other kinds |
| `questions[].recommendation` | integer | No | Number of the option recommended, from 1. For `YesNo`, 1 is yes and 2 is no |

**Response:** at once, `{ "questionSetId": "cqs_...", "messageId": "amg_...", "state": "Open", "next": "..." }`. The captain ends its turn; the
answer starts the next one. Errors: `InvalidArgument` for a question outside the limits; `Conflict` with the code `QuestionOpen` while a
set of the conversation is open; `Forbidden` with the code `NoConversation` outside a conversation, for example in a mission, which
uses `escalate`. No tool answers or dismisses a set, because only a signed-in person may, over
[REST](REST_API.md#questions-in-a-conversation) or WebSocket.

### cancel_turn

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | Yes | Conversation ID |

Stops the running turn. **Response:** `{ "cancelled": true }`; `Conflict` when no turn is running.

### summarize_conversation

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | Yes | Conversation ID |

Asks the captain to summarize the conversation so far, as a background turn. **Response:** the started turn.

### mark_conversation_read

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | Yes | Conversation ID |

**Response:** the `Conversation` with `UnreadCount` 0.

### move_conversations

Puts conversations of yours into a folder, takes them out, or changes their order in one. All of them move, or none.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationIds` | string[] | Yes | Conversations (`ath_`), at most 1000 |
| `folderId` | string | Yes | Folder (`cfl_`) for the same executive; an empty string takes them out of their folder |
| `beforeConversationId` | string | No | Conversation in that folder to put them in front of; an empty string puts them last. Without it they go to the top |

**Response:** `{ "Moved": 2 }`. `NotFound` for a conversation or folder that is not yours, `InvalidArgument` for one with another
executive, `Conflict` with `FolderFull` past 1000 conversations in one folder.

### create_conversation_folder

Creates a folder for your conversations with one executive, at the top of its parent. Only you see your folders. `enumerate`
with `entityType: "conversation_folders"` lists them.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | 1 to 100 characters |
| `employeeId` | string | No | Executive (`emp_`) whose conversations it holds; the parent's, or the built-in one |
| `parentFolderId` | string | No | Folder to create it in; the top level otherwise |

**Response:** the new `ConversationFolder`. `Conflict` with `FolderTooDeep` below five levels, or `TooManyFolders` past 200 with one
executive.

### update_conversation_folder

Renames, opens, closes or moves a folder. Only the fields supplied change.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `folderId` | string | Yes | Folder ID (`cfl_`) |
| `name` | string | No | New name |
| `collapsed` | boolean | No | Whether clients show it closed |
| `parentFolderId` | string | No | Folder to move it into; an empty string moves it to the top level |
| `beforeFolderId` | string | No | Folder with the same parent to put it in front of; an empty string puts it last |

**Response:** the updated `ConversationFolder`. `Conflict` with `FolderCycle` when it would go into itself or a folder below it.

### delete_conversation_folder

Permanently deletes the folder, its subfolders and all conversations in them, archived ones too. This cannot be undone.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `folderId` | string | Yes | Folder ID (`cfl_`) |
| `keepConversations` | boolean | No | `true` to delete only the folder and move what is in it up one level (default `false`) |

**Response:** `Complete`, `DeletedFolders`, `DeletedConversations`, `RemainingConversations` and `Skipped`. One call deletes at
most 1000 conversations; call again while `Complete` is `false`.

### run_conversation_action

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | Yes | Conversation ID |
| `toolName` | string | Yes | Tool of an action: `dispatch`, `run_fleet_action`, `status`, `evaluate_vessel_health` or `discover_vessels` |
| `arguments` | object | No | The tool's arguments |

Sending it is the confirmation, so the action runs at once and is recorded as a proposal you approved. **Response:** the
proposal.

### approve_proposal

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | No | Conversation ID. With it, only a proposal of that conversation is found |
| `proposalId` | string | Yes | Proposal ID (`aap_`) |
| `reason` | string | No | Why, for the employee to read (2000 characters) |
| `argumentsBasis` | string | No | `ArgumentsBasis` of the proposal as you read it. When the proposal asks for something else by now, the answer is `Conflict` with the code `ProposalChanged` and nothing runs |

A person's act: a token needs a lent `Proposal` approval. Runs the proposed tool now, as the approving user. **Response:** the proposal with its outcome. `Conflict` when it was
already decided, when its deadline has passed, with the code `Stale` when what it was based on has moved, or with the code
`ProposalChanged` when its tool or arguments are no longer those of `argumentsBasis`.

### deny_proposal

| Parameter | Type | Required | Description |
|---|---|---|---|
| `conversationId` | string | No | Conversation ID. With it, only a proposal of that conversation is found |
| `proposalId` | string | Yes | Proposal ID (`aap_`) |
| `reason` | string | No | Why, for the employee to read (2000 characters) |

The proposed tool never runs. **Response:** the denied proposal (its stored status is `Rejected`).

### answer_inbox_item

Answers an inbox item with one of the options its kind declares. The answer is carried out by the tool of that kind, under
the same rules: an approval is a person's act, and a token needs the matching [lent approval](AUTHORITY.md#lending-an-approval-to-a-harness-token).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `itemId` | string | Yes | `Id` of the inbox item |
| `option` | string | Yes | One of the item's `Options` |
| `reason` | string | No | Why. A mission review and a deployment keep it as the comment, a proposal shows it to the employee |
| `choice` | string | No | What some options need, such as the action of a model alert |
| `argumentsBasis` | string | No | For `approve` of a proposal: the item's `ArgumentsBasis` as you read it. Refused with `ProposalChanged` when the proposal asks for something else by now |

| `Kind` | Options | A token may give it when |
|---|---|---|
| `proposal` | `approve`, `deny` | `Proposal` is lent for `approve` |
| `proposal` | `approve_and_allow` | Never. It needs a signed-in person, on REST |
| `review` | `approve`, `deny` | `MissionReview` is lent for `approve` |
| `deployment_approval` | `approve`, `deny` | `Deployment` is lent for `approve` |
| `cli_permission` | `allow_once`, `deny` | `CommandRequest` is lent for `allow_once` |
| `cli_permission` | `allow_for_conversation`, `allow_and_remember` | Never |
| `escalation` | `choose` (with `choice`, the number of the option), `answer` (with `reason`) | Never |
| `dispute` | `uphold`, `overrule`, `amend_plan`, `amend_specification` (each with `reason`) | Never |
| `guard_freeze`, `lineage_renewal` | `release`, `raise_limit` (with `choice`, the new limit), and for a frozen lineage `close_lineage` | Never |
| `landing_failed` | `retry_landing`, `cancel` | Always |
| `wake_attention` | `resume`, `pause` | Always |
| `failed` | `restart` | Always |
| `model_alert` | `apply` (with `choice`), `ignore` | Always |

**Response:** `InboxAnswer` with the item, the option and, for a proposal, its outcome.

### snooze_inbox_item

Hides an item from your own inbox. Nobody else's inbox changes, and nothing is answered.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `itemId` | string | Yes | `Id` of the inbox item |
| `minutes` | integer | No | 0 to 43200, default 1440. 0 shows it again |

### explain_proposal

For runs. Adds a reason or a deadline to a proposal that the calling employee made.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `proposalId` | string | Yes | Proposal ID (`aap_`) |
| `reason` | string | No | Why it should be approved (2000 characters) |
| `expiresInMinutes` | integer | No | Deadline of the offer. When it passes, the proposal is `Expired`, which is not a denial |

### dispatch

Dispatch a new voyage with missions to a vessel. This is the primary way to assign work to the Armada system.

Optional `approvalOptions` has `approveAll` (default false), `timeoutSeconds` (10 to 3600, default 600), and `timeoutDecision` (`Deny` by default, or `Approve`). It persists per voyage and applies to tool permissions and human mission reviews, including later pipeline stages and rework. It leaves automated checks, endpoint restrictions, merge and deployment policies intact. `approveAll` and timeout `Approve` require an administrator's own credentials; captain session tokens cannot enable them. Omitting the object preserves existing behavior. See [per-run approvals](REST_API.md#per-run-approvals) for timeout and cancellation semantics.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "title": {
      "type": "string",
      "description": "Voyage title"
    },
    "description": {
      "type": "string",
      "description": "Voyage description"
    },
    "vesselId": {
      "type": "string",
      "description": "Target vessel ID"
    },
    "missions": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "title": { "type": "string" },
          "description": { "type": "string" }
        }
      }
    },
    "pipelineId": {
      "type": "string",
      "description": "Optional pipeline ID to use for this voyage (overrides vessel/fleet default)"
    },
    "pipeline": {
      "type": "string",
      "description": "Optional pipeline name to use for this voyage (convenience alias for pipelineId -- resolves by name)"
    },
    "selectedPlaybooks": {
      "type": "array",
      "description": "Optional ordered playbook selections to apply to every created mission",
      "items": {
        "type": "object",
        "properties": {
          "playbookId": { "type": "string" },
          "deliveryMode": { "type": "string" }
        },
        "required": ["playbookId", "deliveryMode"]
      }
    },
    "draft": { "type": "boolean", "description": "True to create the voyage empty and add its missions later with create_mission and voyageId. Without it vesselId and at least one mission are required. Default false." },
    "objectiveId": {
      "type": "string",
      "description": "Optional objective (obj_ prefix) to link this voyage to; must exist. Parity with REST dispatch."
    },
    "captainAssignments": {
      "type": "array",
      "description": "Optional per-employee captain overrides. Each entry binds a pipeline step (employee) to a preferred captain and a fallback tier.",
      "items": {
        "type": "object",
        "properties": {
          "employeeName": { "type": "string", "description": "Employee name the override applies to (e.g. Software Engineer, Principal Architect, Code Reviewer)" },
          "captainId": { "type": "string", "description": "Preferred captain id (cpt_ prefix), or omit for tier-only routing" },
          "fallbackTier": { "type": "string", "description": "Fallback tier when the preferred captain is busy: Economy, Standard, or Premium" },
          "strictCaptain": { "type": "boolean", "description": "Wait for the named captain, login or runtime instead of falling back (default false)" },
          "loginId": { "type": "string", "description": "Any captain on this runtime login (rlg_ prefix); use instead of captainId" },
          "runtime": { "type": "string", "description": "Any captain of this runtime; use instead of captainId and loginId" },
          "model": { "type": "string", "description": "Optional exact model narrowing runtime" },
          "strategy": { "type": "string", "description": "FirstAvailable, MostRemainingAllowance (Lowest usage per login) or MostUsedAllowance (Drain one login first); omit for the server setting" }
        },
        "required": ["employeeName"]
      }
    }
  },
  "required": ["title"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `title` | string | Yes | Voyage title |
| `description` | string | No | Voyage description |
| `vesselId` | string | Yes, unless a draft | Target vessel ID (prefix `vsl_`) |
| `draft` | boolean | No | `true` to create the voyage empty and add its missions later with `create_mission` and `voyageId`; it then takes no `missions`. Default `false` |
| `missions` | array | Yes, unless a draft | At least one. Array of mission objects with `title` and optional `description`, `requestedCaptainId` (runs this mission, the first stage in a pipeline, overriding employee priorities), `tier` (minimum captain tier for every stage), `employee` (when every mission names one and no pipeline is given, each runs as one stage with its employee; a single-stage pipeline takes it; a multi-stage pipeline ignores it), `mode` (`Implementation` by default, or the read-only report modes `Audit` and `Research`), `startFromMissionId` (a finished mission whose work has not landed: start from its branch), and `ownedPaths` (the files or directories it may change, shared docs included: give it for every mission that changes files, because the overlap check uses it). List the unfinished missions of the vessel first. |
| `pipelineId` | string | No | Pipeline ID to use for this voyage (overrides vessel/fleet default) |
| `pipeline` | string | No | Pipeline name to use (convenience alias for `pipelineId`, resolved by name; a bad name is rejected) |
| `objectiveId` | string | No | Objective (prefix `obj_`) to link this voyage to; must exist |
| `selectedPlaybooks` | array | No | Ordered playbook selections with `playbookId` and `deliveryMode` |
| `captainAssignments` | array | No | Per-employee captain overrides. Array of `{ employeeName` (required)`, captainId, fallbackTier` (`Economy`/`Standard`/`Premium`)` }` that binds a pipeline step (employee) to a preferred captain and a fallback tier. Applied before the first stage is assigned. |
| `landingMode` | string | No | `LocalMerge`, `MergeAndPush`, `PullRequest`, `MergeQueue`, or `None` for this voyage (overrides the vessel and server default) |
| `isEvaluation` | boolean | No | `true` for evaluation work (fixture battery, model evaluation): the voyage and every mission it creates are flagged `IsEvaluation`, and their stage outcomes never count as production data. Default `false` |

> **Parity with REST.** This tool and `POST /api/v1/voyages` funnel through the same validation: a linked
> objective must exist, a pipeline name must resolve, and a request with no vessel or no missions is refused
> unless `draft` is `true`. Both surfaces accept and reject the same inputs; only the error
> shape differs (structured `{ "Error": ..., "ErrorCode": ... }` here, HTTP status codes over REST).

**Example Input:**

```json
{
  "title": "Implement authentication",
  "description": "Add JWT auth to the API",
  "vesselId": "vsl_abc123def456ghi789jk",
  "selectedPlaybooks": [
    {
      "playbookId": "pbk_abc123",
      "deliveryMode": "InlineFullContent"
    }
  ],
  "missions": [
    {
      "title": "Add JWT middleware",
      "description": "Create middleware that validates JWT tokens on protected routes"
    },
    {
      "title": "Add login endpoint",
      "description": "Create POST /auth/login that returns a JWT"
    },
    {
      "title": "Add user registration",
      "description": "Create POST /auth/register with email/password"
    }
  ]
}
```

**Response:** [Voyage](#voyage) object. `Assigned` names who does each mission (`MissionId`, `Title`, `Employee`, `Duty`), and in `ChosenOver` the others who
stood for a duty when the dispatch named nobody, so a caller sees when Armada chose someone the person did not ask for.

**Captain targets (1.6.0).** Each `missions` item may carry `requestedCaptainId` and a `captainTarget` (see
[Captain targets](#captain-targets)); the target wins over `requestedCaptainId`. A top-level `captainTarget` is the
default for every mission that names neither. `captainAssignments` rows may name `captainId`, `loginId` or `runtime`
(with `model` and `strategy`), plus `strictCaptain`. An invalid target is `InvalidArgument` and creates nothing. Omitted,
dispatch routes exactly as in 1.5.0.

```json
{
  "title": "Review sweep",
  "vesselId": "vsl_abc123",
  "pipeline": "Reviewed",
  "captainTarget": { "kind": "Runtime", "runtime": "ClaudeCode", "strategy": "MostRemainingAllowance" },
  "captainAssignments": [ { "employeeName": "Code Reviewer", "runtime": "Codex" } ],
  "missions": [ { "title": "Fix flaky test", "description": "Stabilize the login test" } ]
}
```

---

### voyage_status

Get status of a specific voyage: the voyage with its mission counts. Missions are never embedded; read them one page at a
time with [enumerate](#enumerate) (`entityType` `missions`, `voyageId`).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "voyageId": {
      "type": "string",
      "description": "Voyage ID (vyg_ prefix)"
    },
    "summary": {
      "type": "boolean",
      "description": "Return a trimmed voyage with the counts (default true). Set false for the full voyage object with the counts."
    },
    "includeBlockers": {
      "type": "boolean",
      "description": "Add Blockers (VoyageBlockerReport): why the voyage is not finished, as get_voyage_blockers (default false)."
    }
  },
  "required": ["voyageId"]
}
```

| Parameter | Type | Required | Default | Description |
|---|---|---|---|---|
| `voyageId` | string | Yes | none | Voyage ID (prefix `vyg_`) |
| `summary` | boolean | No | `true` | Trimmed voyage (`Id`, `Title`, `Description`, `Status`, `CreatedUtc`, `LastUpdateUtc`, `ApprovalOptions`, `IsEvaluation`, `LastBlackBoxEntryId`) with the counts; `false` returns the full voyage with the counts |
| `includeBlockers` | boolean | No | `false` | Add `Blockers`, the [get_voyage_blockers](#get_voyage_blockers) report (1.7.0) |

Read the missions with [enumerate](#enumerate) (entityType `missions` and `voyageId`).

**Response:**

```json
{
  "Voyage": {
    "Id": "vyg_abc123def456ghi789jk",
    "Title": "Implement authentication",
    "Description": null,
    "Status": "InProgress",
    "CreatedUtc": "2026-03-07T12:00:00Z",
    "LastUpdateUtc": "2026-03-07T12:30:00Z"
  },
  "TotalMissions": 5,
  "MissionCountsByStatus": {
    "Pending": 1,
    "InProgress": 2,
    "Complete": 2
  }
}
```

| Field | Type | Description |
|---|---|---|
| `Voyage` | object | [Voyage](#voyage) object (a subset of its fields in summary mode). Both modes carry `LastBlackBoxEntryId`, the voyage's current [black box](#black-box) entry (null until a failure is captured) |
| `TotalMissions` | int | Total number of missions in this voyage |
| `MissionCountsByStatus` | object | Map of status string to count (at most one entry per mission status) |

An unknown voyage, or one outside the caller's scope, returns `{ "Error": "Voyage not found", "ErrorCode": "NotFound" }`.

---

### list_voyage_progress

Page through voyages with their mission counts. With no `status` the view is the active voyages (the ones `status`
counts in `ActiveVoyages`): InProgress first, then Open, newest first within each. A `status` selects one voyage status.
Same scope as `enumerate` voyages.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "maxResults": { "type": "integer", "description": "Most records to return (1 to 1000, default 10; out-of-range values are normalized)" },
    "skip": { "type": "integer", "description": "Records to pass over from the start (default 0). Not with continuationToken." },
    "continuationToken": { "type": "string", "description": "continuationToken of the last result, to read the next page." },
    "status": { "type": "string", "description": "Building, Open, InProgress, Complete, Failed, or Cancelled" },
    "order": { "type": "string", "description": "CreatedDescending (default) or CreatedAscending" },
    "includeBlockers": { "type": "boolean", "description": "Add each voyage's Blockers (VoyageBlockerReport); maxResults is then at most 100 (default false)." }
  }
}
```

**Response:** `{ "MaxResults", "Skip", "ContinuationToken", "TotalRecords", "Objects": [VoyageProgress] }`, each object the
voyage with `TotalMissions`, `CompletedMissions`, `FailedMissions`, `InProgressMissions`, `MissionCountsByStatus`,
`VesselId` and `VesselCount` (as `GET /api/v1/voyages/{id}`), and `Blockers` with `includeBlockers` (1.7.0). An unknown
`status` or `order` returns `InvalidArgument`. With `includeBlockers` a `maxResults` above 100 is lowered to 100.

---

### get_voyage_blockers

Why a voyage is not finished (1.7.0): the [VoyageBlockerReport](../docs/REST_API.md#voyageblockerreport), as
`GET /api/v1/voyages/{id}/blockers`. One blocker per unfinished stage that is not simply running, with its `Reason`
(`WaitingForCapacity`, `WaitingOnDependency`, `HeldForReview`, `AwaitingLanding`, `LandingInProgress`, `LandingFailed`,
`BackingOff`, `OverBudget`, `PausedForPerson`, `RecoveryPending`, `NoEligibleCaptain`, `Unknown`), `MissionId`,
`SinceUtc`, `EstimatedClearUtc` when computable, a one-sentence `Summary`, and `Actions` (each an existing endpoint:
retry landing, approve the review, restart with a longer budget or a chosen captain). The stage holding the voyage
longest comes first; stages that only wait on another stage come after. A finished voyage has none. Read only.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "voyageId": { "type": "string", "description": "Voyage ID (vyg_ prefix)" }
  },
  "required": ["voyageId"]
}
```

An unknown voyage, or one outside the caller's scope, returns `{ "Error": "Voyage not found", "ErrorCode": "NotFound" }`.

---

### mission_status

Get status of a specific mission.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": {
      "type": "string",
      "description": "Mission ID"
    },
    "includeWaits": {
      "type": "boolean",
      "description": "Include Waits, the mission's 100 most recent waits, oldest first (default false)"
    }
  },
  "required": ["missionId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID (prefix `msn_`) |
| `includeWaits` | boolean | No | Include `Waits`, the 100 most recent waits, oldest first (default false) |

**Response:** [Mission](#mission) object, or `{ "Error": "Mission not found", "ErrorCode": "NotFound" }` if the ID does not exist. `LastBlackBoxEntryId` names the mission's current [black box](#black-box) entry (`bbx_`) after a failure was captured (null otherwise); pass it, or the mission id, to `get_blackbox`.

> **Note:** The `DiffSnapshot` field is excluded from status responses to keep payloads compact. Use `get_mission_diff` to retrieve the full diff.

---

### evaluate_autoland

Dry-run the vessel's auto-land predicate against a mission's captured diff without landing it. Returns whether the change would auto-land unattended and, if not, the hold reason. A mission that changed no file reports `Land: true`: auto-land holds nothing it has no change to decide on.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": { "type": "string", "description": "Mission ID (msn_ prefix)" }
  },
  "required": ["missionId"]
}
```

**Response:** `{ "Land": true }` or `{ "Land": false, "HoldReason": "..." }`, or `{ "Error": "Mission not found", "ErrorCode": "NotFound" }` / `{ "Error": "Mission does not have an associated vessel", "ErrorCode": "Conflict" }`.

---

### get_fleet

Get one fleet and the number of vessels it holds in the caller's scope (`VesselCount`). The vessels are not embedded:
page them with [`enumerate`](#enumerate) (`entityType` `vessels`, `fleetId`).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "fleetId": {
      "type": "string",
      "description": "Fleet ID"
    }
  },
  "required": ["fleetId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `fleetId` | string | Yes | Fleet ID (prefix `flt_`) |

**Response:**

```json
{
  "Fleet": {
    "Id": "flt_abc123def456ghi789jk",
    "Name": "Backend Services",
    "...": "..."
  },
  "VesselCount": 12
}
```

Returns `{ "Error": "Fleet not found", "ErrorCode": "NotFound" }` if the ID does not exist.

| Field | Type | Description |
|---|---|---|
| `fleet` | object | [Fleet](#fleet) object |
| `vesselCount` | number | Vessels in this fleet visible to the caller |

---

### add_vessel

Register a new vessel (git repository) in a fleet.

`serializeOverlappingMissions` defaults to `true` when omitted. Set it to `false` for warnings without automatic dependency chaining. `update_vessel` preserves the stored value when omitted.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": {
      "type": "string",
      "description": "Display name for the vessel"
    },
    "repoUrl": {
      "type": "string",
      "description": "Git repository URL (HTTPS or SSH)"
    },
    "fleetId": {
      "type": "string",
      "description": "Fleet ID to add the vessel to"
    },
    "defaultBranch": {
      "type": "string",
      "description": "Default branch name (defaults to main)"
    },
    "projectContext": {
      "type": "string",
      "description": "Project context describing architecture, key files, and dependencies"
    },
    "styleGuide": {
      "type": "string",
      "description": "Style guide describing naming conventions, patterns, and library preferences"
    },
    "workingDirectory": {
      "type": "string",
      "description": "Optional local directory where completed mission changes will be pulled after merge. When repoUrl is a local clone (a file:// URL or an existing local path) and this is omitted, it is set automatically to that local clone so the vessel is immediately usable (e.g. for Rebuild Armada)."
    },
    "gitHubTokenOverride": {
      "type": "string",
      "description": "Optional per-vessel GitHub token override. Leave unset to use the global configured token."
    },
    "maxParallelVoyages": { "type": "integer", "description": "Admitted voyage groups; 0 is unlimited; default 1" },
    "maxParallelMissionsPerVoyage": { "type": "integer", "description": "Running missions per voyage; 0 is unlimited; default 4" },
    "enableModelContext": {
      "type": "boolean",
      "description": "Enable model context accumulation -- agents will update context with key information discovered during missions (default true)"
    },
    "defaultPipelineId": {
      "type": "string",
      "description": "Default pipeline ID for voyages dispatched to this vessel"
    }
  },
  "required": ["name", "repoUrl", "fleetId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Display name for the vessel |
| `repoUrl` | string | Yes | Git repository URL (HTTPS or SSH) |
| `fleetId` | string | Yes | Fleet ID to add the vessel to (prefix `flt_`) |
| `defaultBranch` | string | No | Default branch name (defaults to `"main"`) |
| `projectContext` | string | No | Project context describing architecture, key files, and dependencies |
| `styleGuide` | string | No | Style guide describing naming conventions, patterns, and library preferences |
| `workingDirectory` | string | No | Optional local directory where completed mission changes will be pulled after merge. When `repoUrl` is a local clone (a `file://` URL or an existing local path) and this is omitted, it is set automatically to that local clone so the vessel is immediately usable (e.g. for Rebuild Armada). |
| `testCommand`, `lintCommand`, `auditCommand` | string | No | Per-vessel command for the Test, Lint and Audit intents. It wins over a script in the repository and the ecosystem default |
| `serializeOverlappingMissions` | boolean | No | Chain a dispatched mission after an active one whose files it overlaps, instead of running both in parallel (default true; false only reports the overlap) |
| `gitHubTokenOverride` | string | No | Optional per-vessel GitHub token override. The raw token is accepted on create but never returned by MCP reads. |
| `maxParallelVoyages` | integer | No | Admitted voyage groups, 0..1000; zero unlimited; negative becomes 1; configured default (1) on creation |
| `maxParallelMissionsPerVoyage` | integer | No | Running missions per voyage, same bounds; configured default (4) on creation |
| `enableModelContext` | boolean | No | Enable model context accumulation (default true) |
| `defaultPipelineId` | string | No | Default pipeline ID for voyages dispatched to this vessel |
| `workerEnvelope` | object | No | Default eligibility envelope of Build missions: `maxFiles` (integer 1-1000), `maxSteps` (integer 1-1000), `minServedContextTokens` (integer 1-100000000), `requiredTools` (array of `tools`, `mcp`). Only captains whose model profile meets it run Build missions on this vessel; the planner may tighten it per mission but never loosen it. Omit or pass `{}` for no envelope. Out-of-range values or unknown tools return an `InvalidArgument` tool error |

**Example Input:**

```json
{
  "name": "payment-service",
  "repoUrl": "git@github.com:org/payment-service.git",
  "fleetId": "flt_abc123def456ghi789jk",
  "defaultBranch": "main",
  "gitHubTokenOverride": "ghp_example"
}
```

**Response:** The newly created [Vessel](#vessel) object. `repoUrl` is required by the input schema. An unknown or invisible `fleetId` returns `{ "Error": "Fleet not found", "ErrorCode": "NotFound" }`. `LocalPath` is never set by this tool. A taken name returns `{ "Error": "A vessel named '...' already exists.", "ErrorCode": "Conflict", "Code": "DuplicateEntity" }`.

---

### scaffold_vessel

Create a new repository and register it as a vessel. See [NEW_REPOSITORIES.md](NEW_REPOSITORIES.md).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Repository name |
| `account` | string | Yes | User or organization that owns it |
| `fleetId` | string | Yes | Fleet (`flt_` prefix) the vessel joins |
| `visibility` | string | No | `Private` (default), `Internal` or `Public` |
| `template` | string | No | Template the Admiral offers; omit to start from nothing |
| `description` | string | No | One line about the repository |
| `instructions` | string | No | What a mission writes before the first commit |
| `defaultBranch` | string | No | Default `main` |

**Response:** a `VesselScaffoldResult`: `outcome` (`Registered`, `Scaffolding` or `Proposed`), `scaffold`, `vessel`,
`proposalId`, `message`. A refusal is `InvalidArgument` with the problems. It takes an `idempotencyKey`.

### preview_vessel_scaffold

Takes the arguments of `scaffold_vessel` and creates nothing. **Response:** a `VesselScaffoldPreview`: `outcome`,
`request` with its defaults, `host`, `remoteUrl`, `problems` and `message`.

---

### discover_vessels

Discover git repositories on the Admiral host to onboard as vessels. Scans the given directories and roots breadth-first (skipping excluded and dot-prefixed folders and symbolic links, never descending into a repository), classifies each candidate, and saves the result as an import batch with status `Discovered`. Creates no vessels; call [import_vessels](#import_vessels) with the returned `BatchId`.

Requires a tenant admin caller. Every path must lie inside `import.allowedRoots` (or the user profile directory when none are configured). The rules, candidate statuses, and response shape match `POST /api/v1/vessels/import/discover` in [REST_API.md](REST_API.md#vessel-import).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "directories": { "type": "array", "items": { "type": "string" }, "description": "Absolute directories. A git repository becomes one candidate; any other directory is scanned like a root." },
    "roots": { "type": "array", "items": { "type": "string" }, "description": "Absolute roots to scan for git repositories." },
    "maxDepth": { "type": "integer", "description": "Maximum scan depth below each root (1-16, default Import.MaxDepth)" },
    "runInBackground": { "type": "boolean", "description": "Run discovery as a background job: returns jobId and the batch in status Discovering; poll the batch until it is Discovered or Failed" }
  }
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `directories` | string[] | One of the two | Absolute directories (`~` is expanded) |
| `roots` | string[] | One of the two | Absolute roots to scan |
| `maxDepth` | integer | No | Levels below each root to search, 1-16 |
| `runInBackground` | boolean | No | Default `false`. When `true`, returns at once with `RunsInBackground: true`, `JobId`, and the batch in status `Discovering` (no candidates); poll the batch until `Discovered` or `Failed` |

**Example Input:**

```json
{ "roots": ["/Users/alex/Code"], "maxDepth": 3 }
```

**Response:** `VesselImportDiscoverResponse`: `BatchId`, `Batch` (a [VesselImportBatch](#vesselimportbatch)), `Candidates` (array of [VesselImportItem](#vesselimportitem)), `Truncated` (true when the 1,000-candidate cap was reached; `directories` and `roots` together hold at most 1,000 paths, more is `InvalidArgument` with `Code` `CollectionLimitExceeded`), and `Hints` (`{Code, Message}`; codes `PathNotVisibleToAdmiral`, `CandidateLimitReached`).

On failure returns `{ "Error": "...", "ErrorCode": "...", "Code": "..." }` with `Code` one of `InvalidRequest` (no paths, too many paths, or a relative path), `PathNotAllowed` (`ErrorCode` `Forbidden`), or `HarborNotSupported`, or `{ "Error": "discover_vessels requires a tenant admin", "ErrorCode": "Forbidden" }`.

---

### import_vessels

Import candidates from a [discover_vessels](#discover_vessels) batch as vessels. Each vessel gets `RepoUrl` = the origin URL (or the local path when there is no origin), `WorkingDirectory` = the discovered path, `DefaultBranch` = the inferred default branch, and no `LocalPath`, so deleting the vessel never removes the checkout. Paths that already have a vessel are recorded as `SkippedExisting`, so repeating an import is safe. Unselected candidates are recorded as `SkippedNotSelected`.

Selections at or below `import.inlineBatchLimit` (default 25) run inline and return every item; larger selections run as a background job and return immediately with `RunsInBackground: true` and a `JobId`. Poll the batch with `enumerate` (`entityType: "vessel_import_batch"`) or `GET /api/v1/vessels/import/batches/{id}`.

Requires a tenant admin caller.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "batchId": { "type": "string", "description": "Batch ID (vib_ prefix) from discover_vessels" },
    "paths": { "type": "array", "items": { "type": "string" }, "description": "Candidate paths to import, exactly as returned by discover_vessels" },
    "allNew": { "type": "boolean", "description": "Import every candidate with status New (paths is then ignored)" },
    "fleetId": { "type": "string", "description": "Fleet ID (flt_ prefix) to assign the vessels to" },
    "defaultPipelineId": { "type": "string", "description": "Default pipeline ID (ppl_ prefix) for the vessels" },
    "landingMode": { "type": "string", "description": "Landing mode for the vessels: LocalMerge (merge into the working directory, no push), MergeAndPush (merge, then push), PullRequest, MergeQueue, or None" },
    "categorize": { "type": "boolean", "description": "After the import, have a captain analyze the selected repositories and recommend fleets (FleetCategorization job). Requires captainId" },
    "captainId": { "type": "string", "description": "Captain ID (cpt_ prefix) that recommends fleets; must exist in your tenant and should be Idle" },
    "prompt": { "type": "string", "description": "Categorization instructions; omit to use the import.fleet_categorization prompt template. The output-format contract is always appended" },
    "applyFleetsAutomatically": { "type": "boolean", "description": "Apply the recommended fleets automatically when categorization completes (default false: review, then call apply_fleet_recommendations)" }
  },
  "required": ["batchId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `batchId` | string | Yes | Batch ID (`vib_` prefix) |
| `paths` | string[] | Unless `allNew` | Candidate paths to import |
| `allNew` | boolean | No | Import every candidate with status `New` |
| `fleetId` | string | No | Fleet to assign the vessels to (must exist in the tenant) |
| `defaultPipelineId` | string | No | Default pipeline for the vessels |
| `landingMode` | string | No | `LocalMerge`, `MergeAndPush`, `PullRequest`, `MergeQueue`, or `None` |
| `categorize` | boolean | No | Recommend fleets with a captain after the import (see [REST_API.md](REST_API.md#vessel-import), Fleet categorization) |
| `captainId` | string | With `categorize` | Captain that recommends fleets; must exist in the tenant |
| `prompt` | string | No | Instructions for the captain; default is the `import.fleet_categorization` prompt template |
| `applyFleetsAutomatically` | boolean | No | Apply the recommendations as soon as the captain finishes |

**Example Input:**

```json
{ "batchId": "vib_mut1abcd_Rp7EygrpeVo", "allNew": true, "fleetId": "flt_abc123" }
```

**Response:** `VesselImportResponse`: `BatchId`, `JobId` (null when inline), `RunsInBackground`, `Batch` (with `Status`, `CreatedCount`, `SkippedCount`, `FailedCount`), and `Items` (every [VesselImportItem](#vesselimportitem) with its `Outcome`, `OutcomeReason`, and `VesselId`; empty for a background import).

On failure returns `{ "Error": "...", "ErrorCode": "...", "Code": "..." }` with `Code` one of `InvalidRequest` (no paths, a path not in the batch, an unknown fleet or landing mode, or `allNew` with no New candidates), `BatchNotFound`, or `BatchBusy` (the batch is already being imported, is still discovering, or has a categorization running). A categorization with a missing or unknown captain returns `InvalidRequest` before any vessel is created.

---

### categorize_vessel_import

Run or retry fleet categorization for an import batch whose import finished: a captain reads a generated manifest of the batch's selected repositories in a scratch directory and recommends fleets (a `FleetCategorization` background job). Omitted arguments reuse the batch's previous captain, prompt, and auto-apply choice. Poll the batch until `CategorizationStatus` is `Completed`, `Failed`, or `Applied`; cancel with the job cancel endpoint. Requires a tenant admin caller.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "batchId": { "type": "string", "description": "Batch ID (vib_ prefix)" },
    "captainId": { "type": "string", "description": "Captain ID (cpt_ prefix); omit to reuse the previous captain" },
    "prompt": { "type": "string", "description": "Instructions; omit to reuse the previous run's instructions" },
    "applyFleetsAutomatically": { "type": "boolean", "description": "Apply the recommendations automatically when the run completes" }
  },
  "required": ["batchId"]
}
```

**Response:** the [VesselImportBatch](#vesselimportbatch) with `CategorizationStatus: "Pending"` and `CategorizationJobId`. On failure `{ "Error", "ErrorCode", "Code" }` with `BatchNotFound`, `BatchBusy` (import not finished or categorization already running), or `InvalidRequest` (no captain known, or the captain does not exist).

---

### apply_fleet_recommendations

Apply fleet recommendations to an import batch. Pass `fleets` to apply an edited list, or omit it to apply the captain's stored recommendations unchanged. Each fleet is reused when the tenant already has a fleet with the same name (case-insensitive) and created otherwise; each listed vessel is assigned to it. A fleet named `Uncategorized` is never created (its vessels keep their fleet). Requires a tenant admin caller.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "batchId": { "type": "string", "description": "Batch ID (vib_ prefix)" },
    "fleets": {
      "type": "array",
      "description": "Fleets to apply; omit to apply the stored recommendations",
      "items": {
        "type": "object",
        "properties": {
          "name": { "type": "string", "description": "Fleet name" },
          "description": { "type": "string", "description": "Description for a newly created fleet" },
          "vesselIds": { "type": "array", "items": { "type": "string" }, "description": "Vessel IDs (vsl_ prefix) from the batch" }
        },
        "required": ["name", "vesselIds"]
      }
    }
  },
  "required": ["batchId"]
}
```

**Example Input:**

```json
{ "batchId": "vib_mut1abcd_Rp7EygrpeVo", "fleets": [ { "name": "Payments Platform", "vesselIds": ["vsl_mut1b000_Q2w3e4r5t6y"] } ] }
```

**Response:** `FleetRecommendationApplyResult`: `BatchId`, `Fleets` (created or reused), `CreatedFleetIds`, `Assignments` (`VesselId`, `VesselName`, `FleetId`, `FleetName`, `PreviousFleetId`), and `Batch`. On failure `{ "Error", "ErrorCode", "Code" }` with `BatchNotFound`, `BatchBusy` (discovery, import, or categorization still running), or `InvalidRequest` (unnamed fleet, a vessel listed twice or not in the batch, or no stored recommendations).

#### VesselImportBatch

| Field | Type | Description |
|---|---|---|
| `Id` | string | `vib_` prefix |
| `TenantId`, `UserId` | string | Owner |
| `Status` | string | `Discovering`, `Discovered`, `Importing`, `Completed`, `CompletedWithFailures`, `Failed` |
| `HarborId`, `FleetId`, `JobId` | string | Discovery host (null = Admiral), assigned fleet, background import job |
| `DiscoveryJobId`, `Truncated`, `ErrorMessage` | string, bool, string | Background discovery job, candidate cap reached, and why discovery or the import failed |
| `CategorizationStatus` | string | `None`, `Pending`, `Running`, `Completed`, `Failed`, `Applied` |
| `CategorizationCaptainId`, `CategorizationJobId` | string | Captain and job of the latest categorization run |
| `CategorizationPrompt`, `CategorizationApplyAutomatically`, `CategorizationError` | string, bool, string | Instructions used, auto-apply choice, and failure reason |
| `CategorizationStartedUtc`, `CategorizationCompletedUtc` | datetime | Categorization timestamps |
| `RequestedPathCount`, `CandidateCount`, `CreatedCount`, `SkippedCount`, `FailedCount` | int | Counts from discovery and the latest import |
| `CreatedUtc`, `LastUpdateUtc`, `CompletedUtc` | datetime | Timestamps |

#### VesselImportItem

| Field | Type | Description |
|---|---|---|
| `Id` | string | `vii_` prefix |
| `BatchId` | string | Owning batch |
| `Path` | string | Normalized absolute path with on-disk casing |
| `ProposedName` | string | Folder name made unique within the tenant (`-2`, `-3`, ...) |
| `RemoteUrl`, `DefaultBranch` | string | Origin URL (null when none) and inferred default branch |
| `CandidateStatus` | string | `New`, `AlreadyOnboarded`, `Worktree`, `ArmadaManaged`, `NotFound`, `NotGit`, `AccessDenied` |
| `ExistingVesselId` | string | Matching existing vessel, or null |
| `Outcome` | string | `Pending`, `Created`, `SkippedExisting`, `SkippedNotSelected`, `Failed` |
| `OutcomeReason` | string | `VesselAlreadyExists`, `NotSelected`, `NotImportable`, `PathMissing`, `CreateFailed`, `Cancelled`, or null |
| `OutcomeMessage` | string | Diagnostic text, or null |
| `VesselId` | string | Vessel created for this item, or null |
| `Selected` | bool | The operator selected this candidate in the latest import |

---

### delete_event

Delete a single event by ID.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "eventId": {
      "type": "string",
      "description": "Event ID to delete (evt_ prefix)"
    }
  },
  "required": ["eventId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `eventId` | string | Yes | Event ID to delete (prefix `evt_`) |

**Response:**

```json
{
  "Status": "deleted",
  "EventId": "evt_abc123def456ghi789jk"
}
```

Returns `{ "Error": "Event not found", "ErrorCode": "NotFound" }` if the event does not exist.

---

### delete_events

Delete multiple events by ID. Returns a summary of deleted and skipped entries.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "ids": { "type": "array", "items": { "type": "string" }, "description": "List of event IDs to delete (evt_ prefix)" }
  },
  "required": ["ids"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ids` | string[] | Yes | List of event IDs to delete (prefix `evt_`) |

At most 1000 ids; more returns `ErrorCode` `InvalidArgument` with `Code` `CollectionLimitExceeded` and deletes nothing, so `Skipped` holds at most 1000 entries.

**Response:**

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": [
    { "Id": "evt_xyz789", "Reason": "Not found" }
  ]
}
```

Returns `{ "Error": "ids is required and must not be empty", "ErrorCode": "InvalidArgument" }` if no IDs are provided.

---

### stop_captain

Stop a specific captain agent.

The mission the captain was running is set to `Cancelled` with failure kind `OperatorAction`, and its failure reason records who stopped it, through which surface, and when (for example `Stopped by operator (usr_...) via stop_captain (MCP) at 2026-10-28T02:37:59Z.`). A `mission.stopped_by_operator` event carries the same data. Before the dock is reclaimed, uncommitted work in it is committed to the mission branch as `WIP: preserved on operator stop` and pushed, best effort; the commit hash is added to the failure reason and the event. A [freeze](#freezes-and-lineages) with `cancel` does the same for every mission it stops.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "captainId": {
      "type": "string",
      "description": "Captain ID to stop"
    }
  },
  "required": ["captainId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `captainId` | string | Yes | Captain ID to stop (prefix `cpt_`) |

**Response:**

```json
{
  "Status": "stopped",
  "CaptainId": "cpt_abc123def456ghi789jk"
}
```

---

### release_captain

Lift a captain's quarantine, returning it to the Idle pool so tier selection can hand it work again. Captains are auto-quarantined on provider usage-limit / auth failures (until the parsed reset time or a configured backoff) and on crash loops; this manually clears that state.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "captainId": { "type": "string", "description": "Captain ID (cpt_ prefix)" }
  },
  "required": ["captainId"]
}
```

**Response:** The updated [Captain](#captain) object, or `{ "Status": "not_quarantined", "CaptainId": "..." }` when the captain was not quarantined, or `{ "Error": "Captain not found", "ErrorCode": "NotFound" }`.

---

### cancel_mission

Cancel a specific mission.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": {
      "type": "string",
      "description": "Mission ID to cancel"
    }
  },
  "required": ["missionId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID to cancel (prefix `msn_`) |

Returns the cancelled mission. Cancelling stops the mission's agent first: the captain's process is stopped through the lifecycle that owns it (on its Harbor when it runs there) and the exit is confirmed, then the captain is released when it holds no other active mission, then the mission is set to `Cancelled`. The dock is kept for inspection. When the stop is not confirmed (for example the owning Harbor is disconnected), nothing changes and the cancel is refused, so no other work is assigned to a captain whose agent may still run. Returns `{ "Error": "Mission not found", "ErrorCode": "NotFound" }` if the ID does not exist, and `ErrorCode` `Conflict` when the agent did not confirm it stopped.

**Response:** The updated [Mission](#mission) object with status `Cancelled`.

---

### restart_mission

Restart a Failed, LandingFailed, or Cancelled mission, resetting it to `Pending` for re-dispatch, or start a `Pending` mission as it is. A stage held `Blocked` after its time budget (`FailureKind` `MaxRuntimeExceeded`) can be restarted too (1.7.0): it continues on its branch, optionally with a longer `stageBudgetMinutes` or a `requestedCaptainId`. Optionally update the title and description (instructions) before restarting. A failed or cancelled mission has the captain assignment, dock, PR URL, commit, failure, review, and timing fields cleared; a Pending one keeps every other field. A later pipeline stage keeps the previous stage's branch (a first stage starts on a fresh branch), a finished voyage is reopened, and the stages cancelled because this one failed are restored to Pending. The mission is then dispatched at once when a captain is free under the normal dispatch rules, and the result shows it `Assigned` or `InProgress`; otherwise it stays `Pending` (not an error) for the regular dispatcher. `Conflict` for any other status.

A checking stage (Test, Lint, ReviewUsability) that failed because it reported a blocking product defect (`FailureKind` `JudgeRejected` with a standalone `[ARMADA:STAGE-OUTCOME] BLOCKED` line, for example after the automatic rework budget ran out) is not re-run on the unchanged product code: the restart sends the work back to its Build stage as one more operator-approved rework round on the preserved branch (normal captain routing, outside the automatic budget), followed by a fresh verifier and the stages that followed the blocked one. The blocked stage keeps its affected case and becomes produced work, the voyage is reopened, and the result is the new rework Worker mission (a different id). A given description is added to that Worker as operator guidance; the title is ignored. `Conflict` when the Worker cannot be found in the dependency chain.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": {
      "type": "string",
      "description": "Mission ID to restart"
    },
    "title": {
      "type": "string",
      "description": "Optional new title. Omit to keep original."
    },
    "description": {
      "type": "string",
      "description": "Optional new description/instructions. Omit to keep original."
    },
    "stageBudgetMinutes": {
      "type": "integer",
      "minimum": 1,
      "maximum": 1440,
      "description": "Optional new stage budget in minutes for a stage held over its budget; must exceed the time the stage already ran."
    },
    "requestedCaptainId": {
      "type": "string",
      "description": "Optional captain (cpt_ prefix) to run the stage; it becomes a strict Captain target."
    }
  },
  "required": ["missionId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID to restart (prefix `msn_`) |
| `title` | string | No | New mission title. Omit to keep the original. |
| `description` | string | No | New description/instructions. Omit to keep the original. |
| `stageBudgetMinutes` | integer | No | New stage budget (1 to 1440) above the time the stage already ran; clears its reroute exclusions (1.7.0) |
| `requestedCaptainId` | string | No | Captain to run the stage as a strict pin; clears its reroute exclusions (1.7.0) |

Returns `{ "Error": "Mission not found", "ErrorCode": "NotFound" }` if the mission does not exist, `InvalidArgument` for a budget out of range or not above the time already run or an unknown captain, and `Conflict` for a mission that is not Pending, Failed, LandingFailed, Cancelled, or a stage held over its time budget.

A mission that an employee restarts runs under the authority of that employee, with what follows it in the voyage (2.0.0): its captains, and whether the work may land. A `requestedCaptainId` from a person lifts the limit on captains.

**Response:** The updated [Mission](#mission) object with status `Pending`.

---

### retry_landing

Land the finished work of a mission that did not land: a landing that failed, or one that is held (`LandingHeld`, 2.0.0) because the employee that asked for the work may not land it. The call allows a held landing. It rebases the mission branch onto the current target and lands it. An employee needs `Land` for the landing mode in effect, or `OpenPullRequest` for pull requests.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": { "type": "string", "description": "Mission ID (msn_ prefix) to retry landing for" }
  },
  "required": ["missionId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID to retry landing for (prefix `msn_`) |

**Response:** `{ "Success": true, "Mission": { "...": "..." } }` where `Success` reports whether the landing succeeded and `Mission` is the refreshed [Mission](#mission) object. Returns `{ "Error": "Landing service not configured", "ErrorCode": "Unavailable" }` when the landing service is unavailable.

---

### cancel_voyage

Cancel an entire voyage and its `Pending`, `Assigned`, and `Blocked` missions, each the same way `cancel_mission` does (a running agent is stopped first). Missions that are running, in review or landing go on: `ContinuingMissions` counts them and `Continuing` names the first 20; `cancel_mission` stops one. A mission whose agent did not confirm it stopped is left unchanged and counted in `NotCancelledMissions`; read which missions remain with `enumerate` (missions, `voyageId`, `status`).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "voyageId": {
      "type": "string",
      "description": "Voyage ID to cancel"
    }
  },
  "required": ["voyageId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `voyageId` | string | Yes | Voyage ID to cancel (prefix `vyg_`) |

Returns `{ "Error": "Voyage not found", "ErrorCode": "NotFound" }` if the ID does not exist.

**Response:**

```json
{
  "Voyage": {
    "Id": "vyg_abc123def456ghi789jk",
    "Title": "Implement authentication",
    "Status": "Cancelled",
    "...": "..."
  },
  "CancelledMissions": 3,
  "NotCancelledMissions": 0,
  "FirstNotCancelledReason": null,
  "ContinuingMissions": 1,
  "Continuing": [{ "Id": "msn_ghi789", "Title": "Add login form", "Status": "InProgress" }]
}
```

| Field | Type | Description |
|---|---|---|
| `Voyage` | object | The updated [Voyage](#voyage) object with status `Cancelled` |
| `CancelledMissions` | int | Number of missions that were cancelled |
| `NotCancelledMissions` | int | Number of Pending, Assigned, or Blocked missions that could not be cancelled |
| `FirstNotCancelledReason` | string | The first such mission and why, or null |

---

### purge_voyage

Permanently delete a voyage and all its missions from the database. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "voyageId": { "type": "string", "description": "Voyage ID (vyg_ prefix)" }
  },
  "required": ["voyageId"]
}
```

**Response:**

```json
{ "Status": "deleted", "VoyageId": "vyg_...", "MissionsDeleted": 3 }
```

---

### delete_voyages

Permanently delete multiple voyages and their associated missions from the database by ID. Voyages that are Open/InProgress or have active missions are skipped. Returns a summary of deleted and skipped entries. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "ids": { "type": "array", "items": { "type": "string" }, "description": "List of voyage IDs to delete (vyg_ prefix)" }
  },
  "required": ["ids"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ids` | string[] | Yes | List of voyage IDs to delete (prefix `vyg_`) |

At most 1000 ids; more returns `ErrorCode` `InvalidArgument` with `Code` `CollectionLimitExceeded` and deletes nothing, so `Skipped` holds at most 1000 entries.

**Response:**

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": [
    { "Id": "vyg_xyz789", "Reason": "Cannot delete voyage while status is Open. Cancel the voyage first." }
  ]
}
```

Returns `{ "Error": "ids is required and must not be empty", "ErrorCode": "InvalidArgument" }` if no IDs are provided.

---

### create_fleet

Create a new fleet (collection of repositories).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Fleet name" },
    "description": { "type": "string", "description": "Fleet description" }
  },
  "required": ["name"]
}
```

**Response:** [Fleet](#fleet) object. A taken name returns `{ "Error": "A fleet named '...' already exists.", "ErrorCode": "Conflict", "Code": "DuplicateEntity" }`.

---

### update_fleet

Update an existing fleet's name or description.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "fleetId": { "type": "string", "description": "Fleet ID (flt_ prefix)" },
    "name": { "type": "string", "description": "New fleet name" },
    "description": { "type": "string", "description": "New fleet description" },
    "defaultPipelineId": { "type": "string", "description": "Default pipeline ID for voyages dispatched to vessels in this fleet" }
  },
  "required": ["fleetId"]
}
```

**Response:** Updated [Fleet](#fleet) object, or `{ "Error": "Fleet not found", "ErrorCode": "NotFound" }`. A taken name returns `{ "Error": "A fleet named '...' already exists.", "ErrorCode": "Conflict", "Code": "DuplicateEntity" }`.

---

### delete_fleet

Delete a fleet by ID.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "fleetId": { "type": "string", "description": "Fleet ID (flt_ prefix)" }
  },
  "required": ["fleetId"]
}
```

**Response:**

```json
{ "Status": "deleted", "FleetId": "flt_..." }
```

---

### delete_fleets

Permanently delete multiple fleets from the database by ID. Returns a summary of deleted and skipped entries. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "ids": { "type": "array", "items": { "type": "string" }, "description": "List of fleet IDs to delete (flt_ prefix)" }
  },
  "required": ["ids"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ids` | string[] | Yes | List of fleet IDs to delete (prefix `flt_`) |

**Response:**

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": [
    { "Id": "flt_xyz789", "Reason": "Not found" }
  ]
}
```

Returns `{ "Error": "ids is required and must not be empty", "ErrorCode": "InvalidArgument" }` if no IDs are provided. `ids` holds at most 1000 entries; a longer list returns `ErrorCode` `InvalidArgument` with `Code` `CollectionLimitExceeded` and deletes nothing. `Skipped` is bounded by the request.

---

### get_vessel

Get details of a specific vessel (repository).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Vessel ID (vsl_ prefix)" }
  },
  "required": ["vesselId"]
}
```

**Response:** [Vessel](#vessel) object, or `{ "Error": "Vessel not found", "ErrorCode": "NotFound" }`.

---

### update_vessel

Update an existing vessel's properties.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Vessel ID (vsl_ prefix)" },
    "name": { "type": "string", "description": "New display name" },
    "repoUrl": { "type": "string", "description": "New repository URL" },
    "defaultBranch": { "type": "string", "description": "New default branch" },
    "projectContext": { "type": "string", "description": "New project context" },
    "styleGuide": { "type": "string", "description": "New style guide" },
    "workingDirectory": { "type": "string", "description": "New local directory where completed mission changes will be pulled after merge" },
    "gitHubTokenOverride": { "type": "string", "description": "Optional per-vessel GitHub token override. Empty string clears the existing override." },
    "maxParallelVoyages": { "type": "integer", "description": "Admitted voyage groups; 0 is unlimited" },
    "maxParallelMissionsPerVoyage": { "type": "integer", "description": "Running missions per voyage; 0 is unlimited" },
    "enableModelContext": { "type": "boolean", "description": "Enable or disable model context accumulation" },
    "modelContext": { "type": "string", "description": "Agent-accumulated context about this repository" },
    "testCommand": { "type": "string", "description": "Per-vessel command for the Test intent" },
    "lintCommand": { "type": "string", "description": "Per-vessel command for the Lint intent" },
    "auditCommand": { "type": "string", "description": "Per-vessel command for the Audit intent" },
    "landingMode": { "type": "string", "description": "LocalMerge, PullRequest, MergeQueue, None, MergeAndPush, or Default to clear it" },
    "serializeOverlappingMissions": { "type": "boolean", "description": "Chain a dispatched mission after an active one whose files it overlaps; false only reports overlaps" },
    "defaultPipelineId": { "type": "string", "description": "Default pipeline ID for voyages dispatched to this vessel" },
    "autoLandEnabled": { "type": "boolean", "description": "Whether the auto-land predicate gates unattended landing on this vessel" },
    "autoLandMaxFiles": { "type": "integer", "description": "Maximum number of changed files that may auto-land unattended (0 = no limit)" },
    "autoLandMaxLines": { "type": "integer", "description": "Maximum number of changed lines that may auto-land unattended (0 = no limit)" },
    "autoLandPathAllowGlobs": { "type": "array", "items": { "type": "string" }, "description": "Glob patterns a changed path must match to be auto-landable" },
    "autoLandPathDenyGlobs": { "type": "array", "items": { "type": "string" }, "description": "Glob patterns that force a hold: a change touching any matching path never auto-lands" },
    "definitionOfDoneEnabled": { "type": "boolean", "description": "Run the in-dock build + unit tests before acceptance; a failure blocks landing with a classified reason (Compile/TestFail/Timeout/Infra)" },
    "definitionOfDoneBuildCommand": { "type": "string", "description": "Shell command that builds the project inside the mission checkout (e.g. dotnet build)" },
    "definitionOfDoneTestCommand": { "type": "string", "description": "Shell command that runs unit tests inside the mission checkout (e.g. dotnet test)" },
    "definitionOfDoneTimeoutSeconds": { "type": "integer", "description": "Per-phase timeout in seconds, clamped to [30, 7200] (default 1800)" },
    "workerEnvelope": { "type": "object", "description": "Default eligibility envelope of Build missions (maxFiles, maxSteps, minServedContextTokens, requiredTools). The object replaces the stored envelope; pass {} to clear it; omit it to keep the stored value." }
  },
  "required": ["vesselId"]
}
```

`workerEnvelope` fields: `maxFiles` and `maxSteps` (integers 1-1000) guide the planner's slicing and the reviewer; `minServedContextTokens` (integer 1-100000000) and `requiredTools` (array of `tools`, `mcp`) restrict which captains may run Build missions (the captain's model profile must record at least that served context and those capabilities). Out-of-range values or unknown tools return an `InvalidArgument` tool error and nothing is saved.

**Response:** Updated [Vessel](#vessel) object, or `{ "Error": "Vessel not found", "ErrorCode": "NotFound" }`. A taken name returns `{ "Error": "A vessel named '...' already exists.", "ErrorCode": "Conflict", "Code": "DuplicateEntity" }`.

When `gitHubTokenOverride` is omitted, MCP preserves the current stored override. Send `""` to clear the override and fall back to the global `gitHubToken` from Armada configuration.

---

### update_vessel_context

Update a vessel's project context and style guide without modifying other properties.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Vessel ID (vsl_ prefix)" },
    "projectContext": { "type": "string", "description": "Project context describing architecture, key files, and dependencies" },
    "styleGuide": { "type": "string", "description": "Style guide describing naming conventions, patterns, and library preferences" },
    "modelContext": { "type": "string", "description": "Agent-accumulated context about this repository -- key information discovered during missions" }
  },
  "required": ["vesselId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselId` | string | Yes | Vessel ID (prefix `vsl_`) |
| `projectContext` | string | No | Project context describing architecture, key files, and dependencies |
| `styleGuide` | string | No | Style guide describing naming conventions, patterns, and library preferences |
| `modelContext` | string | No | Agent-accumulated context about this repository |

**Response:** Updated [Vessel](#vessel) object, or `{ "Error": "Vessel not found", "ErrorCode": "NotFound" }`.

---

### delete_vessel

Delete a vessel by ID.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Vessel ID (vsl_ prefix)" }
  },
  "required": ["vesselId"]
}
```

**Response:**

```json
{ "Status": "deleted", "VesselId": "vsl_...", "WarningCount": 0, "Warnings": null }
```

When a cleanup step could not complete (a mission that could not be stopped or deleted, a dock that could not be purged,
a directory left in place), `WarningCount` counts them and `Warnings` lists the first 50.

---

### delete_vessels

Permanently delete multiple vessels from the database by ID. Returns a summary of deleted and skipped entries. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "ids": { "type": "array", "items": { "type": "string" }, "description": "List of vessel IDs to delete (vsl_ prefix)" }
  },
  "required": ["ids"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ids` | string[] | Yes | List of vessel IDs to delete (prefix `vsl_`) |

**Response:**

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": [
    { "Id": "vsl_xyz789", "Reason": "Not found" }
  ]
}
```

Returns `{ "Error": "ids is required and must not be empty", "ErrorCode": "InvalidArgument" }` if no IDs are provided. `ids` holds at most 1000 entries; a longer list returns `ErrorCode` `InvalidArgument` with `Code` `CollectionLimitExceeded` and deletes nothing. `Skipped` is bounded by the request.

---

### vessel_health

Get one vessel's health: the row with effective (override-aware) statuses, the raw findings, the manual overrides, and `DependencyCount`. Dependency rows are not embedded; page them with [`list_vessel_dependencies`](#list_vessel_dependencies). The former `includeDependencies` argument was removed. The row and finding fields, enum spellings, and detail codes match `GET /api/v1/vessels/{id}/health` in [REST_API.md](REST_API.md#vessel-health). To list vessels by health, use [`enumerate`](#enumerate) with `entityType` `vessel_health`.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Vessel ID (vsl_ prefix)" }
  },
  "required": ["vesselId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselId` | string | Yes | Vessel ID (prefix `vsl_`) |

**Response:**

```json
{
  "Health": { "VesselId": "vsl_...", "OverallStatus": "Fail", "DependencyStatus": "Fail", "OutdatedCount": 23, "...": "..." },
  "Findings": [ { "Criterion": "Dependencies", "Status": "Fail", "DetailCode": "OutdatedPackages", "ValueA": 23, "ValueB": 5, "...": "..." } ],
  "Overrides": [],
  "DependencyCount": 30
}
```

Returns `{ "Error": "Vessel not found", "ErrorCode": "NotFound" }` when the vessel is not in the caller's tenant.

---

### list_vessel_dependencies

List one page of a vessel's outdated or vulnerable dependency rows from its last health evaluation, cut in the database
and ordered by ecosystem, package name, then project path. Same rows as `GET /api/v1/vessels/{id}/health/dependencies`.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Vessel ID (vsl_ prefix)" },
    "maxResults": { "type": "integer", "description": "Most records to return, 1 to 1000 (default 10)" },
    "skip": { "type": "integer", "description": "Records to pass over from the start (default 0). Not with continuationToken." },
    "continuationToken": { "type": "string", "description": "continuationToken of the last result, to read the next page." }
  },
  "required": ["vesselId"]
}
```

**Response:** the standard page shape.

```json
{
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": "eyJ2IjoxLCJsIjoi...",
  "TotalRecords": 30,
  "Objects": [ { "Ecosystem": "NuGet", "PackageName": "Newtonsoft.Json", "CurrentVersion": "12.0.1", "LatestVersion": "13.0.4", "Drift": "Major", "IsVulnerable": true, "Severity": "High", "...": "..." } ]
}
```

Returns `{ "Error": "Vessel not found", "ErrorCode": "NotFound" }` when the vessel is not in the caller's tenant.

---

### evaluate_vessel_health

Start a background vessel health evaluation job for specific vessels, a fleet, or every active vessel in the tenant. Only one evaluation runs per tenant at a time; when one is already running, nothing starts and `AlreadyRunning` is `true` with the running job's ID. Requires a tenant admin (or global admin) caller.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselIds": { "type": "array", "items": { "type": "string" }, "description": "Vessel IDs to evaluate (default: all active vessels)" },
    "fleetId": { "type": "string", "description": "Evaluate the active vessels of this fleet (ignored when vesselIds is set)" },
    "force": { "type": "boolean", "description": "Force dependency and vulnerability checks even when fresh (default true)" }
  }
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselIds` | string[] | No | Evaluate exactly these vessels |
| `fleetId` | string | No | Evaluate the fleet's active vessels |
| `force` | boolean | No | Run dependency checks even when the manifests are unchanged and fresh (default `true`) |

**Response:**

```json
{ "JobId": "job_...", "AlreadyRunning": false, "VesselCount": 12 }
```

Poll the job with `enumerate` (`entityType` `jobs`) or `GET /api/v1/jobs/{id}`. Returns `{ "Error": "...", "ErrorCode": "NotFound" }` for an unknown vessel or fleet.

---

### set_vessel_health_override

Set, or with `remove` set to `true` remove, a manual status override for one criterion or for `Overall`. Effective statuses are recomputed immediately from the stored findings. Requires a tenant admin (or global admin) caller.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Vessel ID (vsl_ prefix)" },
    "criterion": { "type": "string", "description": "GitDivergence, WorkingTree, Branches, CommitRecency, Dependencies, Vulnerabilities, TestInfrastructure, ContinuousIntegration, ArmadaReadiness, MissionOutcomes, or Overall" },
    "status": { "type": "string", "description": "Pass, Warn, Fail, NotApplicable, or Unknown (required unless remove is true)" },
    "note": { "type": "string", "description": "Optional note explaining the override" },
    "remove": { "type": "boolean", "description": "Remove the override instead of setting it (default false)" }
  },
  "required": ["vesselId", "criterion"]
}
```

**Response:**

```json
{
  "Health": { "VesselId": "vsl_...", "OverallStatus": "Pass", "DependencyStatus": "Pass", "...": "..." },
  "Overrides": [ { "Criterion": "Dependencies", "Status": "Pass", "Note": "Pinned on purpose", "...": "..." } ]
}
```

Returns an error object with `ErrorCode` `InvalidArgument` for an unknown criterion or a missing or invalid status, `Forbidden` for a non-admin caller, and `NotFound` for a vessel outside the caller's tenant.

---

### create_mission

Create and dispatch a standalone mission to a vessel. The Admiral assigns a captain and sets up a worktree.

From the run of an employee (2.0.0), `voyageId` must name a voyage of its own lineage (`Forbidden`). The work may use only the captains its `ChooseCaptain` authority reaches, and without authority to land it the finished work is held (`LandingHeld`). The same terms apply to `dispatch`.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "title": { "type": "string", "description": "Mission title" },
    "description": { "type": "string", "description": "Mission description/instructions" },
    "vesselId": { "type": "string", "description": "Target vessel ID (vsl_ prefix)" },
    "voyageId": { "type": "string", "description": "Optional voyage ID to associate with (vyg_ prefix)" },
    "employee": { "type": "string", "description": "Employee for this mission (e.g. Software Engineer, Principal Architect, Code Reviewer, QA Engineer)" },
    "mode": { "type": "string", "description": "Execution mode: Implementation (default), Audit, or Research. Audit and Research are read-only modes that produce a written report instead of a commit; their empty diff is treated as success, not a no-op failure." },
    "tier": { "type": "string", "description": "Optional minimum captain tier for this mission (Economy, Standard, or Premium); only captains at or above it are assigned" },
    "requestedCaptainId": { "type": "string", "description": "Optional preferred captain (cpt_ prefix); when busy, dispatch falls back by tier" },
    "captainTarget": { "type": "object", "description": "Optional captain target (kind, captainId, loginId, runtime, model, strategy, strict). Wins over requestedCaptainId" },
    "isEvaluation": { "type": "boolean", "description": "True for evaluation work: the mission's stage outcomes never count as production data. A mission added to an evaluation voyage is flagged regardless. Default false." },
    "duty": { "type": "string", "description": "Duty of the work (default: the employee's first). With no employee, the built-in employee of the duty does it" },
    "workspaceKind": { "type": "string", "enum": ["Dock", "Scratch", "None"], "description": "Where the work runs: a worktree of the vessel (default), a plain directory, or nowhere. Nothing lands from the last two" },
    "workspace": { "type": "object", "description": "Of a Scratch workspace: template, seedArtifactIds, persistent" },
    "parentMissionId": { "type": "string", "description": "Optional parent mission in the same voyage, or a standalone one on the same vessel. The new mission waits until the parent's last stage finishes; a failed or cancelled parent cancels it" },
    "branchStrategy": { "type": "string", "description": "New (default), ContinueParent or ForkFromParent" },
    "workerEnvelope": { "type": "object", "description": "Optional eligibility envelope for this mission (maxFiles, maxSteps, minServedContextTokens, requiredTools); it may only tighten the vessel default." },
    "selectedPlaybooks": {
      "type": "array",
      "description": "Optional ordered playbook selections for this mission",
      "items": {
        "type": "object",
        "properties": {
          "playbookId": { "type": "string" },
          "deliveryMode": { "type": "string" }
        },
        "required": ["playbookId", "deliveryMode"]
      }
    }
  },
  "required": ["title", "description"]
}
```

`vesselId` is required when `workspaceKind` is `Dock`.

**Response:** [Mission](#mission) object. Without `tier` the mission routes to any idle captain (treated as `Standard`).
The returned mission carries `isEvaluation`: true when the argument was set or `voyageId` names an evaluation voyage.
`workerEnvelope` has the same fields as on `add_vessel`; omit it or pass `{}` to use the vessel default. A looser or invalid envelope returns an `InvalidArgument` tool error (the same reason as REST dispatch) and no mission is created.

**1.6.0:** `requestedCaptainId` and `captainTarget` (see [Captain targets](#captain-targets)) choose who runs the
mission; an invalid target is `InvalidArgument`.

---

### update_mission

Update an existing mission's metadata fields. Operational fields (status, timestamps, captain assignment) are managed by the system and cannot be overwritten.

The run of an employee needs `Dispatch` authority and changes only missions of its own lineage (2.0.0). It cannot change their voyage, vessel, parent, branch or pull request.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": { "type": "string", "description": "Mission ID (msn_ prefix)" },
    "title": { "type": "string", "description": "New mission title" },
    "description": { "type": "string", "description": "New mission description/instructions" },
    "vesselId": { "type": "string", "description": "New target vessel ID (vsl_ prefix)" },
    "voyageId": { "type": "string", "description": "New voyage association (vyg_ prefix)" },
    "priority": { "type": "integer", "description": "New priority (lower is higher priority)" },
    "branchName": { "type": "string", "description": "Git branch name for this mission" },
    "prUrl": { "type": "string", "description": "Pull request URL" },
    "parentMissionId": { "type": "string", "description": "Parent mission ID for sub-tasks (msn_ prefix)" },
    "employee": { "type": "string", "description": "Employee ID or name for this mission (e.g. Software Engineer, Principal Architect, Code Reviewer, QA Engineer). The employee and the duty can only change until the mission starts (Conflict after that)" },
    "duty": { "type": "string", "description": "Duty of the work (default: the employee's first). With no employee, the built-in employee of the duty does it" },
    "mode": { "type": "string", "description": "Execution mode: Implementation, Audit, or Research (read-only report modes)" },
    "workerEnvelope": { "type": "object", "description": "Eligibility envelope for this mission. The object replaces the mission's envelope; pass {} to clear it; omit it to keep the stored value." }
  },
  "required": ["missionId"]
}
```

| Parameter | Required | Description |
|---|---|---|
| `missionId` | Yes | Mission ID (msn_ prefix) |
| `title` | No | New mission title |
| `description` | No | New mission description/instructions |
| `vesselId` | No | New target vessel ID |
| `voyageId` | No | New voyage association |
| `priority` | No | New priority (lower = higher priority) |
| `branchName` | No | Git branch name |
| `prUrl` | No | Pull request URL |
| `parentMissionId` | No | Parent mission ID for sub-tasks |
| `employee` | No | Employee ID or name. An unknown or retired one, or one without the duty, is `InvalidArgument`. Another employee or duty on a mission that has started is `Conflict` |
| `duty` | No | Duty of the work. Alone, it goes to the built-in employee for it |
| `mode` | No | Execution mode: Implementation, Audit, or Research |
| `workerEnvelope` | No | Eligibility envelope (same fields as `add_vessel`). Replaces the mission's envelope, `{}` clears it, omitted keeps it. It may only tighten the vessel default (`InvalidArgument` otherwise) and may only change while the mission is Pending, or Assigned and not started (`Conflict` otherwise) |

**Response:** Updated [Mission](#mission) object, or `{ "Error": "Mission not found", "ErrorCode": "NotFound" }`.

---

### purge_mission

Permanently delete a mission from the database. This cannot be undone.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": { "type": "string", "description": "Mission ID (msn_ prefix)" }
  },
  "required": ["missionId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID to delete (prefix `msn_`) |

**Response:**

```json
{ "Status": "deleted", "MissionId": "msn_..." }
```

Returns `{ "Error": "Mission not found", "ErrorCode": "NotFound" }` if the ID does not exist.

---

### delete_missions

Permanently delete multiple missions from the database by ID. Returns a summary of deleted and skipped entries. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "ids": { "type": "array", "items": { "type": "string" }, "description": "List of mission IDs to delete (msn_ prefix)" }
  },
  "required": ["ids"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ids` | string[] | Yes | List of mission IDs to delete (prefix `msn_`) |

At most 1000 ids; more returns `ErrorCode` `InvalidArgument` with `Code` `CollectionLimitExceeded` and deletes nothing, so `Skipped` holds at most 1000 entries.

**Response:**

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": [
    { "Id": "msn_xyz789", "Reason": "Not found" }
  ]
}
```

Returns `{ "Error": "ids is required and must not be empty", "ErrorCode": "InvalidArgument" }` if no IDs are provided.

---

### approve_mission_review

Approve a mission waiting at a pipeline review gate (status `Review`). A non-final stage continues to the next stage with this stage's branch, diff, and output; a final stage continues to landing. A person's act: a harness token needs a lent `MissionReview` approval, and run tokens get `Forbidden`, so a captain can never pass its own gate (also refused inside conversations).

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID (`msn_`) |
| `comment` | string | No | Reviewer comment |
| `seenReviewUtc` | string | No | `ReviewRequestedUtc` of the mission you read; refused with `Stale` when the stage ran again since |
| `conditional` | boolean | No | Approve with conditions: the comment is added as guidance for the following stages |

**Response:** the mission. `Conflict` when it is not in `Review`.

### deny_mission_review

Deny a mission waiting at a review gate. `RetryStage` runs the stage again on the same branch with the comment added to its instructions; `FailPipeline` fails the mission and cancels the following stages. Same caller rules as `approve_mission_review`.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `missionId` | string | Yes | Mission ID (`msn_`) |
| `comment` | string | No | What to change |
| `seenReviewUtc` | string | No | As for `approve_mission_review` |
| `action` | string | No | `RetryStage` or `FailPipeline`; defaults to the stage's configured action |

**Response:** the mission.

### transition_mission_status

Transition a mission to a new status with validation. The rules are `MissionStateMachine`'s, shared with
`PUT /api/v1/missions/{id}/status` and the WebSocket `transition_mission_status` command; the tool description lists them
generated from the same source.

**Valid transitions:**

| From | To |
|---|---|
| Pending | Assigned, Blocked, Cancelled |
| Blocked | Pending, Cancelled |
| Assigned | InProgress, Cancelled |
| InProgress | WorkProduced, Testing, Review, Complete, Failed, Cancelled |
| WorkProduced | PullRequestOpen, Complete, LandingFailed, Cancelled |
| PullRequestOpen | Complete, LandingFailed, Cancelled |
| Testing | Review, InProgress, Complete, Failed |
| Review | Complete, InProgress, Failed |
| LandingFailed | WorkProduced, Complete, Failed, Cancelled |
| Verifying | InProgress, WorkProduced, Complete, Failed, Cancelled |
| WaitingForApproval, AwaitingAnswer, AwaitingAmendment | Cancelled |

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": { "type": "string", "description": "Mission ID (msn_ prefix)" },
    "status": { "type": "string", "description": "Target status" }
  },
  "required": ["missionId", "status"]
}
```

**Response:** Updated [Mission](#mission) object, or an error object if the transition is invalid.

---

### get_mission_diff

Get the git diff of changes made by a captain for a mission. Returns a saved diff when available; otherwise reads the live worktree on its owning Admiral or Harbor host. An offline or unsupported Harbor returns an actionable Unavailable error rather than claiming its worktree was reclaimed.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": { "type": "string", "description": "Mission ID (msn_ prefix)" }
  },
  "required": ["missionId"]
}
```

**Response:**

```json
{
  "MissionId": "msn_...",
  "Branch": "armada/msn_...",
  "Diff": "diff --git a/file.cs b/file.cs\n..."
}
```

---

### get_mission_log

Get the session log for a mission. Supports pagination.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": { "type": "string", "description": "Mission ID (msn_ prefix)" },
    "lines": { "type": "integer", "description": "Number of lines to return (default 100)" },
    "offset": { "type": "integer", "description": "Line offset to start from (default 0)" },
    "formatted": { "type": "boolean", "description": "Apply the readable runtime-log formatter (resolve tool names per runtime, redact secret-shaped values, drop noise) instead of returning raw lines (default false)" }
  },
  "required": ["missionId"]
}
```

**Response:**

```json
{
  "MissionId": "msn_...",
  "Log": "line1\nline2\n...",
  "Lines": 100,
  "TotalLines": 2345
}
```

---

### create_captain

Named CLI models are validated on the owner's eligible Harbor under normal launch routing, with a scratch directory and a 30-second process limit. Harbor-required deployments do not need that CLI on the Admiral host. Unavailable execution hosts return `RuntimeUnavailable`; a CLI-rejected model returns `ModelRejected`. Omitting the model retains the runtime default. Mux captain validation performs real backend inference with a bounded 120-second process deadline, separate from ten-second endpoint list/show metadata reads. Timeouts remain failures without automatic retries.

Register a new captain (AI agent).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Captain display name" },
    "runtime": { "type": "string", "description": "Agent runtime: ClaudeCode, Codex, Gemini, Cursor, Mux, OpenCode, Pi, ApiEndpoint, Custom" },
    "model": { "type": "string", "description": "Optional model override for this captain. When omitted, the runtime chooses automatically" },
    "modelEndpointId": { "type": "string", "description": "Managed inference endpoint ID (mep_ prefix) for an ApiEndpoint captain; employee priorities with runtime ApiEndpoint and this endpoint select it" },
    "reasoningEffort": { "type": "string", "description": "Reasoning effort: Off, Minimal, Low, Medium, or High. Translated per runtime (Claude thinking budget, Codex reasoning effort, Mux --effort). Ignored by runtimes without a control." },
    "tier": { "type": "string", "description": "Capability tier for dispatch routing: Economy, Standard, or Premium. Empty auto-classifies from the model name." },
    "loginId": { "type": "string", "description": "Runtime login (rlg_ prefix) the captain runs as; its runtime and host must match the captain's. Omit for the host default login" },
    "systemInstructions": { "type": "string", "description": "System instructions for this captain -- injected into every mission prompt to specialize behavior" },
    "allowedDuties": { "type": "array", "items": { "type": "string" }, "description": "Duties the captain may carry; an empty list allows every duty" },
    "muxEndpoint": { "type": "string", "description": "Named Mux endpoint for this captain" },
    "muxBaseUrl": { "type": "string", "description": "Optional Mux base URL override" },
    "muxAdapterType": { "type": "string", "description": "Optional Mux adapter type override" },
    "muxTemperature": { "type": "number", "description": "Optional Mux temperature override" },
    "muxMaxTokens": { "type": "integer", "description": "Optional Mux max tokens override" },
    "muxSystemPromptPath": { "type": "string", "description": "Optional Mux system prompt file path" },
    "muxApprovalPolicy": { "type": "string", "description": "Optional Mux approval policy override" }
  },
  "required": ["name"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Captain display name |
| `runtime` | string | No | Agent runtime: `ClaudeCode`, `Codex`, `Gemini`, `Antigravity`, `Cursor`, `Mux`, `OpenCode`, `Pi`, `ApiEndpoint`, or `Custom` |
| `model` | string | No | Optional model override. When omitted, the runtime chooses automatically |
| `reasoningEffort` | string | No | Reasoning effort: `Off`, `Minimal`, `Low`, `Medium`, or `High`. Translated to each runtime's native control at launch |
| `tier` | string | No | Capability tier for dispatch routing: `Economy`, `Standard`, or `Premium`. Empty/null auto-classifies from the model name |
| `systemInstructions` | string | No | System instructions injected into every mission prompt for this captain |
| `allowedDuties` | string[] | No | Duties the captain may carry, for example `["Build","Judge"]`; an empty list allows every duty |
| `muxEndpoint` | string | No | Named Mux endpoint to use for this captain (Mux runtime only) |
| `muxBaseUrl` | string | No | Optional Mux base URL override (Mux runtime only) |
| `muxAdapterType` | string | No | Optional Mux adapter type override (Mux runtime only) |
| `muxTemperature` | number | No | Optional Mux temperature override (Mux runtime only) |
| `muxMaxTokens` | integer | No | Optional Mux max tokens override (Mux runtime only) |
| `muxSystemPromptPath` | string | No | Optional Mux system prompt file path (Mux runtime only) |
| `muxApprovalPolicy` | string | No | Optional Mux approval policy override (Mux runtime only) |
| `firstResponseTimeoutMs` | integer | No | First-response timeout for stages this captain runs, in milliseconds (1.7.0), 1000 to 1800000; `0` clears it. A stage or employee setting wins over it |
| `stageBudgetMinutes` | integer | No | Run-time budget for stages this captain runs, in minutes (1.7.0), 1 to 1440; `0` clears it |
| `overrunAction` | string | No | `RerouteThenTierUp`, `WarnOnly` or `Fail` (1.7.0); an empty string clears it. Out of range or unknown values are `InvalidArgument` |
| `maxConcurrency` | integer | No | Most missions at once, 1 to 256 and at most the server's ceiling. Default 1 for a CLI captain, 4 for `ApiEndpoint` and `Mux` |
| `active` | boolean | No | Whether the captain may take new work (default true) |

**Response:** [Captain](#captain) object. Invalid or unavailable models are returned as MCP tool errors. A taken name returns `{ "Error": "A captain named '...' already exists.", "ErrorCode": "Conflict", "Code": "DuplicateEntity" }`. The Mux options apply only when `runtime` is `Mux`.

**1.6.0:** `loginId` binds the captain to a [runtime login](#runtime-logins). A login of another tenant, runtime or
host is `InvalidArgument` with `Code` `RuntimeLoginMismatch`.

---

### get_captain

Get details of a specific captain (AI agent). Since 1.6.0 the captain also carries the read-only `LaunchHarborId` (the
Harbor it launches on for runtime login purposes, null for the Admiral host) and `LaunchesOnAdmiral`, so a client can
offer only logins on the captain's host. `enumerate` captain rows carry the same fields.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "captainId": { "type": "string", "description": "Captain ID (cpt_ prefix)" }
  },
  "required": ["captainId"]
}
```

**Response:** [Captain](#captain) object, or `{ "Error": "Captain not found", "ErrorCode": "NotFound" }`.

---

### get_captain_tools

Describe the tool sources (`Servers`, at most 256) and tool counts of a specific captain, with one page of its named
tools (`Tools`: an `EnumerationResult` ordered by source kind, source, and name). The runtime is probed once and the
snapshot is reused for 60 seconds so further pages do not probe again; `refresh: true` probes again. Same contract as
`GET /api/v1/captains/{id}/tools`.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "captainId": { "type": "string", "description": "Captain ID (cpt_ prefix)" },
    "maxResults": { "type": "integer", "description": "Most tools to return, 1 to 1000 (default 10)" },
    "skip": { "type": "integer", "description": "Records to pass over from the start (default 0). Not with continuationToken." },
    "continuationToken": { "type": "string", "description": "continuationToken of the last result, to read the next page." },
    "sourceKind": { "type": "string", "description": "Only tools of this source kind: McpServer, RuntimeBuiltIn, or Internal" },
    "refresh": { "type": "boolean", "description": "true to probe the runtime again instead of reusing the recent snapshot" }
  },
  "required": ["captainId"]
}
```

**Response:** [CaptainToolAccessResult](#captaintoolaccessresult) object, `{ "Error": "Captain not found", "ErrorCode": "NotFound" }`, `InvalidArgument` for an unknown `sourceKind`, or `InvalidArgument` with `Code` `CollectionLimitExceeded` when the runtime reports more than 256 tool sources.

---

### get_captain_first_response

Observed time to first response (p50, p95, max) of a captain over its most recent stage attempts (1.7.0; the window is
`FirstResponseObservationWindow`, default 50). Display only: use it to choose a first-response timeout. Armada never
changes a setting from it. Same as `GET /api/v1/captains/{id}/first-response`.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `captainId` | string | Yes | Captain ID (prefix `cpt_`) |

**Response:** `FirstResponseObservation` (`SubjectId`, `SubjectKind`, `Window`, `Samples`, `P50Ms`, `P95Ms`, `MaxMs`,
`ComputedUtc`), or `NotFound`.

---

### get_captain_stage_speed

Observed stage duration of a captain per employee over its most recent completed stages (1.7.0; the window is
`StageDurationObservationWindow`, default 50), with the fleet median and a slow flag (p50 more than 5 times the fleet
median). Routing prefers the faster of otherwise equal captains and the `Fastest` strategy ranks by it. Same as
`GET /api/v1/captains/{id}/stage-speed`.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `captainId` | string | Yes | Captain ID (prefix `cpt_`) |
| `duty` | string | No | Only stages of this duty |

**Response:** `CaptainStageSpeed` (`CaptainId`, `Window`, `Employees` with `EmployeeName`, `Samples`, `P50Ms`, `P95Ms`,
`Ranked`, `FleetMedianMs`, `Slow`; `Slow`, `ComputedUtc`), or `NotFound`.

---

### get_stage_speed

Observed stage duration per employee of every captain with completed stages in the caller's tenant (1.7.0). Optional
`duty`: only stages of this duty. Same as `GET /api/v1/stage-speed`.

**Response:** `StageSpeedReport` (`Window`, `MinimumSamples`, `SlowFactor`, `Captains`, `ComputedUtc`).

---

### update_captain

Update a captain's properties (name, runtime, model, tier, allowed duties, Mux options). Operational fields (state, process, mission) are preserved.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "captainId": { "type": "string", "description": "Captain ID (cpt_ prefix)" },
    "name": { "type": "string", "description": "New display name" },
    "runtime": { "type": "string", "description": "New agent runtime: ClaudeCode, Codex, Gemini, Cursor, Mux, OpenCode, Pi, ApiEndpoint, Custom" },
    "model": { "type": "string", "description": "New optional model override for this captain" },
    "modelEndpointId": { "type": "string", "description": "Managed inference endpoint ID (mep_ prefix) for an ApiEndpoint captain; empty string clears it, omitting it keeps it" },
    "reasoningEffort": { "type": "string", "description": "Reasoning effort: Off, Minimal, Low, Medium, or High. Empty string clears it. Translated per runtime (Claude thinking budget, Codex reasoning effort, Mux --effort)." },
    "tier": { "type": "string", "description": "Capability tier: Economy, Standard, or Premium. Empty string clears it (auto-classify from model)." },
    "loginId": { "type": "string", "description": "Runtime login (rlg_ prefix) the captain runs as. Empty string returns it to the host default login; omit to keep" },
    "systemInstructions": { "type": "string", "description": "New system instructions for this captain" },
    "allowedDuties": { "type": "array", "items": { "type": "string" }, "description": "Duties the captain may carry; an empty list allows every duty" },
    "muxEndpoint": { "type": "string", "description": "Named Mux endpoint; empty string clears it" },
    "muxBaseUrl": { "type": "string", "description": "Optional Mux base URL override; empty string clears it" },
    "muxAdapterType": { "type": "string", "description": "Optional Mux adapter type override; empty string clears it" },
    "muxTemperature": { "type": "number", "description": "Optional Mux temperature override" },
    "muxMaxTokens": { "type": "integer", "description": "Optional Mux max tokens override" },
    "muxSystemPromptPath": { "type": "string", "description": "Optional Mux system prompt file path; empty string clears it" },
    "muxApprovalPolicy": { "type": "string", "description": "Optional Mux approval policy override; empty string clears it" }
  },
  "required": ["captainId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `captainId` | string | Yes | Captain ID (prefix `cpt_`) |
| `name` | string | No | New display name |
| `runtime` | string | No | New agent runtime: `ClaudeCode`, `Codex`, `Gemini`, `Antigravity`, `Cursor`, `Mux`, `OpenCode`, `Pi`, `ApiEndpoint`, or `Custom` |
| `model` | string | No | New optional model override. When omitted, the existing value is preserved |
| `reasoningEffort` | string | No | Reasoning effort: `Off`, `Minimal`, `Low`, `Medium`, or `High`. Empty string clears it |
| `tier` | string | No | Capability tier: `Economy`, `Standard`, or `Premium`. Empty string clears it (auto-classify from model) |
| `systemInstructions` | string | No | New system instructions for this captain |
| `allowedDuties` | string[] | No | Duties the captain may carry, for example `["Build","Judge"]`; an empty list allows every duty |
| `muxEndpoint` | string | No | Named Mux endpoint; empty string clears it (Mux runtime only) |
| `muxBaseUrl` | string | No | Optional Mux base URL override; empty string clears it (Mux runtime only) |
| `muxAdapterType` | string | No | Optional Mux adapter type override; empty string clears it (Mux runtime only) |
| `muxTemperature` | number | No | Optional Mux temperature override (Mux runtime only) |
| `muxMaxTokens` | integer | No | Optional Mux max tokens override (Mux runtime only) |
| `muxSystemPromptPath` | string | No | Optional Mux system prompt file path; empty string clears it (Mux runtime only) |
| `muxApprovalPolicy` | string | No | Optional Mux approval policy override; empty string clears it (Mux runtime only) |
| `firstResponseTimeoutMs` | integer | No | First-response timeout for stages this captain runs, in milliseconds (1.7.0), 1000 to 1800000; omitted keeps it and `0` clears it. A stage or employee setting wins over it |
| `stageBudgetMinutes` | integer | No | Run-time budget for stages this captain runs, in minutes (1.7.0), 1 to 1440; `0` clears it |
| `overrunAction` | string | No | `RerouteThenTierUp`, `WarnOnly` or `Fail` (1.7.0); an empty string clears it. Out of range or unknown values are `InvalidArgument` |
| `maxConcurrency` | integer | No | Most missions at once, 1 to 256 and at most the server's ceiling. A lower value stops no running work |
| `active` | boolean | No | Whether the captain may take new work. False stops no running work |

**Response:** Updated [Captain](#captain) object, or `{ "Error": "Captain not found", "ErrorCode": "NotFound" }`. A taken name returns `{ "Error": "A captain named '...' already exists.", "ErrorCode": "Conflict", "Code": "DuplicateEntity" }`. Invalid or unavailable models are returned as MCP tool errors. The Mux options apply only when the captain's `runtime` is `Mux`.

**1.6.0:** `loginId` changes the captain's [runtime login](#runtime-logins); an empty string returns it to the host
default login, and omitting it keeps the current one. A mismatched login is `InvalidArgument` with `Code`
`RuntimeLoginMismatch`.

---

### delete_captain

Delete a captain. If working, the captain is recalled first.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "captainId": { "type": "string", "description": "Captain ID (cpt_ prefix)" }
  },
  "required": ["captainId"]
}
```

**Response:**

```json
{ "Status": "deleted", "CaptainId": "cpt_..." }
```

---

### delete_captains

Permanently delete multiple captains from the database by ID. Captains that are Working or have active missions are skipped. Returns a summary of deleted and skipped entries. `ids` may hold at most 1000 entries; more is `InvalidArgument` with `Code` `CollectionLimitExceeded` and nothing is deleted. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "ids": { "type": "array", "items": { "type": "string" }, "description": "List of captain IDs to delete (cpt_ prefix)" }
  },
  "required": ["ids"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ids` | string[] | Yes | List of captain IDs to delete (prefix `cpt_`) |

**Response:**

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": [
    { "Id": "cpt_xyz789", "Reason": "Cannot delete captain while state is Working. Stop the captain first." }
  ]
}
```

Returns `{ "Error": "ids is required and must not be empty", "ErrorCode": "InvalidArgument" }` if no IDs are provided.

---

### get_captain_log

Get the current session log for a captain. Supports pagination.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "captainId": { "type": "string", "description": "Captain ID (cpt_ prefix)" },
    "lines": { "type": "integer", "description": "Number of lines to return (default 100)" },
    "offset": { "type": "integer", "description": "Line offset to start from (default 0)" }
  },
  "required": ["captainId"]
}
```

**Response:**

```json
{
  "CaptainId": "cpt_...",
  "Log": "line1\nline2\n...",
  "Lines": 100,
  "TotalLines": 567
}
```

---

### get_dock

Get a dock (git worktree) by ID.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "dockId": { "type": "string", "description": "Dock ID (dck_ prefix)" }
  },
  "required": ["dockId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `dockId` | string | Yes | Dock ID (prefix `dck_`) |

**Response:** Dock object, or `{ "Error": "Dock not found", "ErrorCode": "NotFound" }`.

---

### delete_dock

Delete a dock and clean up its git worktree. Blocked if the dock is actively in use by a captain.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "dockId": { "type": "string", "description": "Dock ID (dck_ prefix)" }
  },
  "required": ["dockId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `dockId` | string | Yes | Dock ID to delete (prefix `dck_`) |

**Response:**

```json
{ "Status": "deleted", "DockId": "dck_..." }
```

Returns `{ "Error": "Dock not found", "ErrorCode": "NotFound" }` if the ID does not exist.
Returns `{ "Error": "Cannot delete dock while it is actively in use by a captain", "ErrorCode": "Conflict" }` if the dock is active.

---

### purge_dock

Force purge a dock and its git worktree, even if a mission references it. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "dockId": { "type": "string", "description": "Dock ID (dck_ prefix)" }
  },
  "required": ["dockId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `dockId` | string | Yes | Dock ID to purge (prefix `dck_`) |

**Response:**

```json
{ "Status": "purged", "DockId": "dck_..." }
```

Returns `{ "Error": "Dock not found", "ErrorCode": "NotFound" }` if the ID does not exist.

---

### repair_dock

Repair a dock's git worktree to fix a corrupted or relocated registration. Non-destructive: no work is removed.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "dockId": { "type": "string", "description": "Dock ID (dck_ prefix)" }
  },
  "required": ["dockId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `dockId` | string | Yes | Dock ID to repair (prefix `dck_`) |

**Response:**

```json
{ "Status": "repaired", "DockId": "dck_..." }
```

Returns `{ "Error": "Dock not found", "ErrorCode": "NotFound" }` if the ID does not exist.

---

### unstick_dock

Unstick a wedged dock: release any captain still holding it back to Idle and reclaim its worktree so it stops pinning capacity. Committed branch history is preserved.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "dockId": { "type": "string", "description": "Dock ID (dck_ prefix)" }
  },
  "required": ["dockId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `dockId` | string | Yes | Dock ID to unstick (prefix `dck_`) |

**Response:**

```json
{ "Status": "unstuck", "DockId": "dck_..." }
```

`Status` is `reclaiming` when the worktree is not confirmed removed, for example because the dock's Harbor is offline. The captain is
released all the same, the dock stays in state `Reclaiming`, and Armada keeps trying. The dock's `ReclaimLastError` says why.

Returns `{ "Error": "Dock not found", "ErrorCode": "NotFound" }` if the ID does not exist.

---

### delete_docks

Permanently delete multiple docks and their git worktrees from the database by ID. Returns a summary of deleted and skipped entries. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "ids": { "type": "array", "items": { "type": "string" }, "description": "List of dock IDs to delete (dck_ prefix)" }
  },
  "required": ["ids"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `ids` | string[] | Yes | List of dock IDs to delete (prefix `dck_`) |

**Response:**

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": [
    { "Id": "dck_xyz789", "Reason": "Not found" }
  ]
}
```

Returns `{ "Error": "ids is required and must not be empty", "ErrorCode": "InvalidArgument" }` if no IDs are provided. `ids` holds at most 1000 entries; a longer list returns `ErrorCode` `InvalidArgument` with `Code` `CollectionLimitExceeded` and deletes nothing. `Skipped` is bounded by the request.

---

### get_playbook

Get a playbook by ID.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "id": { "type": "string", "description": "Playbook ID (pbk_ prefix)" }
  },
  "required": ["id"]
}
```

**Response:** [Playbook](#playbook) object, or `{ "Error": "Playbook not found: pbk_...", "ErrorCode": "NotFound" }`.

---

### create_playbook

Create a new markdown playbook in the default tenant context used by MCP.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "scope": { "type": "string", "enum": ["TenantWide", "UserSpecific"], "description": "Ownership: UserSpecific (only you) or TenantWide; a regular user can create only UserSpecific playbooks" },
    "fileName": { "type": "string", "description": "Markdown filename (must end with .md)" },
    "description": { "type": "string", "description": "Optional human-readable description" },
    "content": { "type": "string", "description": "Markdown content" },
    "active": { "type": "boolean", "description": "Whether the playbook is active" }
  },
  "required": ["fileName", "content"]
}
```

**Response:** [Playbook](#playbook) object, or an error such as `{ "Error": "A playbook with file name 'x.md' already exists.", "ErrorCode": "Conflict", "Code": "DuplicateEntity" }`.

---

### update_playbook

Update an existing playbook by ID.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "id": { "type": "string", "description": "Playbook ID (pbk_ prefix)" },
    "fileName": { "type": "string", "description": "Markdown filename (must end with .md)" },
    "description": { "type": "string", "description": "Optional human-readable description" },
    "content": { "type": "string", "description": "Markdown content" },
    "active": { "type": "boolean", "description": "Whether the playbook is active" }
  },
  "required": ["id"]
}
```

**Response:** Updated [Playbook](#playbook) object, or `{ "Error": "Playbook not found: pbk_...", "ErrorCode": "NotFound" }`. A taken file name returns `ErrorCode` `Conflict` with `Code` `DuplicateEntity`.

---

### delete_playbook

Delete a playbook by ID. Existing mission snapshots remain immutable.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "id": { "type": "string", "description": "Playbook ID (pbk_ prefix)" }
  },
  "required": ["id"]
}
```

**Response:**

```json
{ "Status": "deleted", "PlaybookId": "pbk_..." }
```

---

### get_workflow_profile

Get a workflow profile by ID, including every command stage checks run and its environments. Requires an authenticated
caller; a regular user sees the tenant's tenant-wide profiles plus their own user-specific ones, and another tenant's
profile is `NotFound`.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "id": { "type": "string", "description": "Workflow profile ID (wfp_ prefix)" }
  },
  "required": ["id"]
}
```

**Example:** `{ "id": "wfp_abc123" }`

**Response:** [WorkflowProfile](#workflowprofile) object, or `{ "Error": "Workflow profile not found", "ErrorCode": "NotFound" }`.

---

### create_workflow_profile

Create a workflow profile in the caller's tenant (a global admin may pass `tenantId`). Requires TenantAdmin, as
`POST /api/v1/workflow-profiles` does. The definition is validated first (the same `WorkflowProfileService` validation
REST uses): at least one command is required, `Fleet` scope needs `fleetId`, `Vessel` scope needs `vesselId`, environment
names must be unique, and required inputs must name known environments. A `fleetId` or `vesselId` outside the caller's
tenant is refused as `InvalidArgument` "... not found". Setting `isDefault` clears the default flag on the other profiles
at the same scope. `languageHints`, `requiredInputs`, `expectedArtifacts` and `environments` hold at most 256
entries each; more is `InvalidArgument` with `Code` `CollectionLimitExceeded` (also on `update_workflow_profile` and
`validate_workflow_profile`).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "tenantId": { "type": "string", "description": "Tenant to create the profile in (global admins only; ignored for everyone else)" },
    "name": { "type": "string", "description": "Human-readable profile name" },
    "description": { "type": "string", "description": "Optional description" },
    "scope": { "type": "string", "enum": ["Global", "Fleet", "Vessel"], "description": "Application scope: Global (default), Fleet (needs fleetId), or Vessel (needs vesselId)" },
    "fleetId": { "type": "string", "description": "Fleet ID for a Fleet-scoped profile (flt_ prefix)" },
    "vesselId": { "type": "string", "description": "Vessel ID for a Vessel-scoped profile (vsl_ prefix)" },
    "isDefault": { "type": "boolean", "description": "Whether this is the default profile at its scope" },
    "active": { "type": "boolean", "description": "Whether the profile is active (default true)" },
    "ownershipScope": { "type": "string", "enum": ["UserSpecific", "TenantWide"], "description": "Ownership: UserSpecific (only you) or TenantWide (default for administrators); only tenant and global admins may change it" },
    "languageHints": { "type": "array", "items": { "type": "string" } },
    "lintCommand": { "type": "string" },
    "buildCommand": { "type": "string" },
    "unitTestCommand": { "type": "string" },
    "abbreviatedUnitTestCommand": { "type": "string" },
    "integrationTestCommand": { "type": "string" },
    "e2eTestCommand": { "type": "string" },
    "migrationCommand": { "type": "string" },
    "securityScanCommand": { "type": "string" },
    "performanceCommand": { "type": "string" },
    "packageCommand": { "type": "string" },
    "deploymentVerificationCommand": { "type": "string" },
    "rollbackVerificationCommand": { "type": "string" },
    "publishArtifactCommand": { "type": "string" },
    "releaseVersioningCommand": { "type": "string" },
    "changelogGenerationCommand": { "type": "string" },
    "requiredInputs": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "provider": { "type": "string", "enum": ["EnvironmentVariable", "FilePath", "DirectoryPath", "AwsSecretsManager", "AzureKeyVaultSecret", "HashiCorpVault", "OnePassword"] },
          "key": { "type": "string" },
          "environmentName": { "type": "string" },
          "description": { "type": "string" }
        },
        "required": ["key"]
      }
    },
    "expectedArtifacts": { "type": "array", "items": { "type": "string" } },
    "environments": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "environmentName": { "type": "string" },
          "deployCommand": { "type": "string" },
          "rollbackCommand": { "type": "string" },
          "smokeTestCommand": { "type": "string" },
          "healthCheckCommand": { "type": "string" },
          "deploymentVerificationCommand": { "type": "string" },
          "rollbackVerificationCommand": { "type": "string" }
        },
        "required": ["environmentName"]
      }
    }
  },
  "required": ["name"]
}
```

**Example:**

```json
{
  "name": "dotnet service",
  "scope": "Vessel",
  "vesselId": "vsl_abc123",
  "buildCommand": "dotnet build",
  "unitTestCommand": "dotnet test",
  "environments": [{ "environmentName": "staging", "deployCommand": "./deploy.sh staging", "healthCheckCommand": "curl -f https://staging/health" }]
}
```

**Response:** the created [WorkflowProfile](#workflowprofile), or `{ "Error": "At least one build, test, release, deploy, verification, migration, security, or performance command is required.", "ErrorCode": "InvalidArgument" }`.

---

### update_workflow_profile

Partially update a workflow profile. Only the fields you pass change; omitted fields keep their stored values. Pass an
empty string to clear a command, `fleetId`, or `vesselId`. Lists (`languageHints`, `requiredInputs`, `expectedArtifacts`,
`environments`) replace the stored list when passed. The merged profile is validated before it is saved, so a rejected
update changes nothing; an edited profile is no longer replaced by Armada's generated defaults. Requires TenantAdmin, as
`PUT /api/v1/workflow-profiles/{id}` does; a profile in another tenant is `NotFound`, and a profile the caller may not
edit is `Forbidden`.

**Input Schema:** the [create_workflow_profile](#create_workflow_profile) properties without `tenantId`, plus
`"id": { "type": "string", "description": "Workflow profile ID (wfp_ prefix)" }`; only `id` is required.

**Example:** change only the unit test command:

```json
{ "id": "wfp_abc123", "unitTestCommand": "dotnet test --no-build" }
```

**Response:** the updated [WorkflowProfile](#workflowprofile).

---

### delete_workflow_profile

Delete a workflow profile by ID. Requires TenantAdmin. This cannot be undone.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "id": { "type": "string", "description": "Workflow profile ID (wfp_ prefix)" }
  },
  "required": ["id"]
}
```

**Response:**

```json
{ "Status": "deleted", "WorkflowProfileId": "wfp_..." }
```

---

### delete_workflow_profiles

Permanently delete several workflow profiles by ID (the MCP form of `POST /api/v1/workflow-profiles/delete/multiple`).
Requires TenantAdmin. Ids that are empty, missing, in another tenant, or not editable by the caller are skipped with a
reason instead of failing the batch. More than 1000 ids is `InvalidArgument` with `Code` `CollectionLimitExceeded` and deletes
nothing, so `Skipped` holds at most 1000 entries.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "ids": { "type": "array", "items": { "type": "string" }, "description": "List of workflow profile IDs to delete (wfp_ prefix), at most 1000" }
  },
  "required": ["ids"]
}
```

**Example:** `{ "ids": ["wfp_abc123", "wfp_def456"] }`

**Response:**

```json
{ "Status": "PartiallyDeleted", "Deleted": 1, "Skipped": [{ "Id": "wfp_def456", "Reason": "Not found" }] }
```

---

### validate_workflow_profile

Validate a workflow-profile definition without saving it. Requires TenantAdmin, as `POST /api/v1/workflow-profiles/validate`
does. Takes the same properties as [create_workflow_profile](#create_workflow_profile) (without `tenantId`); `name` is
required.

**Example:** `{ "name": "draft", "buildCommand": "make", "unitTestCommand": "make test" }`

**Response:** `WorkflowProfileValidationResult`:

```json
{
  "IsValid": true,
  "Errors": [],
  "Warnings": [],
  "AvailableCheckTypes": ["Build", "UnitTest"],
  "CommandPreviews": [{ "CheckType": "Build", "EnvironmentName": null, "Command": "make" }]
}
```

---

### resolve_workflow_profile

Resolve the workflow profile that applies to a vessel: the explicit `workflowProfileId` when given, otherwise the vessel's
assigned profile, then vessel, fleet, and global precedence (the same resolution stage checks use). Requires an
authenticated caller who can see the vessel.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Vessel ID (vsl_ prefix)" },
    "workflowProfileId": { "type": "string", "description": "Optional explicit workflow profile override (wfp_ prefix)" }
  },
  "required": ["vesselId"]
}
```

**Example:** `{ "vesselId": "vsl_abc123" }`

**Response:** the resolved [WorkflowProfile](#workflowprofile), or `NotFound` with `Vessel not found` or `No workflow profile could be resolved for this vessel`.

---

### preview_workflow_profile

Preview the commands a vessel would run: resolves the profile as [resolve_workflow_profile](#resolve_workflow_profile)
does and returns the fully resolved command set. Same input schema and permissions as `resolve_workflow_profile`.

**Example:** `{ "vesselId": "vsl_abc123", "workflowProfileId": "wfp_abc123" }`

**Response:**

```json
{
  "ResolvedProfile": { "Id": "wfp_abc123", "Name": "dotnet service" },
  "ResolutionMode": "Explicit",
  "AvailableCheckTypes": ["Build", "UnitTest"],
  "CommandPreviews": [{ "CheckType": "UnitTest", "EnvironmentName": null, "Command": "dotnet test" }]
}
```

---

### get_merge_entry

Get details of a specific merge queue entry.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "entryId": { "type": "string", "description": "Merge entry ID (mrg_ prefix)" }
  },
  "required": ["entryId"]
}
```

**Response:** [MergeEntry](#mergeentry) object, or `{ "Error": "Merge entry not found", "ErrorCode": "NotFound" }`.

---

### enqueue_merge

Automatic completion remains blocked after a confirmed Failed stage check until a later check clears it. A CouldNotRun or TimedOut check is never treated as passing: the work proceeds to landing unverified and reaches Complete only after a confirmed landing. Local landing without a diff snapshot or confirmed source branch retains WorkProduced and preserves the branch. Resume-in-flight missions are excluded from orphan completion; an unconfirmed orphan exit holds work in WorkProduced for recovery.

Add a branch to the merge queue for testing and merging. A Complete mission is refused as already landed only when it records a commit or its branch is confirmed contained in the target. Complete without landing evidence returns a Conflict describing the status mismatch; unavailable repositories do not establish landing.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "missionId": { "type": "string", "description": "Associated mission ID (msn_ prefix)" },
    "vesselId": { "type": "string", "description": "Target vessel ID (vsl_ prefix)" },
    "branchName": { "type": "string", "description": "Branch name to merge" },
    "targetBranch": { "type": "string", "description": "Target branch (defaults to main)" },
    "priority": { "type": "integer", "description": "Queue priority (lower = higher, default 0)" },
    "testCommand": { "type": "string", "description": "Custom test command to run" }
  },
  "required": ["vesselId", "branchName"]
}
```

**Response:** [MergeEntry](#mergeentry) object.

---

### cancel_merge

Cancel a queued merge entry.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "entryId": { "type": "string", "description": "Merge entry ID (mrg_ prefix)" }
  },
  "required": ["entryId"]
}
```

**Response:**

```json
{ "Status": "cancelled", "EntryId": "mrg_..." }
```

---

### process_merge_entry

Process a single queued merge entry by ID. Armada creates the integration branch, runs the configured test flow, and lands the branch if the entry passes.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "entryId": { "type": "string", "description": "Merge entry ID (mrg_ prefix)" }
  },
  "required": ["entryId"]
}
```

**Response:** [MergeEntry](#mergeentry) object, or `{ "Error": "Merge entry not found or not in Queued status", "ErrorCode": "NotFound" }`.

---

### process_merge_queue

Process every queued entry of your tenant, on all its vessels: creates integration branches, runs tests, and lands passing
batches. A global admin processes the entries of every tenant. A `Land` authority that names a vessel does not cover this call,
so a run that holds only that makes a proposal. For one entry use `process_merge_entry`.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {}
}
```

**Response:**

```json
{ "Status": "processed" }
```

---

### delete_merge

Permanently delete a terminal merge queue entry from the database. Only entries in Landed, Failed, or Cancelled status can be deleted. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "entryId": { "type": "string", "description": "Merge entry ID (mrg_ prefix)" }
  },
  "required": ["entryId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` | string | Yes | Merge entry ID to delete (prefix `mrg_`) |

**Response:**

```json
{ "Status": "deleted", "EntryId": "mrg_..." }
```

Returns `{ "Error": "Merge entry not found", "ErrorCode": "NotFound" }` if the ID does not exist.
Returns `{ "Error": "Cannot delete merge entry in non-terminal status ...", "ErrorCode": "Conflict" }` if the entry is not in a terminal state.

---

### purge_merge_queue

Permanently delete all terminal merge queue entries (Landed, Failed, Cancelled) from the database. Optionally filter by vessel ID and/or status. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Optional vessel ID filter (vsl_ prefix)" },
    "status": { "type": "string", "description": "Optional status filter: Landed, Failed, or Cancelled" }
  }
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `vesselId` | string | No | Filter to only purge entries for a specific vessel (prefix `vsl_`) |
| `status` | string | No | Filter to only purge entries with a specific terminal status: `Landed`, `Failed`, or `Cancelled` |

**Response:**

```json
{ "Status": "purged", "EntriesDeleted": 5 }
```

Returns `{ "Error": "Invalid status. Must be one of: Landed, Failed, Cancelled", "ErrorCode": "InvalidArgument" }` if an invalid status is provided.

---

### purge_merge_entry

Permanently delete a single terminal merge queue entry from the database by ID. Only entries in Landed, Failed, or Cancelled status can be purged. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "entryId": { "type": "string", "description": "Merge entry ID (mrg_ prefix)" }
  },
  "required": ["entryId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryId` | string | Yes | Merge entry ID to purge (prefix `mrg_`) |

**Response:**

```json
{ "Status": "purged", "EntryId": "mrg_..." }
```

Returns `{ "Error": "Merge entry not found", "ErrorCode": "NotFound" }` if the ID does not exist.
Returns `{ "Error": "Cannot purge merge entry in non-terminal status ...", "ErrorCode": "Conflict" }` if the entry is not in a terminal state.

---

### purge_merge_entries

Permanently delete multiple terminal merge queue entries from the database by ID. Returns a summary of purged and skipped entries. **This cannot be undone.**

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "entryIds": { "type": "array", "items": { "type": "string" }, "description": "List of merge entry IDs to purge (mrg_ prefix), at most 1000" }
  },
  "required": ["entryIds"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `entryIds` | string[] | Yes | List of merge entry IDs to purge (prefix `mrg_`), at most 1000; more is `InvalidArgument` with `Code` `CollectionLimitExceeded` and nothing is purged |

**Response:**

```json
{
  "Status": "purged",
  "EntriesPurged": 2,
  "Skipped": [
    { "EntryId": "mrg_xyz789", "Reason": "Not in terminal state (status: Testing)" }
  ]
}
```

Returns `{ "Error": "entryIds is required and must not be empty", "ErrorCode": "InvalidArgument" }` if no IDs are provided.

---

### get_harbor

> **Experimental.** The Harbor tools below (`get_harbor`, `get_harbor_metrics`, `create_harbor`, `update_harbor`, `delete_harbor`,
> `set_harbor_enabled`, `list_harbor_jobs`, `stop_harbor_job`) belong to Harbor split mode, which is experimental and excluded from the compatibility
> promise. Their descriptions start with `[Experimental]`.

Inspect one registered Harbor (host runner) by ID, including its advertised capabilities and connection status.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "harborId": { "type": "string", "description": "Harbor ID (hbr_ prefix)" }
  },
  "required": ["harborId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `harborId` | string | Yes | Harbor ID (prefix `hbr_`) |

**Response:** [Harbor](#harbor) object, or `{ "Error": "Harbor not found", "ErrorCode": "NotFound" }`.

---

### get_harbor_metrics

Charts for one Harbor over a window, the same `HarborMetrics` that `GET /api/v1/harbors/{id}/metrics` returns: jobs
finished and failed per bucket (missions and other launches apart), slot usage (peak and average concurrent jobs
against capacity), launch speed per runtime (median and p95 time to first output and total runtime), link health
(connected, reconnecting, and down stretches, and heartbeat round trips), token usage by runtime and model, and
seats, tokens and launch speed by employee (`Employees`, or `EmployeesWithheld` with the reason there are none). See
[REST_API.md](REST_API.md#get-apiv1harborsidmetrics) for the response shape and [HARBOR.md](HARBOR.md#harbor-metrics)
for how the numbers are recorded. Visibility and token scoping are the same as over REST. Every list is bounded: per-bucket
series at most 60 entries, `LaunchSpeed` at most 16 (the 15 busiest runtimes plus one `IsOther` aggregate), token
`Series` at most 20 (the top 19 runtime and model pairs plus one `IsOther` aggregate), `Employees` at most 20 (19 plus one `IsOther`), and `Link.Segments` at most 1000
(coalesced to bucket resolution with `SegmentsCoalesced` above that).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "harborId": { "type": "string", "description": "Harbor ID (hbr_ prefix)" },
    "range": { "type": "string", "description": "Window: 1h, 24h (default), or 7d", "enum": ["1h", "24h", "7d"] }
  },
  "required": ["harborId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `harborId` | string | Yes | Harbor ID (prefix `hbr_`) |
| `range` | string | No | `1h` (1-minute buckets), `24h` (30-minute buckets, default), or `7d` (3-hour buckets) |

**Response:** `HarborMetrics`, or `{ "Error": "Harbor not found", "ErrorCode": "NotFound" }`, or an `InvalidArgument`
error for an unknown range.

---

### create_harbor

Pre-register a Harbor. A Harbor also self-registers on first handshake; use this to reserve a name and capacity before it connects. Only `name`, `maxConcurrentJobs`, and `enabled` are honored; all other fields are managed by the link.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Human-facing Harbor name" },
    "maxConcurrentJobs": { "type": "integer", "description": "Maximum concurrent jobs (default 4)" },
    "enabled": { "type": "boolean", "description": "Whether the Harbor is enabled for routing (default true)" }
  },
  "required": ["name"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Human-facing Harbor name |
| `maxConcurrentJobs` | int | No | Maximum concurrent jobs (default 4, clamped to a minimum of 1) |
| `enabled` | bool | No | Whether the Harbor is enabled for routing (default true) |

**Response:** The newly created [Harbor](#harbor) object, or `{ "Error": "...", "ErrorCode": "InvalidArgument" }` on invalid input.

---

### update_harbor

Update a Harbor's operator-editable fields (`name`, `maxConcurrentJobs`, `enabled`). Runtime state reported by the link is preserved server-side.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "harborId": { "type": "string", "description": "Harbor ID (hbr_ prefix)" },
    "name": { "type": "string", "description": "Human-facing Harbor name" },
    "maxConcurrentJobs": { "type": "integer", "description": "Maximum concurrent jobs" },
    "enabled": { "type": "boolean", "description": "Whether the Harbor is enabled for routing" }
  },
  "required": ["harborId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `harborId` | string | Yes | Harbor ID (prefix `hbr_`) |
| `name` | string | No | New Harbor name. Omit to keep the current value. |
| `maxConcurrentJobs` | int | No | New concurrency cap. Omit to keep the current value. |
| `enabled` | bool | No | New enabled flag. Omit to keep the current value. |

**Response:** The updated [Harbor](#harbor) object, or `{ "Error": "Harbor not found", "ErrorCode": "NotFound" }`.

---

### delete_harbor

Delete a Harbor registration by ID.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "harborId": { "type": "string", "description": "Harbor ID (hbr_ prefix)" }
  },
  "required": ["harborId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `harborId` | string | Yes | Harbor ID (prefix `hbr_`) |

**Response:**

```json
{ "Deleted": true, "HarborId": "hbr_abc123" }
```

Returns `{ "Error": "...", "ErrorCode": "NotFound" }` if the Harbor does not exist.

---

### set_harbor_enabled

Enable or disable a Harbor for routing. A disabled Harbor keeps its docks but receives no new missions.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "harborId": { "type": "string", "description": "Harbor ID (hbr_ prefix)" },
    "enabled": { "type": "boolean", "description": "Whether the Harbor is enabled for routing" }
  },
  "required": ["harborId", "enabled"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `harborId` | string | Yes | Harbor ID (prefix `hbr_`) |
| `enabled` | bool | Yes | `true` to enable, `false` to disable |

**Response:** The updated [Harbor](#harbor) object, or an error object (`ErrorCode` `InvalidArgument` when `harborId` is missing, `NotFound` when the Harbor does not exist).

---

### list_harbor_jobs

One page of the captain launches recorded on a Harbor, newest first. Use `openOnly` to find an agent left running after its mission was cancelled.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "harborId": { "type": "string", "description": "Harbor ID (hbr_ prefix)" },
    "openOnly": { "type": "boolean", "description": "Only jobs that have not ended (default false: jobs launched in the last 7 days)" },
    "maxResults": { "type": "integer", "description": "Most records to return (1 to 1000, default 10)" },
    "skip": { "type": "integer", "description": "Records to pass over from the start (default 0). Not with continuationToken." },
    "continuationToken": { "type": "string", "description": "continuationToken of the last result, to read the next page." }
  },
  "required": ["harborId"]
}
```

**Response:** `EnumerationResult<HarborJobRecord>`, or `ErrorCode` `NotFound` when the Harbor does not exist or is not visible.

---

### stop_harbor_job

Ask a connected Harbor to stop one job by ID (from `list_harbor_jobs`). Requires TenantAdmin.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "harborId": { "type": "string", "description": "Harbor ID (hbr_ prefix)" },
    "jobId": { "type": "string", "description": "Job ID as listed by list_harbor_jobs" }
  },
  "required": ["harborId", "jobId"]
}
```

**Response:** `HarborJobStopResult` with `Status` `Requested` (sent; the Harbor reports the exit) or `AlreadyEnded`; `ErrorCode` `NotFound` for an unknown job and `Conflict` when the Harbor is not connected.

---

### get_objective

Inspect one scoped objective or intake-style record, including linked vessels, conversations, voyages, checks, releases, deployments, incidents, and acceptance criteria.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "objectiveId": { "type": "string", "description": "Objective ID (obj_ prefix)" }
  },
  "required": ["objectiveId"]
}
```

**Response:** serialized `Objective` object with the expanded backlog fields (`Kind`, `Category`, `Priority`, `Rank`, `BacklogState`, `Effort`, `TargetVersion`, `DueUtc`, `ParentObjectiveId`, `BlockedByObjectiveIds`, `RefinementSummary`, `SuggestedPipelineId`, `ConversationIds`), or `{ "Error": "Objective not found", "ErrorCode": "NotFound" }`.

---

### create_objective

Create an internal-first objective or intake record that can link repositories, conversations, delivery evidence, and incidents.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "title": { "type": "string", "description": "Objective title" },
    "description": { "type": "string", "description": "Optional long-form description" },
    "status": { "type": "string", "description": "Optional objective status such as Draft, Scoped, Planned, or InProgress" },
    "kind": { "type": "string", "description": "Optional backlog kind such as Feature, Bug, Refactor, Research, Chore, or Initiative" },
    "category": { "type": "string", "description": "Optional category such as Frontend, Backend, DevEx, or Ops" },
    "priority": { "type": "string", "description": "Optional priority such as P0, P1, P2, or P3" },
    "rank": { "type": "integer", "description": "Optional deterministic backlog rank" },
    "backlogState": { "type": "string", "description": "Optional backlog state such as Inbox, ReadyForPlanning, or ReadyForDispatch" },
    "effort": { "type": "string", "description": "Optional effort such as XS, S, M, L, or XL" },
    "owner": { "type": "string", "description": "Optional owner display label" },
    "targetVersion": { "type": "string", "description": "Optional target release version" },
    "dueUtc": { "type": "string", "description": "Optional due timestamp in UTC" },
    "parentObjectiveId": { "type": "string", "description": "Optional parent objective identifier" },
    "blockedByObjectiveIds": { "type": "array", "items": { "type": "string" }, "description": "Blocking objective identifiers" },
    "refinementSummary": { "type": "string", "description": "Optional captain-generated refinement summary" },
    "suggestedPipelineId": { "type": "string", "description": "Optional suggested pipeline identifier" },
    "tags": { "type": "array", "items": { "type": "string" }, "description": "Optional tags" },
    "acceptanceCriteria": { "type": "array", "items": { "type": "string" }, "description": "Acceptance criteria" },
    "nonGoals": { "type": "array", "items": { "type": "string" }, "description": "Explicit non-goals" },
    "rolloutConstraints": { "type": "array", "items": { "type": "string" }, "description": "Rollout constraints" },
    "evidenceLinks": { "type": "array", "items": { "type": "string" }, "description": "Evidence or source links" },
    "fleetIds": { "type": "array", "items": { "type": "string" }, "description": "Linked fleet IDs" },
    "vesselIds": { "type": "array", "items": { "type": "string" }, "description": "Linked vessel IDs" },
    "conversationIds": { "type": "array", "items": { "type": "string" }, "description": "Linked conversation IDs (2.0.0 joined the planning and refinement session ids into this list)" },
    "voyageIds": { "type": "array", "items": { "type": "string" }, "description": "Linked voyage IDs" },
    "missionIds": { "type": "array", "items": { "type": "string" }, "description": "Linked mission IDs" },
    "checkRunIds": { "type": "array", "items": { "type": "string" }, "description": "Linked check-run IDs" },
    "releaseIds": { "type": "array", "items": { "type": "string" }, "description": "Linked release IDs" },
    "deploymentIds": { "type": "array", "items": { "type": "string" }, "description": "Linked deployment IDs" },
    "incidentIds": { "type": "array", "items": { "type": "string" }, "description": "Linked incident IDs" }
  },
  "required": ["title"]
}
```

**Response:** serialized `Objective` object.

---

### Backlog And Objective Tools

Backlog is the user-facing label; the MCP tools are named for the `Objective` record. 2.0.0 removed the backlog-named aliases (`list_backlog`, `get_backlog_item`, `create_backlog_item`, `update_backlog_item`, `reorder_backlog_items`, `delete_backlog_item`) and the refinement and planning handoff tools; each answers the `Removed` error naming its replacement. To refine or plan a backlog item, open a conversation on its vessel with `objectiveId` set (`create_conversation`) and send the planning prompt; dispatch from that conversation.

Core CRUD and reorder tools (`*` marks a required argument):

| Tool | Permission | Arguments | Notes |
|---|---|---|---|
| `list_objectives` | Authenticated | `owner`, `category`, `parentObjectiveId`, `vesselId`, `fleetId`, `status`, `backlogState`, `kind`, `priority`, `effort`, `targetVersion`, `search`, `maxResults`, `skip`, `continuationToken` | Enumerate objective/backlog records |
| `get_objective` | Authenticated | `objectiveId`* | Returns the expanded backlog shape |
| `create_objective` | TenantAdmin | `title`* plus the expanded backlog fields (see [create_objective](#create_objective)) | |
| `update_objective` | TenantAdmin | `objectiveId`* plus any `create_objective` field to change (`title` is optional here) | Only supplied fields change |
| `reorder_objectives` | TenantAdmin | `items`* (`[{ objectiveId*, rank* }]`, at most 1000) | Apply explicit rank updates. Returns `ObjectiveReorderResult { updated, items: [{ objectiveId, rank }] }` (not the objectives) |
| `delete_objective` | TenantAdmin | `objectiveId`* | Removes the normalized row and snapshot-backed current-state chain |

Shared input notes:

- list fields are bounded: `tags`, `acceptanceCriteria`, `nonGoals`, `rolloutConstraints`, `evidenceLinks`, and
  `suggestedPlaybooks` at 256 entries, every id list at 1000; a larger list is `InvalidArgument` with `code`
  `CollectionLimitExceeded` naming the field, and nothing is stored

Example `reorder_objectives` input:

```json
{
  "items": [
    { "objectiveId": "obj_abc123", "rank": 10 },
    { "objectiveId": "obj_def456", "rank": 20 }
  ]
}
```

---

### get_check_run

Inspect one structured check run, including status, logs, parsed test summary, coverage summary, artifacts, and linked mission/voyage/release context when available.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "checkRunId": { "type": "string", "description": "Check run ID (chk_ prefix)" }
  },
  "required": ["checkRunId"]
}
```

**Response:** serialized `CheckRun` object, or `{ "Error": "Check run not found", "ErrorCode": "NotFound" }`.

---

### run_check

Start a structured check run for a vessel using the resolved workflow profile or an explicit command override.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Target vessel ID (vsl_ prefix)" },
    "workflowProfileId": { "type": "string", "description": "Optional workflow profile override (wfp_ prefix)" },
    "missionId": { "type": "string", "description": "Optional linked mission ID (msn_ prefix)" },
    "voyageId": { "type": "string", "description": "Optional linked voyage ID (vyg_ prefix)" },
    "type": { "type": "string", "description": "Check type such as Build, UnitTest, AbbreviatedUnitTest, IntegrationTest, Deploy, SmokeTest, HealthCheck, or ReleaseVersioning" },
    "environmentName": { "type": "string", "description": "Optional environment name for deploy/rollback/verification checks" },
    "label": { "type": "string", "description": "Optional display label" },
    "branchName": { "type": "string", "description": "Optional branch association" },
    "commitHash": { "type": "string", "description": "Optional commit-hash association" },
    "commandOverride": { "type": "string", "description": "Optional raw shell command override" }
  },
  "required": ["vesselId", "type"]
}
```

**Response:** serialized `CheckRun` object.

**Notes:**

- This uses the default MCP tenant-admin context.
- Workflow readiness and command validation still apply, so invalid vessel/workflow/input combinations are returned as MCP tool errors.
- The check runs in the vessel's working directory on the Admiral host, or, when that does not exist (split mode), in the checkout of a connected Harbor that can serve the vessel. When neither exists the tool returns an `Unavailable` error with `code` `VesselCheckoutUnavailable.NoHarborConnected` or `VesselCheckoutUnavailable.NoHarborCheckout` and a message that says what to set (for example "No connected Harbor has a checkout of DocConverter; in Harbor > Settings > Repositories set its folder or add a root folder that contains it ..."). See [HARBOR.md](HARBOR.md#checkouts-outside-missions).

---

### retry_check_run

Retry a previously completed structured check run using the same resolved scope and command context.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "checkRunId": { "type": "string", "description": "Check run ID (chk_ prefix)" }
  },
  "required": ["checkRunId"]
}
```

**Response:** serialized `CheckRun` object.

---

### get_deployment

Inspect one deployment including approval status, verification state, rollback state, linked checks, and request-history evidence.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "deploymentId": { "type": "string", "description": "Deployment ID (dpl_ prefix)" }
  },
  "required": ["deploymentId"]
}
```

**Response:** serialized `Deployment` object, or `{ "Error": "Deployment not found", "ErrorCode": "NotFound" }`.

---

### create_deployment

Create a bounded deployment record and execute it immediately when approval is not required.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Optional vessel ID (vsl_ prefix)" },
    "workflowProfileId": { "type": "string", "description": "Optional workflow profile override (wfp_ prefix)" },
    "environmentId": { "type": "string", "description": "Optional environment ID (env_ prefix)" },
    "environmentName": { "type": "string", "description": "Optional environment name" },
    "releaseId": { "type": "string", "description": "Optional linked release ID (rel_ prefix)" },
    "missionId": { "type": "string", "description": "Optional linked mission ID (msn_ prefix)" },
    "voyageId": { "type": "string", "description": "Optional linked voyage ID (vyg_ prefix)" },
    "title": { "type": "string", "description": "Optional deployment title" },
    "sourceRef": { "type": "string", "description": "Optional source ref such as a branch, tag, or commit" },
    "summary": { "type": "string", "description": "Optional short summary" },
    "notes": { "type": "string", "description": "Optional operator notes" },
    "autoExecute": { "type": "boolean", "description": "Whether to execute immediately when approval is not required" }
  }
}
```

**Response:** serialized `Deployment` object.

---

### approve_deployment

Approve a pending deployment and begin execution. A person's act: a token needs a lent `Deployment` approval.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "deploymentId": { "type": "string", "description": "Deployment ID (dpl_ prefix)" },
    "comment": { "type": "string", "description": "Optional approval comment" }
  },
  "required": ["deploymentId"]
}
```

**Response:** serialized `Deployment` object.

---

### deny_deployment

Deny a pending deployment, so it never runs (2.0.0). It needs no lent approval. Arguments: `deploymentId` (required) and `comment`.

**Response:** serialized `Deployment` object.

---

### verify_deployment

Run post-deploy verification for an existing deployment. `CheckRunIds` holds at most 1000 ids; a verification whose runs could not all be linked fails with `InvalidArgument` (`Code` `CollectionLimitExceeded`) before any check runs.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "deploymentId": { "type": "string", "description": "Deployment ID (dpl_ prefix)" }
  },
  "required": ["deploymentId"]
}
```

**Response:** serialized `Deployment` object.

---

### rollback_deployment

Run the configured rollback flow for an existing deployment.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "deploymentId": { "type": "string", "description": "Deployment ID (dpl_ prefix)" }
  },
  "required": ["deploymentId"]
}
```

**Response:** serialized `Deployment` object.

---

### get_release

Inspect one release record, including linked voyages, missions, checks, versions, tags, notes, and derived artifacts.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "releaseId": { "type": "string", "description": "Release ID (rel_ prefix)" }
  },
  "required": ["releaseId"]
}
```

**Response:** serialized `Release` object, or `{ "Error": "Release not found", "ErrorCode": "NotFound" }`.

---

### create_release

Create a first-class release record from linked voyages, missions, and structured checks, with derived version, notes, and artifacts when available. Each link list holds at most 1000 ids, and the voyages' missions plus the explicit missions (and the derived artifacts) at most 1000 in all; more fails with `InvalidArgument` (`Code` `CollectionLimitExceeded`).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "vesselId": { "type": "string", "description": "Optional vessel ID (vsl_ prefix)" },
    "workflowProfileId": { "type": "string", "description": "Optional workflow profile override (wfp_ prefix)" },
    "title": { "type": "string", "description": "Optional release title override" },
    "version": { "type": "string", "description": "Optional version label" },
    "tagName": { "type": "string", "description": "Optional git tag or image tag" },
    "summary": { "type": "string", "description": "Optional short release summary" },
    "notes": { "type": "string", "description": "Optional long-form release notes" },
    "status": { "type": "string", "description": "Optional release status such as Draft, Candidate, or Shipped" },
    "voyageIds": { "type": "array", "items": { "type": "string" }, "description": "Linked voyage IDs (vyg_ prefix)" },
    "missionIds": { "type": "array", "items": { "type": "string" }, "description": "Linked mission IDs (msn_ prefix)" },
    "checkRunIds": { "type": "array", "items": { "type": "string" }, "description": "Linked check-run IDs (chk_ prefix)" }
  }
}
```

**Response:** serialized `Release` object.

---

### get_runbook

Inspect one runbook including parameters, bound workflow profile, environment, and step structure.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "runbookId": { "type": "string", "description": "Runbook ID (same as playbook ID)" }
  },
  "required": ["runbookId"]
}
```

**Response:** serialized `Runbook` object, or `{ "Error": "Runbook not found", "ErrorCode": "NotFound" }`.

---

### get_runbook_execution

Inspect one runbook execution including completed steps, notes, and deployment or incident linkage.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "runbookExecutionId": { "type": "string", "description": "Runbook execution ID (rbx_ prefix)" }
  },
  "required": ["runbookExecutionId"]
}
```

**Response:** serialized `RunbookExecution` object, or `{ "Error": "Runbook execution not found", "ErrorCode": "NotFound" }`.

---

### start_runbook_execution

Start a guided runbook execution with optional parameter overrides and deployment or incident context. `parameterValues` (with the runbook's defaults) holds at most 256 entries; more fails with `InvalidArgument` (`Code` `CollectionLimitExceeded`).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "runbookId": { "type": "string", "description": "Runbook ID (same as playbook ID)" },
    "title": { "type": "string", "description": "Optional execution title override" },
    "workflowProfileId": { "type": "string", "description": "Optional workflow profile override (wfp_ prefix)" },
    "environmentId": { "type": "string", "description": "Optional environment ID (env_ prefix)" },
    "environmentName": { "type": "string", "description": "Optional environment name override" },
    "checkType": { "type": "string", "description": "Optional check type override" },
    "deploymentId": { "type": "string", "description": "Optional related deployment ID (dpl_ prefix)" },
    "incidentId": { "type": "string", "description": "Optional related incident ID (inc_ prefix)" },
    "notes": { "type": "string", "description": "Optional execution notes" },
    "parameterValues": {
      "type": "object",
      "additionalProperties": { "type": "string" },
      "description": "Optional parameter-value map"
    }
  },
  "required": ["runbookId"]
}
```

**Response:** serialized `RunbookExecution` object.

---

### list_prompt_templates

List prompt templates (lightweight, paginated), optionally filtered by category. Returns metadata only (name, category, description, active flag, and a `contentLength` hint), not the template body. Fetch a single template's full content with [get_prompt_template](#get_prompt_template).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "category": { "type": "string", "description": "Optional category filter such as 'employee' or 'mission'" },
    "maxResults": { "type": "integer", "description": "Most records to return (default 10, min 1, max 1000; out-of-range values are normalized)" },
    "skip": { "type": "integer", "description": "Records to pass over from the start (default 0). Not with continuationToken." },
    "continuationToken": { "type": "string", "description": "continuationToken of the last result, to read the next page." }
  }
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `category` | string | No | Optional category filter |
| `maxResults` | integer | No | Most records in the page (default 10, min 1, max 1000; out-of-range values are normalized and the result's `maxResults` reports the size used) |
| `skip` | integer | No | Records to pass over from the start (default 0) |
| `continuationToken` | string | No | Token of the last result, to read the next page; not with `skip` |

**Response:** a paginated envelope `{ success, maxResults, skip, continuationToken, totalRecords, objects }`, where each item in `objects` carries `name`, `category`, `description`, `active`, `isBuiltIn`, `contentLength`, and `lastUpdateUtc`. The template body is intentionally omitted - retrieve it per-template via [get_prompt_template](#get_prompt_template). Rows are ordered by category, then name, then id, and the page is cut in the database with the caller's visibility (tenant-wide templates, the caller's own, and shared templates stored without a tenant) applied before counting, so `totalRecords` is exact.

---

### create_prompt_template

Create a new prompt template.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "scope": { "type": "string", "enum": ["TenantWide", "UserSpecific"], "description": "Ownership: UserSpecific (only you) or TenantWide; a regular user can create only UserSpecific templates" },
    "name": { "type": "string", "description": "Template name" },
    "category": { "type": "string", "description": "Template category such as 'employee' or 'mission'" },
    "content": { "type": "string", "description": "Template content" },
    "description": { "type": "string", "description": "Template description" },
    "active": { "type": "boolean", "description": "Whether the template is active" }
  },
  "required": ["name", "category", "content"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Template name |
| `category` | string | Yes | Template category |
| `content` | string | Yes | Template content |
| `description` | string | No | Template description |
| `active` | bool | No | Whether the template is active |

**Response:** Created [PromptTemplate](#prompttemplate) object, or `{ "Error": "A prompt template named '...' already exists.", "ErrorCode": "Conflict", "Code": "DuplicateEntity" }`.

---

### get_prompt_template

Get a prompt template by name.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Template name (e.g. 'mission.rules', 'employee.worker')" }
  },
  "required": ["name"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Template name (e.g. `"mission.rules"`, `"employee.worker"`) |

**Response:** [PromptTemplate](#prompttemplate) object, or `{ "Error": "Template not found: <name>", "ErrorCode": "NotFound" }`.

---

### update_prompt_template

Update a prompt template's content. If the template does not already exist, this tool creates it.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Template name" },
    "content": { "type": "string", "description": "New template content" },
    "description": { "type": "string", "description": "New template description" }
  },
  "required": ["name", "content"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Template name |
| `content` | string | Yes | New template content |
| `description` | string | No | New template description |

**Response:** Updated or created [PromptTemplate](#prompttemplate) object.

---

### reset_prompt_template

Reset a prompt template to its built-in default content.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Template name" }
  },
  "required": ["name"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Template name to reset |

**Response:** Reset [PromptTemplate](#prompttemplate) object with default content restored, or `{ "Error": "No embedded default exists for template: <name>", "ErrorCode": "NotFound" }`.

---

### Employee tools

Employees and the organization tree (2.0.0). The fields, rules and refusals are those of
[REST_API.md](REST_API.md#employees), with argument names in camel case. Any authenticated person may call the tools, and
a caller who is no admin changes only its own employees. A mission's captain cannot change an employee. List employees and revisions with
[enumerate](#enumerate), entity types `employees` and `employee_revisions`.

| Tool | Arguments | Answer |
|---|---|---|
| `create_employee` | `name`; optional `title`, `description`, `parentEmployeeId`, `ownerUserId`, `duties`, `promptTemplateName`, `scope`, `shared`, `defaultCaptainId`, `captainPriorities`, `ladder`, `priorityAvailability`, `priorityExhaustion`, `selectionStrategy`, `firstResponseTimeoutMs`, `stageBudgetMinutes`, `overrunAction`, `reason`, `evidence` | The employee |
| `get_employee` | `employeeId` or `name` | The employee |
| `get_employee_track_record` | `employeeId` | Its work, its findings and its detection rate, with counts and intervals |
| `update_employee` | `employeeId`, and the fields of `create_employee` to change. A field left out stays; null clears the fields that say so | The employee |
| `retire_employee` | `employeeId`; optional `successorId` | The retired employee. Its direct reports moved to the successor, or to its manager |
| `rollback_employee` | `employeeId`, `number`; optional `reason`, `evidence` | The employee with the definition of that revision, kept as a new revision |
| `get_organization_tree` | optional `employeeId`, `includeRetired`, `maxResults`, `skip`, `continuationToken` | With `employeeId`, that employee and everyone below it; without, a page of whole trees by the name of the root, 100 at a time |
| `get_organization_advice` | optional `kind`, `employeeId`, `maxResults`, `skip`, `continuationToken` | A page of advice: idle employees, managers at their span limit, duplicate definitions, employees no captain may serve, cards that fail the lint. Changes nothing |
| `export_manifest` | optional `employeeId`, `name` | `ManifestExport`: the organization, or the subtree below one employee, as a manifest (YAML in `Text`) |
| `preview_manifest` | `manifest`; optional `grantAuthority`, `only` | `ManifestPlan`: each step with its line and the setup checklist, or `Valid` false with each error and its line. Changes nothing |
| `apply_manifest` | `manifest`; optional `reason`, `grantAuthority`, `only` | `ManifestApply` (`mfa_`). A file that does not validate is `InvalidArgument` naming each line. A run applies what its own authority covers and files the rest as one request |
| `revert_manifest` | `applyId`; optional `reason` | The apply with each step reverted or left, and why. A signed-in person only, so over MCP it is refused with `PersonOnly` |
| `preview_stage_resolution` | `pipeline`; optional `dispatchingEmployee`, `employeeId`, `duty`, and the mission (`title`, `description`, `mode`, `ownedPaths`, `workspaceKind`, `pipelineIsDefault`) | Who would do each stage of the pipeline, and why, and with the mission also whether its dispatch would be rerouted. Changes nothing |
| `explain_assignment` | `missionId` | Why this employee runs the mission on this captain: who chose, the reason code, the fit result, the captains passed over and the first-pass rate. Changes nothing |
| `compose_pipeline` | `stages` (each `employeeName`, `duty` or both); optional `description`, `judgeStrength`, `preview` | Checks a stage list against the [composition policy](PIPELINES.md#composed-pipelines) and stores it for one voyage. A run needs `ChoosePipeline` for any pipeline |
| `suggest_pipeline` | `title` or `description`; optional `limit` (1 to 50, default 5) | Ranks the pipelines the caller may choose by their record on similar work. Changes nothing |

A write the organization tree does not allow is `Conflict`, or `InvalidArgument` for `ManagerNotFound`, and `Code` holds the
reason: `ManagerNotFound`, `ManagerRetired`, `Cycle`, `TooDeep`, `SuccessorRequired` or `TooManyReports`.

```json
{ "name": "create_employee", "arguments": { "name": "Payments Builder", "duties": ["Build"], "reason": "First hire for payments" } }
```

More tools about employees (arguments are in [Every tool](#every-tool)):

| For | Tools | Guide |
|---|---|---|
| Finding a colleague and reading its card | `find_employees`, `get_agent_card`, `update_agent_card`, `set_employee_exposure` | [A2A_API.md](A2A_API.md) |
| Agents outside Armada | `add_remote_employee`, `refresh_remote_agent_card`, `remove_peer` | [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md), [PEERS.md](PEERS.md) |
| The company structure of the built-in employees | `preview_company_structure`, `adopt_company_structure` | [EMPLOYEES.md](EMPLOYEES.md) |
| Teams that reach each other, and tasks | `connect_teams`, `disconnect_teams`, `cancel_agent_task` | [CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md) |
| Skills | `create_skill`, `update_skill`, `delete_skill` | [SKILLS.md](SKILLS.md) |
| Secrets passed down the tree | `preview_secret_grant`, `grant_secret`, `revoke_secret_grant` | [VAULT.md](VAULT.md) |
| The value of a secret that the calling employee was granted | `get_secret` | [VAULT.md](VAULT.md#a-secret-in-a-conversation) |
| Standing approvals | `list_standing_approvals` | [AUTHORITY.md](AUTHORITY.md) |

### Artifact tools

Files that are not commits ([ARTIFACTS.md](ARTIFACTS.md)) and the directories of missions without a repository
([WORKSPACES.md](WORKSPACES.md)). List both with [enumerate](#enumerate), entity types `artifacts` and `scratch_workspaces`.

| Tool | Arguments | Answer |
|---|---|---|
| `put_artifact` | `name`, and `text` or `contentBase64`; optional `mediaType`, `missionId`, `attachTo`, `attachToId`, `retentionDays` | The artifact (`atf_`). A run always stores for its own mission. A credential in the content is `SecretInContent` with the rule; a size limit is `StorageLimitExceeded` |
| `get_artifact` | `artifactId`; optional `offset`, `maxBytes` | `Artifact`, then `Text` or `ContentBase64`, and `NextOffset` when there is more. Content no person wrote is marked as untrusted |
| `clean_scratch_workspace` | `scratchWorkspaceId` | The cleaned workspace. Its owner or an administrator; `Conflict` while its mission runs |

Every run may call `put_artifact` and `get_artifact`, within its own mission and lineage. `create_mission` takes
`workspaceKind` (`Dock`, `Scratch` or `None`) and `workspace` (`template`, `seedArtifactIds`, `persistent`); a Scratch or None
mission needs no `vesselId`.

### Tree and retune tools

Moves, retirements, retunes and trials (2.0.0); routes and codes in [REST_API.md](REST_API.md#moves-retirements-retunes-and-trials).
`move_employee` needs no authority kind: the service keeps an employee within its own team. `retune_employee` and
`start_trial` need `Retune`. Restoring, locking and approving an evaluation set are a signed-in person's acts, which MCP
carries no session for: they are on REST, the CLI and the socket only.

| Tool | Arguments | Answer |
|---|---|---|
| `preview_move`, `move_employee` | `employeeId`, `managerId` (none: a root), `ownerUserId`, `reason` | `MovePreview`; `TreeOperationResult` |
| `preview_retire` | `employeeId`, `successorId`, `reason` | `RetirePreview` |
| `preview_retune`, `retune_employee` | `employeeId`, `instructions` or `promptTemplateName`, `additionalInstructions`, `duties`, `routing`, `skillIds`, `vesselId` or `fleetId`, `reason`, `evidence`, `confirmationMessageId`, `trial` | `RetunePreview`; `RetuneResult` |
| `start_trial` | `employeeId`, `revisionNumber`, `options`, `reason` | `RetuneTrial` |
| `stop_trial`, `get_trial` | `trialId`, `reason` | `RetuneTrial` |

A shadow run's own run is refused every writing tool with `Code` `ShadowRun`.

### Envelope and fit tools

What each employee does reliably, and whether a plan's slices fit (2.0.0). The guide is
[WORK_BREAKDOWN.md](WORK_BREAKDOWN.md); routes and codes are in [REST_API.md](REST_API.md#envelopes-and-the-fit-check).

| Tool | Arguments | Answer |
|---|---|---|
| `preview_fit` | `plan` (the arguments of `armada_submit_plan`), `vesselId`, `executive` | `PlanFitReport`. It changes nothing |
| `set_employee_envelope` | `employeeId`; `duty`, `tier` or `captainTarget` for the scope; `maxFiles`, `maxSteps`, `maxContextTokens`, `capabilities`, or `acceptMeasured`; `reason` | `EmployeeEnvelopeView`. An employee needs `Retune` authority for the class `Envelope` |
| `set_slice_target` | `planId` (the Plan stage mission), `sliceNumber` from 1, `employee`, `captainTarget`, `tier`, `reason` | `PlanFitReport`. An employee needs `ChooseCaptain` authority that reaches the captains chosen |

`GET /api/v1/plans/{id}/fit` has no tool. It serves the page on which a person reviews a plan. An employee checks a plan
before it submits it with `preview_fit`, and `set_slice_target` answers with the same `PlanFitReport`.

### Authority tools

What an employee may do without asking (2.0.0). The kinds, scopes and states are in
[REST_API.md](REST_API.md#employee-authority). A person grants authority and creates an executive over REST or the
CLI; no harness token can. An executive passes its own delegable authority down with `grant_authority` below.

| Tool | Arguments | Answer |
|---|---|---|
| `preview_authority` | `employeeId`; optional `tool` with `arguments`, and `drafts`. Without `employeeId`: an executive that does not exist yet, from `startingPoint`, `reach` (fleets and vessels) and `drafts` | `AuthorityPreview`: one line for each kind, the decision on that call, and `Containment` (what the [level in use](CONTAINMENT.md) protects). Writes nothing |
| `revoke_authority` | `employeeId`, `itemId` | The revoked item |

#### Tools for an executive's run

These four are listed only to an employee's own run (its run token), never to a person's harness. Each is judged like
any other call of the run, and a refusal carries `Code` `AuthorityRequired` with a pointer to `request_authority`.

| Tool | Needs | Arguments | Answer |
|---|---|---|---|
| `whoami` | Nothing | None | `EmployeeSelf`: the employee, its `Authority` (the same `AuthorityPreview` a person sees), and the `MissionId`, `ConversationId`, `TurnId` and `LineageId` of the run |
| `grant_authority` | An active, delegable item of the same kind whose scopes and limits hold the new one, and a person behind the lineage who could grant it | `employeeId` (strictly below the caller), `kind`, `scopes`, `delegable`, `parallelLimit`, `headcountLimit`, `depthLimit` (at most the source's depth less the levels between them), `expiresUtc` (not after the source's), `reason` | The new item. It records the source in `SourceItemId`, the caller in `GrantedByEmployeeId`, and stops when the source stops |
| `request_authority` | Nothing | `kind`, `scopes`, the limits, `reason` (required) | The `Proposal` filed in Needs You (or the open one for the same request). It grants nothing: a person answers with `approve_and_allow` (grant it) or `deny` |
| `act_for_team` | `ActForTeam` over the requester's subtree, and the authority the act itself needs | `proposalId` and `reason` to take one on; without `proposalId`, one page (`skip`, `maxResults`, default 25) of `TeamRequest`s from the employees below, each with `CanTakeOn` and `WhyNot` | The result of the act, run as the caller in the proposal's lineage. The proposal records `DecidedByEmployeeId`, and `armada.authority.decisions.total` counts `result` `taken_on` |

`freeze` also answers an executive's run: it may freeze an employee or a subtree below it, or a lineage whose root is
below it (`FreezeBelow`), and nothing else. `unfreeze` stays a person's act.

---

### create_pipeline

Create a custom pipeline with stages. `stages` holds at most 256 entries (also on `update_pipeline`); more is `InvalidArgument` with
`Code` `CollectionLimitExceeded` and stores nothing.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "scope": { "type": "string", "enum": ["TenantWide", "UserSpecific"], "description": "Ownership: UserSpecific (only you) or TenantWide; a regular user can create only UserSpecific pipelines" },
    "name": { "type": "string", "description": "Pipeline name" },
    "description": { "type": "string", "description": "Pipeline description" },
    "stages": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "employeeName": { "type": "string", "description": "Employee name for this stage" },
          "isOptional": { "type": "boolean", "description": "Whether this stage is optional (default false)" },
          "description": { "type": "string", "description": "Stage description" },
          "requiresReview": { "type": "boolean", "description": "Whether the stage's mission waits for human review before the pipeline advances (default false)" },
          "reviewDenyAction": { "type": "string", "description": "What a review denial does: RetryStage, FailPipeline (default RetryStage)" },
          "captainTarget": { "type": "object", "description": "Optional captain target for this stage, for example lowest usage Codex for a Judge stage. A mission target or voyage assignment wins over it" }
        },
        "required": ["employeeName"]
      },
      "description": "Ordered list of pipeline stages"
    }
  },
  "required": ["name", "stages"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Pipeline name |
| `description` | string | No | Pipeline description |
| `stages` | array | Yes | Ordered list of pipeline stages, each with `employeeName` (required), `isOptional` (optional, default false), `description` (optional), `requiresReview` (optional, default false), and `reviewDenyAction` (optional, `RetryStage` or `FailPipeline`, default `RetryStage`; any other value is `InvalidArgument`), and the 1.7.0 stage time settings `firstResponseTimeoutMs` (1000 to 1800000), `stageBudgetMinutes` (1 to 1440) and `overrunAction` (`RerouteThenTierUp`, `WarnOnly`, `Fail`), each optional and null to inherit |
| `judgeStrength` | string | No | Judge strength rule: `Wait` (the default for a new pipeline), `ProceedAndFlag` or `Off`. A Judge must be at least the highest tier among the stages it reviews. `Wait` holds it with a `judge_strength` blocker until such a captain is free; `ProceedAndFlag` runs the best available Judge and records `mission.judge_strength_exception` |
| `maxArchitectSlices` | integer \| null | No | Most slices a plan of the pipeline may have (1.7.0): 0 is unlimited, 1 to 50 caps it; null or omitted uses the size probe's recommendation (server defaults 1, 2 and 4 for Small, Medium and Large) |
| `maxParallelSlices` | integer \| null | No | Most slices of one plan that run at once (1.7.0): 0 is no slice limit, 1 to 20 limits it; null or omitted uses the server's `MaxParallelSlices` (default 2). Slices run together only when they are disjoint |

**Example Input:**

```json
{
  "name": "code-review-pipeline",
  "description": "Implement, test, and review",
  "stages": [
    { "employeeName": "worker", "description": "Implement the feature" },
    { "employeeName": "tester", "description": "Write and run tests", "isOptional": true },
    { "employeeName": "reviewer", "description": "Code review" }
  ]
}
```

**Response:** The newly created [Pipeline](#pipeline) object with stages. A taken name returns `{ "Error": "A pipeline named '...' already exists.", "ErrorCode": "Conflict", "Code": "DuplicateEntity" }`.

**1.6.0:** each stage may carry a `captainTarget` (see [Captain targets](#captain-targets)); an invalid target is
`InvalidArgument` naming the stage.

---

### get_pipeline

Get a pipeline by name.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Pipeline name" }
  },
  "required": ["name"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Pipeline name |

**Response:** [Pipeline](#pipeline) object with stages, or `{ "Error": "Pipeline not found: <name>", "ErrorCode": "NotFound" }`.

---

### update_pipeline

Update pipeline properties and stages. If `stages` is provided, it replaces all existing stages, but a stage argument
left out (`description`, `captainTarget`, `isOptional`, `requiresReview`, `reviewDenyAction`, `firstResponseTimeoutMs`, `stageBudgetMinutes`, `overrunAction`) keeps the stored value of
the stage at the same position when its employee is the same. Send `description: ""` to clear a description.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Pipeline name" },
    "description": { "type": "string", "description": "New pipeline description" },
    "stages": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "employeeName": { "type": "string", "description": "Employee name for this stage" },
          "isOptional": { "type": "boolean", "description": "Whether this stage is optional (default false)" },
          "description": { "type": "string", "description": "Stage description" },
          "requiresReview": { "type": "boolean", "description": "Whether the stage's mission waits for human review before the pipeline advances (default false)" },
          "reviewDenyAction": { "type": "string", "description": "What a review denial does: RetryStage, FailPipeline (default RetryStage)" },
          "captainTarget": { "type": "object", "description": "Optional captain target for this stage, for example lowest usage Codex for a Judge stage. A mission target or voyage assignment wins over it" }
        },
        "required": ["employeeName"]
      },
      "description": "New ordered list of pipeline stages (replaces all existing stages)"
    }
  },
  "required": ["name"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Pipeline name |
| `description` | string | No | New pipeline description |
| `stages` | array | No | New ordered list of pipeline stages (replaces all existing stages if provided); each stage takes the same fields as in `create_pipeline`, including `requiresReview` and `reviewDenyAction` |
| `judgeStrength` | string | No | New Judge strength rule (`Off`, `Wait`, `ProceedAndFlag`); omitted keeps the current rule. The tool takes it, although its advertised schema does not list it |
| `maxArchitectSlices` | integer \| null | No | New slice cap: 0 is unlimited, 1 to 50 caps the plan, an explicit null clears it so the size probe decides; omitted keeps it |
| `maxParallelSlices` | integer \| null | No | New parallel slice limit: 0 is no slice limit, 1 to 20 limits it, an explicit null clears it so the server's `MaxParallelSlices` applies; omitted keeps it. A value outside 0 to 20 is `InvalidArgument` |

**Response:** Updated [Pipeline](#pipeline) object with stages, or `{ "Error": "Pipeline not found: <name>", "ErrorCode": "NotFound" }`.

**1.6.0:** each stage may carry a `captainTarget` (see [Captain targets](#captain-targets)); an invalid target is
`InvalidArgument` naming the stage.

---

### delete_pipeline

Delete a custom pipeline. Built-in pipelines cannot be deleted.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Pipeline name" }
  },
  "required": ["name"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Pipeline name to delete |

**Response:**

```json
{ "Status": "deleted", "Name": "my-custom-pipeline" }
```

Returns `{ "Error": "Pipeline not found: <name>", "ErrorCode": "NotFound" }` if the name does not exist.
Returns `{ "Error": "Cannot delete built-in pipeline", "ErrorCode": "Conflict" }` if the pipeline is built-in.

---

### get_model_endpoint

Get details of a specific model endpoint (managed embedding or inference provider reference). The stored API key is never returned; `HasApiKey` indicates whether one is set.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "endpointId": { "type": "string", "description": "Model endpoint ID (mep_ prefix)" }
  },
  "required": ["endpointId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `endpointId` | string | Yes | Model endpoint ID (prefix `mep_`) |

**Response:** [ModelEndpoint](#modelendpoint) object, or `{ "Error": "Model endpoint not found", "ErrorCode": "NotFound" }`.

---

### get_model_endpoint_first_response

Observed time to first response (p50, p95, max) over the most recent stage attempts that ran on a model endpoint (1.7.0).
Display only, like `get_captain_first_response`. Same as `GET /api/v1/model-endpoints/{id}/first-response`.

| Parameter | Type | Required | Description |
|---|---|---|---|
| `endpointId` | string | Yes | Model endpoint ID (prefix `mep_`) |

**Response:** `FirstResponseObservation` with `SubjectKind` `endpoint`, or `NotFound`.

---

**Ollama Cloud and xAI endpoints**

`OllamaCloud` and `XAI` support both `Inference` and `Embedding` through PolyPrompt 5.0.1 (xAI embeddings use the OpenAI-compatible `/v1/embeddings` route). Both require an API key and accept only `ProviderDefault` or `Bearer` authentication. Credentials are write-only; omit the API key on update to preserve it.

Ollama Cloud uses the fixed URL `https://ollama.com:443` (omit the base URL or supply that address). Choose a hosted model; embedding availability depends on the cloud catalog. xAI defaults to `https://api.x.ai` when the base URL is omitted, uses the native Responses API for inference, and requires an explicit accessible embedding model for embeddings.

To use either for a captain, create an `Inference` endpoint, set the captain runtime to `ApiEndpoint`, and set `ModelEndpointId` to the endpoint ID. The chosen model must support tool calling for agent work.

CLI example: `armada captain add grok-worker --runtime api --model-endpoint <endpoint-id>`.

### create_model_endpoint

Create a model endpoint. Supply `apiKey` to store a provider key; it is write-only and is never returned on reads. Optional `inferenceOptions` configures enforced tool restrictions, generation limits and Harbor requirements; see [API captain execution](CAPTAIN_ROUTING.md#api-endpoint-captains-in-pipelines).

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Display name" },
    "baseUrl": { "type": "string", "description": "Provider API base URL" },
    "kind": { "type": "string", "description": "Embedding or Inference (default Inference)" },
    "provider": { "type": "string", "description": "Ollama, OpenAI, OpenAICompatible, Anthropic, Gemini, VoyageAI, AzureOpenAI, VertexAI, Bedrock, OllamaCloud, or XAI" },
    "model": { "type": "string", "description": "Model name to target" },
    "apiKey": { "type": "string", "description": "Provider API key. Write-only: accepted here, never returned on reads." },
    "inferenceOptions": { "type": "object", "description": "toolsEnabled, readOnlyTools, mcpToolsEnabled, allowedTools, maxIterations, maxTokens, temperature, topP, requireHarbor. See API captain execution for defaults and limits." },
    "dimensionality": { "type": "integer", "description": "Embedding dimensionality (default 0)" },
    "timeoutMs": { "type": "integer", "description": "Request timeout in milliseconds (default 120000, clamped to [1000, 600000])" },
    "enabled": { "type": "boolean", "description": "Whether the endpoint participates in health sweeps (default true)" }
  },
  "required": ["name", "baseUrl"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `name` | string | Yes | Display name |
| `baseUrl` | string | Yes | Provider API base URL |
| `kind` | string | No | `Embedding` or `Inference` (default `Inference`) |
| `provider` | string | No | `Ollama`, `OpenAI` (default), `OpenAICompatible`, `Anthropic`, `Gemini`, `VoyageAI`, `AzureOpenAI`, `VertexAI`, `Bedrock`, `OllamaCloud`, or `XAI` |
| `model` | string | No | Model name to target |
| `apiKey` | string | No | Provider API key. Write-only: accepted here, never returned on reads. |
| `dimensionality` | integer | No | Embedding dimensionality (default 0) |
| `timeoutMs` | integer | No | Request timeout in milliseconds (default 120000, clamped to [1000, 600000]) |
| `enabled` | boolean | No | Whether the endpoint participates in health sweeps (default true) |

**Example Input:**

```json
{
  "name": "Primary embeddings",
  "kind": "Embedding",
  "provider": "OpenAI",
  "baseUrl": "https://api.openai.com/v1",
  "model": "text-embedding-3-small",
  "dimensionality": 1536,
  "apiKey": "sk-example-key"
}
```

**Response:** The newly created [ModelEndpoint](#modelendpoint) object (with `HasApiKey: true` and no API key field). Returns `{ "Error": "...", "ErrorCode": "InvalidArgument" }` when `Anthropic` is paired with `Embedding`, or `VoyageAI` is paired with `Inference`.

**Authentication** (accepted on create and update): `authType` is `ProviderDefault` (default; the provider's own scheme), `None`, `Bearer` (`Authorization: Bearer <apiKey>`), `Basic` (`authUsername` and `apiKey`), `Header` (`<authHeaderName>: <apiKey>`), or `QueryParameter` (`?<authQueryParameter>=<apiKey>`); `VertexAI` and `Bedrock` accept only `ProviderDefault`. `headers` is a list of extra `{ name, value }` headers sent with every request; values are write-only, and on update an entry without `value` keeps the stored value of the header with the same name. On `update_model_endpoint`, `apiKey` now replaces the stored secret (before, it was ignored).

**Provider-specific fields** (accepted on create and update): `AzureOpenAI` uses `baseUrl` (resource endpoint), `model` (deployment name), `apiKey`, and optional `apiVersion`. `VertexAI` requires `project` and `region`, with the service-account JSON supplied write-only as `apiKey`; `baseUrl` is an optional override. `Bedrock` requires `region` and `accessKeyId`, with the AWS secret access key supplied write-only as `apiKey`; `model` is the Bedrock model id and `baseUrl` is an optional override.

---

### duplicate_model_endpoint

Create a new endpoint using an edited configuration while inheriting stored credentials server-side. Requires edit permission on the source. Read-only access to a shared endpoint is insufficient. No provider request is performed; the source is unchanged and the copy receives fresh identity, ownership and health state. Credentials remain write-only.

```json
{
  "endpointId": "mep_source",
  "configuration": {
    "name": "Second cloud model",
    "kind": "Inference",
    "provider": "OllamaCloud",
    "baseUrl": "https://ollama.com:443",
    "model": "your-second-model",
    "authType": "Bearer"
  }
}
```

`endpointId` and `configuration` are required. Configuration accepts the create endpoint fields. Omit `apiKey` to inherit, send a string to replace or explicit null to clear. Omitted headers copy all; provided header lists replace the list and null values inherit by name. Omitted inference settings preserve the source policy. Invalid configuration, forbidden access and invisible sources produce the standard MCP errors. See [REST duplication semantics](REST_API.md#duplicate-an-endpoint-without-re-entering-credentials).

### update_model_endpoint

Update an existing model endpoint. Omit `apiKey` to keep the stored key; send `apiKey` to replace it. Omit `inferenceOptions` to preserve its entire policy; send an object to replace it. Its omitted members take defaults. See [API captain execution](CAPTAIN_ROUTING.md#api-endpoint-captains-in-pipelines) for all fields and limits.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "endpointId": { "type": "string", "description": "Model endpoint ID (mep_ prefix)" },
    "name": { "type": "string", "description": "New display name" },
    "kind": { "type": "string", "description": "Embedding or Inference" },
    "provider": { "type": "string", "description": "Ollama, OpenAI, OpenAICompatible, Anthropic, Gemini, VoyageAI, AzureOpenAI, VertexAI, Bedrock, OllamaCloud, or XAI" },
    "baseUrl": { "type": "string", "description": "New provider API base URL" },
    "model": { "type": "string", "description": "New model name to target" },
    "apiKey": { "type": "string", "description": "New provider API key. Omit to keep the stored key." },
    "inferenceOptions": { "type": "object", "description": "toolsEnabled, readOnlyTools, mcpToolsEnabled, allowedTools, maxIterations, maxTokens, temperature, topP, requireHarbor. See API captain execution for defaults and limits." },
    "dimensionality": { "type": "integer", "description": "Embedding dimensionality" },
    "timeoutMs": { "type": "integer", "description": "Request timeout in milliseconds (clamped to [1000, 600000])" },
    "enabled": { "type": "boolean", "description": "Whether the endpoint participates in health sweeps" }
  },
  "required": ["endpointId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `endpointId` | string | Yes | Model endpoint ID (prefix `mep_`) |
| `name` | string | No | New display name |
| `kind` | string | No | `Embedding` or `Inference` |
| `provider` | string | No | `Ollama`, `OpenAI` (default), `OpenAICompatible`, `Anthropic`, `Gemini`, `VoyageAI`, `AzureOpenAI`, `VertexAI`, `Bedrock`, `OllamaCloud`, or `XAI` |
| `baseUrl` | string | No | New provider API base URL |
| `model` | string | No | New model name to target |
| `apiKey` | string | No | New provider API key. Omit to keep the stored key. |
| `dimensionality` | integer | No | Embedding dimensionality |
| `timeoutMs` | integer | No | Request timeout in milliseconds (clamped to [1000, 600000]) |
| `enabled` | boolean | No | Whether the endpoint participates in health sweeps |
| `authType` | string | No | `ProviderDefault`, `None`, `Bearer`, `Basic`, `Header` or `QueryParameter` |
| `authUsername`, `authHeaderName`, `authQueryParameter` | string | No | What `Basic`, `Header` and `QueryParameter` need besides `apiKey` |
| `headers` | array | No | Extra headers (`name`, `value`), at most 256. The list replaces the stored one; a header without a value keeps the stored value |

**Response:** Updated [ModelEndpoint](#modelendpoint) object, or `{ "Error": "Model endpoint not found", "ErrorCode": "NotFound" }`. A rejected provider/kind combination returns `{ "Error": "...", "ErrorCode": "InvalidArgument" }`.

When `apiKey` is omitted, MCP preserves the current stored key.

---

### delete_model_endpoint

Delete a model endpoint by ID.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "endpointId": { "type": "string", "description": "Model endpoint ID (mep_ prefix)" }
  },
  "required": ["endpointId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `endpointId` | string | Yes | Model endpoint ID (prefix `mep_`) |

**Response:**

```json
{ "Status": "deleted", "EndpointId": "mep_abc123" }
```

Returns `{ "Error": "Model endpoint not found", "ErrorCode": "NotFound" }` if the ID does not exist.

---

### validate_model_endpoint

Validate one endpoint by issuing a real request against the provider: an embedding request for `Embedding` endpoints, or a completion request for `Inference` endpoints. The resulting health status, timestamp, latency, and any error are persisted on the endpoint.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {
    "endpointId": { "type": "string", "description": "Model endpoint ID (mep_ prefix)" }
  },
  "required": ["endpointId"]
}
```

| Parameter | Type | Required | Description |
|---|---|---|---|
| `endpointId` | string | Yes | Model endpoint ID (prefix `mep_`) |

**Response:** [ModelEndpointProbeResult](#modelendpointproberesult) object.

```json
{
  "Success": true,
  "BaseUrl": "https://api.openai.com/v1",
  "LatencyMs": 92,
  "StatusCode": 200,
  "Error": null,
  "EmbeddingDimensions": 1536,
  "SampleText": null,
  "TimestampUtc": "2026-03-07T12:00:00Z"
}
```

Returns `{ "Error": "Model endpoint not found", "ErrorCode": "NotFound" }` if the ID does not exist.

---

### Insight tools

How the organization does (2.0.0), from the same numbers as [INSIGHTS.md](INSIGHTS.md). An employee reads its own subtree, or the
whole organization when it holds `ReadAcross`. Anything else is `NotFound`.

| Tool | Arguments | Answer |
|---|---|---|
| `get_insights` | `view`; optional `table`, `range`, `from`, `to`, `bucket`, `executiveId`, `subtreeId`, `employeeId`, `duty`, `captainId`, `loginId`, `vesselId`, `limit` | The headline values of the view against the period before, one table, and the names of the others |
| `get_attention_summary` | optional `range`, `subtreeId` | What the work took from people, with the open backlog |
| `get_team_performance` | optional `employeeId` (the manager, default yourself), `range`, `limit` | Per direct report: first-pass rate, rework, findings received and upheld, wake yield, attention caused |
| `compare_revisions` | `employeeId`, `revision`; optional `against` | The work under a revision against the work under the last one before it, with what can be told from it |
| `get_lineage_summary` | `lineageId` | One lineage in numbers |

Each cell is text, such as `9 of 11 (82%, 52 to 95)`, `3 of 4 (too few for a rate)` or `Unavailable: ...`. A table has 10 rows unless
`limit` says otherwise, at most 50, and a note says how many were left out.

---

### health_check_model_endpoints

Probe all enabled model endpoints, deduplicated by base URL, and persist each endpoint's health status. Returns the number of distinct base URLs that were probed.

**Input Schema:**

```json
{
  "type": "object",
  "properties": {}
}
```

No parameters required.

**Response:** [ModelEndpointHealthSweepResponse](#modelendpointhealthsweepresponse) object.

```json
{ "DistinctBaseUrlsProbed": 3 }
```

---

### backup

Create a backup of the Armada database and settings as a ZIP archive. SQLite only. The master key of the vault is not in the archive: back it up on its own, or the stored secrets cannot be read after a restore.

**Input Schema:**

| Parameter | Type | Required | Description |
|---|---|---|---|
| `outputPath` | string | No | File path for the backup ZIP. Defaults to `~/.armada/backups/armada-backup-{timestamp}.zip` |

**Response:**

```json
{
  "Path": "~/.armada/backups/armada-backup-20260311T120000Z.zip",
  "TimestampUtc": "2026-03-11T12:00:00.0000000Z",
  "SchemaVersion": 200,
  "SizeBytes": 245760,
  "RecordCounts": {
    "fleets": 2,
    "vessels": 5,
    "captains": 3,
    "missions": 42,
    "voyages": 8,
    "docks": 6,
    "events": 120,
    "merge_entries": 3
  },
  "BlackBox": { "DatabaseEntries": 12, "ExternalEntries": 0, "ExternalTargets": [], "Message": null }
}
```

**ZIP Contents:**

| File | Description |
|---|---|
| `armada.db` | SQLite database snapshot created via the SQLite online backup API |
| `settings.json` | Current Armada server configuration. Secrets stay in the vault, so a token is here only by the name of its secret |
| `manifest.json` | Backup metadata: timestamp, schema version, Armada version, record counts per table, black box inventory |

---

## Per-Step Captain Selection

Employees can carry a default captain, and a dispatch can dictate which captain runs each pipeline step, with a capability-tier fallback when that captain is busy. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) for the full model.

- `create_employee` / `update_employee` accept `defaultCaptainId` (a `cpt_` id, validated against an existing captain). `update_employee` clears it with an empty string. `get_employee` returns it.
- `dispatch` accepts `captainAssignments`, an array of `{ employeeName, captainId, fallbackTier, strictCaptain }` that binds each pipeline step (employee) to a preferred captain and a fallback tier (`Economy` | `Standard` | `Premium`). Entries in `missions` may also carry a per-mission `requestedCaptainId` and `tier`.
- Mission responses (`mission_status`, `get_mission_diff`, `get_mission_log`, `enumerate` for missions) include both `requestedCaptainId` (the preferred captain) and `captainId` (the captain that actually ran).

## Every tool

The complete list for this version. A tool without a section above is described in full by its own schema, which an MCP client
reads with `tools/list`, and in the page of its feature. Who may call one also depends on the caller: see
[Tool permissions](#tool-permissions) and [Calls of a Mission](#calls-of-a-mission).

<!-- BEGIN GENERATED: tools (scripts/common/generate-api-surface.sh) -->

402 tools. A `*` marks an argument that is required.

| Tool | What it does | Arguments | Auth |
|---|---|---|---|
| `ack_incoming_item` | Mark an item of your inbox done (Acknowledged) once you have dealt with it, so no later run is handed it again. | `itemId`* | Authenticated |
| `act_for_team` | Take on a request of an employee below you, so that the act runs under your authority. | `continuationToken`, `idempotencyKey`, `maxResults`, `proposalId`, `reason`, `skip` | Authenticated |
| `add_registry` | Add a package registry that vessels publish to: its address, the secret that holds its key, and the packages. | `kind`*, `name`*, `url`*, `brokered`, `enabled`, `idempotencyKey`, `keyExpiresUtc`, `keyIssuedUtc`, `keyPageUrl`, `keyReach`, `packages`, `publishUrl`, `registryId`, `secretId` | TenantAdmin |
| `add_remote_employee` | Hire an agent outside Armada as a remote employee, or accept one a peer announced (give its employeeId). | `credentialSecretId`, `description`, `duties`, `employeeId`, `endpoint`, `idempotencyKey`, `mcpTool`, `name`, `parentEmployeeId`, `protocol`, `reason` | Authenticated |
| `add_vessel` | Register a new vessel (git repository) in a fleet | `fleetId`*, `name`*, `repoUrl`*, `auditCommand`, `defaultBranch`, `defaultPipelineId`, `enableModelContext`, `gitHubTokenOverride`, `idempotencyKey`, `lintCommand`, `maxParallelMissionsPerVoyage`, `maxParallelVoyages`, `projectContext`, `serializeOverlappingMissions`, `styleGuide`, `testCommand`, `workerEnvelope`, `workingDirectory` | TenantAdmin |
| `adopt_company_structure` | Reorganize the built-in employees into the company structure, in place: they keep their ids, prompts, captain priorities, ladders, limits and history and take their new names (an employee a person renamed keeps its name), the managers are added, and everyone moves under its manager. | `dryRun`, `reason` | TenantAdmin |
| `annotate_blackbox` | Add a note to a black box entry (body 1-8000 characters; recorded with authorKind Agent, or AskArmada from an executive's conversation). | `body`*, `entryId`, `idempotencyKey`, `missionId`, `voyageId` | Authenticated |
| `answer_escalation` | Answer an escalation that waits for you, with option (its number), answer (words) or both. | `escalationId`*, `answer`, `idempotencyKey`, `language`, `option`, `options`, `passUp`, `question`, `reason`, `recommendation` | Authenticated |
| `answer_inbox_item` | Answer an item of your inbox (enumerate inbox lists them with the options each takes). review: approve, deny. landing_failed: retry_landing, cancel. deployment_approval: approve, deny. proposal: approve, approve_and_allow, deny. cli_permission: allow_once, allow_for_conversation, allow_and_remember, deny. wake_attention: resume, pause. dispute: uphold, overrule, amend_plan, amend_specification. guard_freeze: release, raise_limit, close_lineage. escalation: choose, answer. lineage_renewal: release, raise_limit, close_lineage. failed: restart. model_alert: apply, ignore. | `itemId`*, `option`*, `argumentsBasis`, `choice`, `idempotencyKey`, `reason` | Authenticated |
| `apply_blackbox_recommendation` | Apply one configuration recommendation recorded in a black box entry's analysis (recommendationId) to prevent the failure next time; it runs only the recorded applyAction (for example an update_vessel patch), authorized as that tool. | `recommendationId`*, `confirmToken`, `dryRun`, `entryId`, `idempotencyKey`, `missionId`, `voyageId` | Authenticated |
| `apply_fleet_recommendations` | Apply fleet recommendations to an import batch: reuses tenant fleets with the same name (case-insensitive) or creates them, and assigns each listed vessel. | `batchId`*, `fleets`, `idempotencyKey` | TenantAdmin |
| `apply_manifest` | Apply an organization manifest: hire, change, move and retire employees as it says, with revisions of origin Manifest, and record the apply so that revert_manifest undoes it. | `manifest`*, `grantAuthority`, `idempotencyKey`, `only`, `reason` | Authenticated |
| `apply_model_alert_action` | Apply one suggested action of a model alert, only now and only this one: MoveDown moves the employee captain priority entries that select only this profile's captains to the bottom; RemoveFromEmployee removes them and clears the default captain when it is on this profile; Reevaluate starts a Quick Evaluate of a captain on this profile within the evaluation budgets; Ignore hides the alert for days (1-365, default 7); CompactTemplate is unavailable (no prompt variant per profile and employee). | `action`*, `id`*, `days` | Authenticated |
| `approve_deployment` | Approve a pending deployment and begin execution. | `deploymentId`*, `comment`, `idempotencyKey` | TenantAdmin |
| `approve_mission_review` | Approve a mission waiting at a pipeline review gate (status Review). | `missionId`*, `comment`, `conditional`, `seenReviewUtc` | TenantAdmin |
| `approve_proposal` | Approve an action that Armada or an executive proposed, so it runs now as you. | `proposalId`*, `argumentsBasis`, `conversationId`, `idempotencyKey`, `reason` | Authenticated |
| `armada_amend_plan` | Change slices of your plan that have not started, to answer the finding this run was started for. | `changes`*, `findingId`*, `reason`*, `idempotencyKey` | Authenticated |
| `armada_submit_plan` | Submit your plan (contract version 5) for this mission. | `contractVersion`*, `missions`*, `decisions`, `requirements` | Authenticated |
| `armada_submit_release` | Submit your release: the version with the reason for it, every artifact with its SHA-256 and where it went, the tag, the notes and your evidence. | `summary`*, `version`*, `artifacts`, `evidence`, `notes`, `tag`, `versionReason` | Authenticated |
| `armada_submit_report` | Submit your Research report: a summary, the full report as body (or bodyArtifactId for an artifact that holds it), every source with its link, and your confidence. | `confidence`*, `sources`*, `summary`*, `body`, `bodyArtifactId`, `confidenceReason` | Authenticated |
| `armada_submit_result` | Submit your stage result (complete, or blocked for a verifier), the report sections your contract lists, structured findings and the evidence you checked. | `status`*, `summary`*, `dispositions`, `evidence`, `findings`, `sections`, `verifications` | Authenticated |
| `armada_submit_triage` | Submit your Triage decision for the item: its classification, its priority, the earlier items it repeats, and where it goes (route, close, escalate or defer) with the reason. | `classification`*, `priority`*, `routing`*, `summary`*, `duplicates` | Authenticated |
| `armada_submit_verdict` | Submit your Judge verdict, the three review lenses, structured findings and the evidence you checked for this mission. | `blastRadius`*, `correctness`*, `sourceFidelity`*, `verdict`*, `evidence`, `findings`, `specConflict`, `summary`, `verifications` | Authenticated |
| `armada_submit_wake_outcome` | End your wake, once, from its turn, when you have checked what it names. | `outcome`*, `summary`*, `condition`, `nextWakeMinutes`, `wakeId` | Authenticated |
| `ask_user` | Ask the person in this conversation, on a card. | `questions`*, `idempotencyKey` | Authenticated |
| `assign_work` | Assign work to a direct report. | `kind`*, `employee`, `employees`, `idempotencyKey`, `instructions`, `join`, `objectiveId`, `pipeline`, `quorum`, `timeLimitMinutes`, `title`, `vesselId` | Authenticated |
| `authorize_captain_selection_recovery` | Authorize or revoke preferred-captain fallback and a soft-reserve exception for a Pending mission. | `missionId`*, `recovery`* | TenantAdmin |
| `backup` | Create a ZIP backup of the Armada database and settings for disaster recovery. | `idempotencyKey`, `outputPath` | AdminOnly |
| `cancel_agent_task` | Cancel a task that has not ended: the voyage it stands for is cancelled with it, and a question not yet read is withdrawn. | `taskId`* | Authenticated |
| `cancel_battery_run` | Cancel a fixture battery run as a stopped Full Evaluate does: no further task is dispatched, the open mission is cancelled (releasing its dock and captain), and the run ends Cancelled with finished results kept. | `id`*, `idempotencyKey`, `reason` | TenantAdmin |
| `cancel_fleet_action_run` | Cancel a fleet action run: pending targets are cancelled, running commands are killed, and unlanded voyages of a Mission run are cancelled. | `runId`*, `idempotencyKey` | TenantAdmin |
| `cancel_merge` | Cancel a queued merge entry | `entryId`*, `idempotencyKey` | TenantAdmin |
| `cancel_mission` | Cancel a specific mission | `missionId`*, `idempotencyKey` | TenantAdmin |
| `cancel_model_probe_run` | Cancel a running Evaluate (Quick or Full): no further probe, battery task or grading starts, the open battery mission is cancelled (releasing its dock and captain), and the run ends Cancelled with what finished kept; a Full run keeps a partial report marked incomplete. | `id`*, `idempotencyKey` | TenantAdmin |
| `cancel_turn` | Stop the turn running in a conversation. | `conversationId`*, `idempotencyKey` | Authenticated |
| `cancel_voyage` | Cancel an entire voyage and its Pending, Assigned, and Blocked missions. | `voyageId`*, `idempotencyKey` | TenantAdmin |
| `cancel_wake` | Cancel a one-time wake of yours that still waits. | `wakeId`* | Authenticated |
| `capture_captain_usage` | Capture usage for a tenant-owned captain. | `captainId`*, `harborId`, `idempotencyKey` | TenantAdmin |
| `categorize_vessel_import` | Run or retry fleet categorization for an import batch whose import finished: a captain reads a manifest of the batch's selected repositories and recommends fleets (FleetCategorization background job). | `batchId`*, `applyFleetsAutomatically`, `captainId`, `idempotencyKey`, `prompt` | TenantAdmin |
| `check_published` | Ask a registry whether it holds a version of a package and with which digest. | `package`*, `registryId`*, `version`* | Authenticated |
| `claim_publish_intent` | For the Publish stage of a release: the publish intents it holds at its registry, with the state of each. | `releaseId`* | Authenticated |
| `classify_stage_outcome` | Classify a stage outcome's suspected cause by hand (causeSource Manual, recorded with the caller as classifier); the rules never overwrite a manual cause. | `outcomeId`*, `cause`, `note` | Authenticated |
| `clean_scratch_workspace` | Delete the directory of a scratch workspace now. | `scratchWorkspaceId`* | Authenticated |
| `cli_permission_prompt` | Called by the harness, never by you: asks Armada whether a tool may run, and waits for the answer of a person or a rule. | `input`*, `tool_name`*, `tool_use_id` | Authenticated |
| `compare_revisions` | Compare an employee's work under a revision of its definition with its work under the revision before, or under another one. | `employeeId`*, `revision`*, `against` | Authenticated |
| `compose_pipeline` | Compose a stage list for one voyage and store it as a composed pipeline, then dispatch with the returned pipeline id. | `stages`*, `description`, `idempotencyKey`, `judgeStrength`, `preview` | Authenticated |
| `connect_teams` | Join two teams, the subtrees under two employees, so that their employees reach each other directly. | `firstEmployeeId`*, `secondEmployeeId`*, `idempotencyKey`, `reason` | Authenticated |
| `consult_employee` | Ask another employee a question and get its answer. | `employee`*, `question`*, `idempotencyKey`, `references` | Authenticated |
| `create_battery_pack` | Create battery pack. | `manifestJson`*, `packId`*, `idempotencyKey` | AdminOnly |
| `create_captain` | Register a new captain (AI agent) | `name`*, `active`, `allowedDuties`, `firstResponseTimeoutMs`, `idempotencyKey`, `loginId`, `maxConcurrency`, `model`, `modelEndpointId`, `muxAdapterType`, `muxApprovalPolicy`, `muxBaseUrl`, `muxEndpoint`, `muxMaxTokens`, `muxSystemPromptPath`, `muxTemperature`, `overrunAction`, `reasoningEffort`, `runtime`, `stageBudgetMinutes`, `systemInstructions`, `tier` | TenantAdmin |
| `create_cli_permission_rule` | Create a CLI permission rule (admins). | `action`*, `pattern`*, `captainId`, `description`, `employeeId`, `idempotencyKey`, `scope`, `tenantId`, `vesselId` | TenantAdmin |
| `create_conversation` | Start a conversation with an executive: the built-in one, or the one employeeId names (enumerate executives lists them). | `captainId`, `employeeId`, `folderId`, `harborId`, `idempotencyKey`, `objectiveId`, `shared`, `title`, `vesselId`, `workingDirectory` | Authenticated |
| `create_conversation_folder` | Create a folder for your conversations with one executive, at the top of its parent. | `name`*, `employeeId`, `idempotencyKey`, `parentFolderId` | Authenticated |
| `create_deployment` | Create a bounded deployment record and execute it immediately when approval is not required. | `autoExecute`, `environmentId`, `environmentName`, `idempotencyKey`, `missionId`, `notes`, `releaseId`, `sourceRef`, `summary`, `title`, `vesselId`, `voyageId`, `workflowProfileId` | TenantAdmin |
| `create_employee` | Create an employee in your tenant. | `name`*, `captainPriorities`, `defaultCaptainId`, `description`, `duties`, `evidence`, `firstResponseTimeoutMs`, `idempotencyKey`, `ladder`, `overrunAction`, `ownerUserId`, `parentEmployeeId`, `priorityAvailability`, `priorityExhaustion`, `promptTemplateName`, `reason`, `scope`, `selectionStrategy`, `shared`, `stageBudgetMinutes`, `title`, `turnSettings` | Authenticated |
| `create_failure_cause_rule` | Create a failure-cause rule. | `cause`*, `match`*, `name`*, `description`, `enabled`, `idempotencyKey`, `priority`, `tenantId` | Authenticated |
| `create_fleet` | Create a new fleet (collection of repositories) | `name`*, `description`, `idempotencyKey` | TenantAdmin |
| `create_fleet_action` | Create a reusable fleet action. | `name`*, `applicabilityCommand`, `applicabilityCommandWindows`, `commandText`, `commandWindows`, `defaultConcurrency`, `description`, `duty`, `employee`, `idempotencyKey`, `inputs`, `kind`, `missionMode`, `outputParser`, `pipelineId`, `promptTemplate`, `requiredTools`, `requiresCleanWorkingTree`, `requiresNetwork`, `scanSourceActionKey`, `timeoutSeconds` | TenantAdmin |
| `create_harbor` | [Experimental] Pre-register a Harbor. (experimental) | `name`*, `enabled`, `idempotencyKey`, `maxConcurrentJobs` | Authenticated |
| `create_memory` | Create a durable memory, or update the one with the same key. type is Episodic (what happened), Semantic (a fact) or Procedural (how to do something). memoryScope Employee is your own note; Team (a manager only) is read by everyone below you; Organization (the root executive only) by all. | `content`*, `employee`, `expectedVersion`, `fromUntrusted`, `idempotencyKey`, `key`, `memoryScope`, `pinned`, `salience`, `scope`, `sourceDetail`, `sourceKind`, `sourceMissionId`, `sourceVesselId`, `sourceVoyageId`, `summary`, `tags`, `topic`, `type`, `vesselId` | Authenticated |
| `create_mission` | Create and dispatch a standalone mission to a vessel, or, with workspaceKind Scratch or None, one that needs no repository | `description`*, `title`*, `branchStrategy`, `captainTarget`, `duty`, `employee`, `idempotencyKey`, `isEvaluation`, `mode`, `parentMissionId`, `requestedCaptainId`, `selectedPlaybooks`, `tier`, `vesselId`, `voyageId`, `workerEnvelope`, `workspace`, `workspaceKind` | TenantAdmin |
| `create_model_endpoint` | Create a managed model endpoint. | `baseUrl`*, `name`*, `apiKey`, `authHeaderName`, `authQueryParameter`, `authType`, `authUsername`, `dimensionality`, `enabled`, `headers`, `idempotencyKey`, `inferenceOptions`, `kind`, `model`, `provider`, `timeoutMs` | Authenticated |
| `create_notification_endpoint` | Create a notification endpoint: an address Armada posts signed JSON events to. | `events`*, `name`*, `url`*, `active`, `cooldownSeconds`, `credentialSecret`, `idempotencyKey`, `minSeverity` | TenantAdmin |
| `create_objective` | Create an internal-first objective or intake-style record that can link vessels, conversations, voyages, checks, releases, deployments, and incidents. | `title`*, `acceptanceCriteria`, `backlogState`, `blockedByObjectiveIds`, `category`, `checkRunIds`, `conversationIds`, `deploymentIds`, `description`, `dueUtc`, `effort`, `evidenceLinks`, `fleetIds`, `idempotencyKey`, `incidentIds`, `kind`, `missionIds`, `nonGoals`, `owner`, `parentObjectiveId`, `priority`, `rank`, `refinementSummary`, `releaseIds`, `rolloutConstraints`, `status`, `suggestedPipelineId`, `tags`, `targetVersion`, `vesselIds`, `voyageIds` | TenantAdmin |
| `create_pipeline` | Create a new pipeline with an ordered sequence of employee stages | `name`*, `stages`*, `description`, `idempotencyKey`, `judgeStrength`, `maxArchitectSlices`, `maxParallelSlices`, `scope` | Authenticated |
| `create_playbook` | Create a new markdown playbook. | `content`*, `fileName`*, `active`, `description`, `idempotencyKey`, `scope` | TenantAdmin |
| `create_prompt_template` | Create a new prompt template. | `category`*, `content`*, `name`*, `active`, `description`, `idempotencyKey`, `scope` | Authenticated |
| `create_release` | Create a first-class release record from linked voyages, missions, and structured checks, with derived version, notes, and artifacts when available. | `checkRunIds`, `idempotencyKey`, `missionIds`, `notes`, `status`, `summary`, `tagName`, `title`, `version`, `vesselId`, `voyageIds`, `workflowProfileId` | TenantAdmin |
| `create_runtime_login` | Create a runtime login in the caller's tenant. runtime is required: ClaudeCode, Codex, Gemini, Cursor, Mux, OpenCode, ApiEndpoint, Custom, Pi, Antigravity (not ApiEndpoint or Custom); mode is HostDefault, ConfigDirectory, ApiKey (default ConfigDirectory, with a managed directory when configDirectory is omitted). apiKey is write-only; an ApiKey login without configDirectory gets the managed directory on its host. | `name`*, `runtime`*, `active`, `apiKey`, `configDirectory`, `harborId`, `idempotencyKey`, `maxConcurrentMissions`, `mode`, `notes` | TenantAdmin |
| `create_skill` | Create a skill. | `content`*, `name`*, `active`, `category`, `description`, `employeeId`, `idempotencyKey`, `reach`, `skillId` | Authenticated |
| `create_standing_order` | Set a standing order on an employee: what it looks after, what healthy looks like, what it may do without asking, where it escalates, and when it wakes. | `employeeId`*, `objective`*, `action`, `catchUp`, `cronExpression`, `escalateTo`, `healthy`, `idempotencyKey`, `instructions`, `maxIntervalMinutes`, `mayDo`, `minIntervalMinutes`, `pipeline`, `reason`, `schedule`, `standingOrderId`, `state`, `timeZone`, `title`, `vesselId`, `workDuty`, `workEmployee` | Authenticated |
| `create_trigger` | Create a trigger: what starts work when a webhook, an Armada event, GitHub or a chat channel delivers something. | `employee`*, `kind`*, `name`*, `targetKind`*, `authorityKinds`, `chatLinkId`, `chatSender`, `enabled`, `eventTypes`, `filter`, `idempotencyKey`, `intakeAction`, `labelMappings`, `pipeline`, `ratePerMinute`, `rotateSecret`, `standingOrderId`, `triggerId`, `vesselId`, `workDuty`, `workEmployee` | Authenticated |
| `create_workflow_profile` | Create a workflow profile. | `name`*, `abbreviatedUnitTestCommand`, `active`, `buildCommand`, `changelogGenerationCommand`, `deploymentVerificationCommand`, `description`, `e2eTestCommand`, `environments`, `expectedArtifacts`, `fleetId`, `idempotencyKey`, `integrationTestCommand`, `isDefault`, `languageHints`, `lintCommand`, `migrationCommand`, `ownershipScope`, `packageCommand`, `performanceCommand`, `publishArtifactCommand`, `releaseVersioningCommand`, `requiredInputs`, `rollbackVerificationCommand`, `scope`, `securityScanCommand`, `tenantId`, `unitTestCommand`, `vesselId` | TenantAdmin |
| `decide_cli_permission_request` | Allow once, allow and remember (store an allow rule; admins only), allow for the conversation (set the conversation to Bypass; the admin thread owner only), or deny a pending CLI permission request. | `decision`*, `requestId`*, `idempotencyKey`, `message`, `rulePattern`, `ruleScope` | Authenticated |
| `decide_dispute` | Decide a dispute that waits for you. | `decision`*, `findingId`*, `reason`*, `idempotencyKey` | Authenticated |
| `delete_battery_pack` | Delete battery pack. | `packId`* | AdminOnly |
| `delete_battery_pack_file` | Delete battery pack text file. | `packId`*, `path`* | AdminOnly |
| `delete_blackbox_entries` | Delete black box entries by id (entryIds, at most 1000; more is InvalidArgument with Code CollectionLimitExceeded before anything is deleted). | `entryIds`* | TenantAdmin |
| `delete_captain` | Delete a captain. | `captainId`* | TenantAdmin |
| `delete_captains` | Permanently delete multiple captains from the database by ID. | `ids`* | TenantAdmin |
| `delete_cli_permission_rule` | Delete a CLI permission rule (admins of the rule's tenant). | `ruleId`* | TenantAdmin |
| `delete_conversation` | Permanently delete a conversation and its messages, cancelling its turn if one is running. | `conversationId`* | Authenticated |
| `delete_conversation_folder` | Delete a conversation folder with all of its subfolders and every conversation in them, pinned and archived ones too. | `folderId`*, `keepConversations` | Authenticated |
| `delete_dock` | Delete a dock and clean up its git worktree. | `dockId`* | TenantAdmin |
| `delete_docks` | Permanently delete multiple docks and their git worktrees from the database by ID. | `ids`* | TenantAdmin |
| `delete_event` | Delete a single event by ID. | `eventId`* | TenantAdmin |
| `delete_events` | Permanently delete multiple events from the database by ID. | `ids`* | TenantAdmin |
| `delete_failure_cause_rule` | Delete a failure-cause rule. | `ruleId`* | Authenticated |
| `delete_fleet` | Delete a fleet by ID | `fleetId`* | TenantAdmin |
| `delete_fleet_action` | Delete a fleet action. | `actionId`* | TenantAdmin |
| `delete_fleets` | Permanently delete multiple fleets from the database by ID. | `ids`* | TenantAdmin |
| `delete_harbor` | [Experimental] Delete a Harbor registration by ID. (experimental) | `harborId`* | Authenticated |
| `delete_memory` | Delete a memory by id. | `memoryId`* | Authenticated |
| `delete_merge` | Permanently delete a terminal merge queue entry from the database. | `entryId`* | TenantAdmin |
| `delete_missions` | Permanently delete multiple missions from the database by ID. | `ids`* | TenantAdmin |
| `delete_model_endpoint` | Delete a managed model endpoint by ID. | `endpointId`* | Authenticated |
| `delete_notification_endpoint` | Delete a notification endpoint, its signing secret and its delivery log. | `endpointId`* | TenantAdmin |
| `delete_objective` | Delete one objective/backlog entry and its snapshot history. | `objectiveId`* | TenantAdmin |
| `delete_pipeline` | Delete a pipeline by name. | `name`* | Authenticated |
| `delete_playbook` | Delete a playbook by ID. | `id`* | TenantAdmin |
| `delete_runtime_login` | Delete a runtime login. | `loginId`*, `replacementLoginId`, `unbind` | TenantAdmin |
| `delete_skill` | Delete a skill and take it off every employee. | `skillId`*, `employeeId` | Authenticated |
| `delete_trigger` | Delete a trigger and its signing secret. | `triggerId`* | Authenticated |
| `delete_vessel` | Delete a vessel by ID. | `vesselId`* | TenantAdmin |
| `delete_vessels` | Permanently delete multiple vessels from the database by ID. | `ids`* | TenantAdmin |
| `delete_voyages` | Permanently delete multiple voyages and their associated missions from the database by ID. | `ids`* | TenantAdmin |
| `delete_workflow_profile` | Delete a workflow profile by ID. | `id`* | TenantAdmin |
| `delete_workflow_profiles` | Permanently delete multiple workflow profiles by ID. | `ids`* | TenantAdmin |
| `deny_deployment` | Deny a pending deployment, so it never runs. | `deploymentId`*, `comment`, `idempotencyKey` | TenantAdmin |
| `deny_mission_review` | Deny a mission waiting at a pipeline review gate (status Review). | `missionId`*, `action`, `comment`, `seenReviewUtc` | TenantAdmin |
| `deny_proposal` | Deny an action that Armada or an executive proposed. | `proposalId`*, `conversationId`, `idempotencyKey`, `reason` | Authenticated |
| `diff_blackbox_entries` | Compare two black box entries (two attempts of a mission, or any two you can see): what differs in captain, runtime, model, employee, status, phase and step, Armada version, failure kind and fingerprint, base commit and target tips, every effective configuration value, and the files each mission changed. | `entryId`*, `otherEntryId`* | Authenticated |
| `disconnect_teams` | Remove a team connection. | `teamConnectionId`* | Authenticated |
| `discover_runtime_logins` | List login locations on the Admiral host (or a Harbor) that Armada does not track yet, ready to adopt. | `harborId`, `idempotencyKey` | TenantAdmin |
| `discover_vessels` | Discover git repositories on the Admiral host to onboard as vessels. | `directories`, `idempotencyKey`, `maxDepth`, `roots`, `runInBackground` | TenantAdmin |
| `dispatch` | Dispatch a new voyage with missions to a vessel. | `title`*, `approvalOptions`, `captainAssignments`, `captainTarget`, `description`, `draft`, `idempotencyKey`, `isEvaluation`, `landingMode`, `missions`, `objectiveId`, `pipeline`, `pipelineId`, `selectedPlaybooks`, `vesselId` | TenantAdmin |
| `dispose_finding` | Answer a finding that is addressed to you: Fixed (with commitHash for a change), Rejected (with reason), Deferred (with reason; it goes to the backlog as an objective) or Duplicate (with reason and duplicateOfFindingId). | `disposition`*, `findingId`*, `commitHash`, `duplicateOfFindingId`, `idempotencyKey`, `objectiveId`, `reason` | Authenticated |
| `draft_failure_cause_rule` | Draft (without storing) a failure-cause rule from a classified stage outcome: its cause and tenant, priority 5, and a match on its failure kind, runtime failure kind, stage-check status and reason, disposition and employee. | `outcomeId`* | Authenticated |
| `duplicate_model_endpoint` | Create an edited copy of an editable endpoint. | `configuration`*, `endpointId`*, `idempotencyKey` | Authenticated |
| `enqueue_merge` | Add a branch to the merge queue for testing and merging | `branchName`*, `vesselId`*, `idempotencyKey`, `missionId`, `priority`, `targetBranch`, `testCommand` | TenantAdmin |
| `enumerate` | List anything Armada keeps, a page at a time. entityType names the collection; every other argument is a filter, and one that a collection does not take is refused. | `entityType`*, `action`, `active`, `beforeSequence`, `captainId`, `continuationToken`, `conversationId`, `createdAfter`, `createdBefore`, `decisionId`, `duty`, `employee`, `employeeId`, `eventType`, `fleetId`, `folderId`, `guard`, `harborId`, `includeArchived`, `includeContext`, `includeDescription`, `includeInactive`, `includeNotes`, `includeOutput`, `includePayload`, `includeTestOutput`, `includeUsage`, `lineageId`, `loginId`, `maxConcurrency`, `maxResults`, `messageId`, `messageThreadId`, `missionId`, `name`, `objectiveId`, `order`, `outcome`, `parentEmployeeId`, `parentMissionId`, `placedBy`, `releaseId`, `rootEmployeeId`, `rootKind`, `rootLineageId`, `rootsOnly`, `runId`, `runtime`, `scope`, `scopeId`, `search`, `severity`, `sharedWithMe`, `skip`, `sortBy`, `source`, `standingOrderId`, `status`, `subjectKind`, `tenantId`, `triggerId`, `turnId`, `unfiled`, `vesselId`, `voyageId`, `waitingGate` | Authenticated |
| `escalate` | Ask your manager a question you cannot settle. | `question`*, `blocking`, `context`, `idempotencyKey`, `language`, `options`, `recommendation`, `severity` | Authenticated |
| `evaluate_autoland` | Dry-run the vessel's auto-land predicate against a mission's captured diff without landing it. | `missionId`* | Authenticated |
| `evaluate_captain` | Start an Evaluate. | `captainId`, `depth`, `employees`, `evaluatorCaptainId`, `idempotencyKey`, `modelEndpointId`, `packs`, `runCount` | Authenticated |
| `evaluate_model_alerts` | Run one model alert evaluation pass now: the scorecard of every (model profile, employee) with production attempts in the last 30 days is checked against the thresholds; crossed conditions raise or keep one alert each and conditions that no longer hold are resolved. |  | Authenticated |
| `evaluate_vessel_health` | Start a background vessel health evaluation job for specific vessels, a fleet, or every active vessel. | `fleetId`, `force`, `idempotencyKey`, `vesselIds` | TenantAdmin |
| `explain_assignment` | Why this employee runs a mission on this captain: how the employee and the captain were chosen, who chose (Person, Executive, Planner, Default or Ladder), the reason code, the fit result, the captains passed over and the employee's first-pass rate on the captain. | `missionId`* | Authenticated |
| `explain_guard` | Which guard limits apply to an employee or a lineage, where each comes from, how much of it is used, and what the guard does when it trips. | `employeeId`, `guard`, `lineageId` | Authenticated |
| `explain_proposal` | Say why you ask for something you proposed, so the person who decides knows. | `proposalId`*, `expiresInMinutes`, `reason` | Authenticated |
| `export_blackbox_fixture` | Export a black box entry as a sanitized regression fixture (record without secrets, tenant and user ids, host paths or repository URL, plus the rule ids and triage the advisor produces now), to add under src/Test.Shared/Fixtures/BlackBox with a test. | `entryId`, `missionId`, `name`, `voyageId` | AdminOnly |
| `export_manifest` | Write the employees you may see, or the subtree below one, as an organization manifest (YAML): executives, employees, managers, duties, instructions, routing by captain and login name, and authority as requests. | `employeeId`, `name` | Authenticated |
| `file_finding` | Raise a finding: something is wrong with what you work from. | `scenario`*, `subjectKind`*, `artifactId`, `evidence`, `file`, `idempotencyKey`, `line`, `missionId`, `requiredFix`, `severity`, `slice` | Authenticated |
| `file_report` | File a report: Status (how your area does), Incident (what went wrong), Decision (what and why), Handoff (what the next one must know) or Brief (a root executive to its owner, in the owner's language). | `title`*, `audience`, `body`, `decisions`, `health`, `idempotencyKey`, `issues`, `kind`, `metrics`, `wakeId` | Authenticated |
| `find_employees` | Find employees by duty, skill, tag or words, in your organization, among shared employees and in connected teams. | `continuationToken`, `duty`, `from`, `maxResults`, `skill`, `skip`, `tag`, `text` | Authenticated |
| `fleet_action_run_status` | Get a fleet action run with its target counts (succeeded, failed, skipped, cancelled). | `runId`* | Authenticated |
| `freeze` | Hold an employee, subtree, lineage, tenant or the server until a person releases the freeze. | `reason`*, `scope`*, `cancel`, `idempotencyKey`, `scopeId`, `tenantId` | Authenticated |
| `get_agent_card` | Read an employee's Agent Card: what it does, a skill per duty and per skill it has with examples, and the card's lint. | `employeeId`* | Authenticated |
| `get_agent_task` | Read a task with its history: who assigned what to whom, its state (A2A's: Submitted, Working, InputRequired, AuthRequired, Completed, Failed, Canceled, Rejected), the voyage, mission or conversation it stands for, and its result. | `taskId`* | Authenticated |
| `get_artifact` | Get an artifact: its record and its content, as Text when it is UTF-8 and as ContentBase64 otherwise. | `artifactId`*, `maxBytes`, `offset` | Authenticated |
| `get_attention_summary` | Read what your team's work took from people in a range: acts per shipped change, how long people took and waited, the kinds of item, and which employee caused them. | `range`, `subtreeId` | Authenticated |
| `get_battery_pack` | Get battery pack. | `packId`* | Authenticated |
| `get_battery_run` | Get one fixture battery run visible to the caller: its provenance (seed, sampling settings, battery version, configuration revision) and outcome counts. | `id`* | Authenticated |
| `get_blackbox` | Get the black box of a failed mission or voyage: start here when asked why something failed. | `entryId`, `format`, `missionId`, `redactHosts`, `voyageId` | Authenticated |
| `get_blackbox_bundle` | Build a maintainer bundle: up to max (1-50, default 50) of the newest matching black box entries grouped by fingerprint (highest resilience severity first, then most frequent), as one Markdown document with the brief, proposed Armada changes and regression test of each failure mode (format Markdown, default) or JSON summaries. | `allFailures`, `captainId`, `createdAfter`, `createdBefore`, `fingerprint`, `fleetId`, `format`, `isCurrent`, `kind`, `max`, `missionId`, `path`, `phase`, `pinned`, `redactHosts`, `resilienceScope`, `resolution`, `state`, `step`, `subjectType`, `triage`, `vesselId`, `voyageId` | Authenticated |
| `get_blackbox_fingerprint_trend` | Get the trend of one black box failure mode: occurrences of the fingerprint per Armada version (ordered by first sighting, with open and ArmadaFixed counts; at most 1000 entries and 100 versions), to see whether a release fixed it. | `fingerprint`* | Authenticated |
| `get_blackbox_recovery_stats` | Get one page of black box recovery path statistics over the confirmed recovery runs you can see: per rule and path, runs, succeeded (the mission completed afterwards), failed, pending, expired and successRate; most runs first. | `continuationToken`, `maxResults`, `ruleId`, `skip`, `vesselId` | Authenticated |
| `get_blackbox_retention` | Get the black box retention status: the policy, entry counts (total, pinned, deleting, expired), bytes, the next garbage collection run and the last run's report. |  | TenantAdmin |
| `get_blackbox_storage` | Get the black box storage status: the configured target, its health, whether writes fall back to the database, and bytes per target. |  | AdminOnly |
| `get_blackbox_timeline` | Get one page of a black box entry's combined timeline: the entry (captured, enriched, analyzed, resolved) and its notes, the mission or voyage and their events, the dock, the merge queue entry, the captain's events in the mission's window and the Harbor link events, in one order (oldest first unless order is CreatedDescending). | `entryId`*, `continuationToken`, `maxResults`, `order`, `skip` | Authenticated |
| `get_captain` | Get details of a specific captain (AI agent) | `captainId`* | Authenticated |
| `get_captain_first_response` | Observed time to first response (p50, p95, max) of a captain over its most recent stage attempts (default 50). | `captainId`* | Authenticated |
| `get_captain_log` | Get the current session log for a captain. | `captainId`*, `lines`, `offset` | Authenticated |
| `get_captain_selection` | Read the current admitted attempt and latest retained decision for a visible mission. | `missionId`* | Authenticated |
| `get_captain_selection_decision` | Read an immutable decision, recorded policy, scoped candidate page, per-reason counts of unlisted candidates and runtime model evidence. tenantId override requires a global administrator. | `decisionId`*, `continuationToken`, `maxResults`, `skip`, `tenantId` | Authenticated |
| `get_captain_selection_history` | Page a visible mission's retained selection decisions. | `missionId`*, `query` | Authenticated |
| `get_captain_stage_speed` | Observed stage duration of a captain per employee (p50, p95, samples) over its most recent completed stages (default 50), with the fleet median and a slow flag (p50 more than 5 times the fleet median). | `captainId`*, `duty`, `employee` | Authenticated |
| `get_captain_tools` | Describe the runtime-visible tool sources (at most 256) and tool counts of a specific captain, with one page of its named tools (Tools, ordered by source kind, source, and name). | `captainId`*, `continuationToken`, `maxResults`, `refresh`, `skip`, `sourceKind` | Authenticated |
| `get_check_run` | Inspect one structured check run including status, output, artifacts, parsed test summary, and coverage summary. | `checkRunId`* | Authenticated |
| `get_cli_permission_request` | Get one CLI permission request visible to the caller. | `requestId`* | Authenticated |
| `get_consult` | Read a consult: who asked whom, the question, its state (Queued, Running, Answered, Unanswered, Failed, Cancelled) and the answer. | `consultId`* | Authenticated |
| `get_conversation` | Get one conversation with its executive, vessel and objective, whether its office may read it, counts of its tracked work, pending proposals and pending CLI permission requests, and the running turn's progress (with its tool call count). | `conversationId`* | Authenticated |
| `get_deployment` | Inspect one deployment including approval, verification, rollback, linked checks, and request-history evidence. | `deploymentId`* | Authenticated |
| `get_dispute` | Read a dispute over a finding: both positions with their evidence, who decides, and the decision when there is one. | `findingId`* | Authenticated |
| `get_dock` | Get a dock (git worktree) by ID. | `dockId`* | Authenticated |
| `get_employee` | Get one employee by ID or by name. | `employeeId`, `name` | Authenticated |
| `get_employee_track_record` | Get the track record of one employee: its work per duty, captain, model and revision; the findings it raised and how many were upheld; and for an employee that verifies, its detection rate and false positive rate on seeded changes, each with its counts and its 95 percent interval. | `employeeId`* | Authenticated |
| `get_escalation` | Read an escalation with its options and its history: who raised it, who held it, who answered what. | `escalationId`* | Authenticated |
| `get_failure_cause_rule` | Get one failure-cause rule visible to the caller. | `ruleId`* | Authenticated |
| `get_fleet` | Get one fleet and its vessel count (VesselCount). | `fleetId`* | Authenticated |
| `get_gate_report` | Get one stored acceptance gate report by id, or the newest with id latest. | `id`* | TenantAdmin |
| `get_handoff_artifact` | Get the complete handoff artifact of a stage attempt: numbered findings (file, line, severity, required fix), acceptance criteria, required actions, check results (passed, failed, skipped with reason, could not run), commit references, the full stage output and the full diff (or where to regenerate it). | `artifactId`* | Authenticated |
| `get_harbor` | [Experimental] Inspect one registered Harbor (host runner) by ID, including its advertised capabilities and connection status. (experimental) | `harborId`* | Authenticated |
| `get_harbor_metrics` | [Experimental] Charts for one Harbor over a window: jobs finished and failed per bucket (missions and other launches apart), slot usage (peak and average concurrent jobs against capacity), launch speed per runtime (median and p95 time to first output and total runtime), link health (connected, reconnecting, and down stretches and heartbeat round-trip times), token usage by runtime and model, and slots, tokens and launch speed by employee (the employees the caller may see by name; the rest as Others). range is 1h (1-minute buckets), 24h (30-minute buckets, default), or 7d (3-hour buckets). (experimental) | `harborId`*, `range` | Authenticated |
| `get_insights` | Read a view of Insights for your own team: Attention, Organization, People, Feedback, Escalations, Guards, Wakes, A2a, Publishing, Capacity or Cost. | `view`*, `bucket`, `captainId`, `duty`, `employeeId`, `executiveId`, `from`, `limit`, `loginId`, `range`, `subtreeId`, `table`, `to`, `vesselId` | Authenticated |
| `get_lineage` | Read a lineage: what one piece of work caused, with its missions, the lineages it opened, the totals of its root and the freeze that holds it. | `lineageId`* | Authenticated |
| `get_lineage_summary` | Read one lineage in numbers: what opened it, employees, hops, turns, missions, rework rounds, guards, acts of people, tokens, cost and how it ended. | `lineageId`* | Authenticated |
| `get_memory` | Read a single memory by id, including its full content. | `memoryId`* | Authenticated |
| `get_merge_entry` | Get details of a specific merge queue entry | `entryId`* | Authenticated |
| `get_mission_attempts` | Get a mission's attempt history: its recovery counters (redispatchAttempts, outputRepairAttempts, noOpRedispatchAttempts, stallRecoveryAttempts, and per cause modelTimeoutRecoveries, processExitRecoveries, admiralRestartRecoveries, hostLostRecoveries), tier-up state (tierUpCount, tieredUpFromCaptainId, tieredUpFromModel, tier, reworkTieredUp), employee and mode, and every recorded attempt oldest first with captain, model, disposition (Completed, Relaunched, OutputRepair, TieredUp, Failed, Interrupted, Cancelled, Pending), failureKind, runtimeFailureKind, contractRepairKind, isRepair, tiered up, nextCaptainId, judgeVerdict and timing. | `missionId`* | Authenticated |
| `get_mission_diff` | Get the git diff of changes made by a captain for a mission. | `missionId`* | Authenticated |
| `get_mission_log` | Get the session log for a mission. | `missionId`*, `formatted`, `lines`, `offset` | Authenticated |
| `get_mission_submissions` | List what a mission submitted through armada_submit_plan, armada_submit_verdict or armada_submit_result, newest first, one entry per accepted submission with its attempt, source and typed content. | `missionId`* | Authenticated |
| `get_model_alert` | Get one model alert visible to the caller with its counts, applied-action record and suggested actions (MoveDown, RemoveFromEmployee, CompactTemplate, Reevaluate, Ignore), each with availability and the reason when unavailable. | `id`* | Authenticated |
| `get_model_alert_thresholds` | Get the model alert thresholds: defaults (every value set; built-in: first pass below 0.5 over at least 8 missions, 3 tier-ups away in a row, protocol repairs above 0.3 over at least 8 attempts, tokens per accepted result above 2x the employee median across other profiles with at least 5 accepted results on each side) and per-employee overrides (a null value keeps the default). |  | Authenticated |
| `get_model_endpoint` | Inspect one managed model endpoint (embedding or inference) by ID. | `endpointId`* | Authenticated |
| `get_model_endpoint_first_response` | Observed time to first response (p50, p95, max) of a model endpoint over its most recent stage attempts (default 50). | `endpointId`* | Authenticated |
| `get_model_probe_run` | Get one Evaluate run visible to the caller, with its per-probe results (Pass, Fail, or CouldNotRun with the reason) and the observations each probe recorded. | `id`* | Authenticated |
| `get_model_profile` | Get one model profile visible to the caller (the model as served: runtime, provider, model and served context) with its capabilities, rendering overrides, recovery policy overrides (recovery) and the policy in effect for its captains (effectiveRecovery: maxResumes, unclassifiedResumes, transientGraceMinutes, judgeReworkRounds, outputRepairAttempts, tierUpAfterResumes), notes and immutable revisions (runtime version, model digest, sampling, tool configuration, compatibleWith, firstSeenUtc), oldest first. | `id`* | Authenticated |
| `get_model_scorecard` | Get the read-only scorecard of one (model profile, employee), optionally one vessel, over a rolling window: the last windowDays days or the last windowMissions missions, whichever is smaller (default 30 days, 50 missions). | `id`*, `duty`, `employee`, `vesselId`, `windowDays`, `windowMissions`, `workspaceKind` | Authenticated |
| `get_objective` | Read one objective with its acceptance criteria and everything linked to it. | `objectiveId`* | Authenticated |
| `get_organization_advice` | Read advice about the organization: employees with no work in 30 days, managers at their span limit, two employees with the same definition, employees no captain may serve, and Agent Cards that fail the lint. | `continuationToken`, `employeeId`, `kind`, `maxResults`, `skip` | Authenticated |
| `get_organization_tree` | Read who reports to whom: the tree below one employee, or a page of whole trees by the name of the root. | `continuationToken`, `employeeId`, `includeRetired`, `maxResults`, `skip` | Authenticated |
| `get_pipeline` | Get a pipeline by name, including its stages | `name`* | Authenticated |
| `get_playbook` | Get a playbook by ID. | `id`* | Authenticated |
| `get_prompt_template` | Get a prompt template by name. | `name`* | Authenticated |
| `get_release` | Inspect one release record including linked voyages, missions, checks, versions, tags, notes, and derived artifacts. | `releaseId`* | Authenticated |
| `get_reliability_summary` | Pipeline reliability per (model, employee) over a window from stage outcomes: attempts, completed, failed, relaunched, repairs, tier-ups, unclassified, completionRate, unclassifiedRate, failureKinds, runtimeFailureKinds, tiers (attempts per captain tier) and medianDurationMs, plus totals. | `continuationToken`, `descending`, `duty`, `employee`, `fromUtc`, `includeEvaluation`, `maxResults`, `model`, `skip`, `sort`, `tenantId`, `toUtc`, `vesselId` | Authenticated |
| `get_report` | Read a report or a brief with its metrics, issues and decisions. | `reportId`* | Authenticated |
| `get_runbook` | Inspect one runbook including parameters, bound workflow profile, environment, and step structure. | `runbookId`* | Authenticated |
| `get_runbook_execution` | Inspect one runbook execution including completed steps, notes, and deployment or incident linkage. | `runbookExecutionId`* | Authenticated |
| `get_runtime_login` | Inspect one runtime login (a vendor account for one harness on one host): mode, directory, observed account email (per RuntimeLogins.IdentityDisplay), plan, status and expiry. | `loginId`* | Authenticated |
| `get_runtime_login_sign_in` | Get the exact command to sign a runtime login in on its host, per shell (POSIX and PowerShell), with notes. | `loginId`* | TenantAdmin |
| `get_runtime_logins_summary` | Summarize every runtime login in the caller's tenant in one small read: total, active and signed-in counts; counts by status, by harness and by host; the logins that need an operator (at most 25, most urgent first: SignedOut, Expired, Unreachable, Error, RenewalFailing, Expiring) with attentionCount; and the active login closest to its weekly and to its five-hour limit (leftPercent, resetsUtc). | `active`, `harborId`, `name`, `runtime` | Authenticated |
| `get_secret` | Get the value of a vault secret (password, token, API key, credential) that you were granted, when a person asks you to use it or your mission needs it. | `secret`*, `reason` | Authenticated |
| `get_stage_outcome` | Get one stage outcome visible to the caller. | `outcomeId`* | Authenticated |
| `get_stage_speed` | Observed stage duration per employee of every captain with completed stages in the caller's tenant: p50, p95, samples, the fleet median and which captains are slow. | `duty`, `employee` | Authenticated |
| `get_team_performance` | Read how each direct report of a manager does, its own work only: first-pass rate, rework rounds, findings received and upheld, wake yield and the attention it caused. | `employeeId`, `limit`, `range` | Authenticated |
| `get_trial` | Read a trial or shadow run with its counts, outcome and summary. | `trialId`* | Authenticated |
| `get_usage_pricing_status` | Read the status of the optional Weathertop rate catalog behind the usage cost fields (same as GET /api/v1/usage/pricing): enabled, baseUrl, state (Disabled, Pending, Ready, Stale, Error), lastAttemptUtc, lastSuccessUtc, lastError, asOf, providerCount, modelCount, historyModelCount. |  | Authenticated |
| `get_usage_selection_settings` | Read the effective server-wide captain-selection policy, live revision, strategies and override metadata. |  | AdminOnly |
| `get_vessel` | Get details of a specific vessel (repository) | `vesselId`* | Authenticated |
| `get_vessel_blackbox_doctor` | Get a vessel's black box configuration doctor: the configuration recommendations that recur across its black box entries in a window (windowDays 1 to 365, default 30), one row per rule and setting with count, first and last seen, the suggested value and the newest entry as the example (apply it with apply_blackbox_recommendation). | `vesselId`*, `continuationToken`, `maxResults`, `skip`, `windowDays` | Authenticated |
| `get_voyage_blackbox_cascade` | Get a voyage's black box cascade graph: its missions (status, failure kind, current black box entry; at most 200) and the edges between them (DependsOn, CancelledBecause, BlockedBy, Sibling), with the cascade root (the earliest failure with no failed dependency) and its entry. | `voyageId`* | Authenticated |
| `get_voyage_blockers` | Why a voyage is not finished (VoyageBlockerReport): one blocker per unfinished stage that is not simply running, with its Reason (WaitingForCapacity, WaitingOnDependency, HeldForReview, AwaitingLanding, LandingInProgress, LandingFailed, BackingOff, OverBudget, PausedForPerson, RecoveryPending, NoEligibleCaptain, Unknown), MissionId, SinceUtc, EstimatedClearUtc when computable, Summary (one sentence) and Actions (each an existing mission endpoint: retry landing, approve the review, restart with a longer budget or a chosen captain). | `voyageId`* | Authenticated |
| `get_workflow_profile` | Get a workflow profile by ID, including every command stage checks run (build, unit test, integration, e2e, migration, security scan, performance, package, release, deploy verification) and its environments. | `id`* | Authenticated |
| `grant_authority` | Pass an authority you hold down to an employee below you. | `employeeId`*, `kind`*, `delegable`, `depthLimit`, `expiresUtc`, `headcountLimit`, `idempotencyKey`, `parallelLimit`, `reason`, `scopes` | Authenticated |
| `grant_secret` | Pass a secret you were granted down to an employee below you. | `employeeId`*, `scopes`*, `secret`*, `delegable`, `deliveryMode`, `expiresUtc`, `fileName`, `harborId`, `idempotencyKey`, `sourceGrantId`, `toolServerId`, `variableName` | Authenticated |
| `grant_tool_server` | Give a tool server to an employee under UseToolServer; its runs get the server from then on. | `employeeId`*, `toolServerId`* | TenantAdmin |
| `health_check_model_endpoints` | Run a health sweep across all enabled model endpoints, deduplicated by base URL, and refresh their health status. | `idempotencyKey` | Authenticated |
| `hire_employee` | Hire an employee under you or an employee below you, inside your Hire authority; naming a captain, login, runtime or model also needs ChooseCaptain. | `name`*, `authority`, `captainPriorities`, `defaultCaptainId`, `description`, `duties`, `idempotencyKey`, `instructions`, `parentEmployeeId`, `promptTemplateName`, `reason`, `templateId`, `title` | Authenticated |
| `ignore_model_alert` | Hide a model alert from the inbox for a number of days (1-365, default 7); it shows again afterwards if the condition still holds. | `id`*, `days` | Authenticated |
| `import_vessels` | Import candidates from a discover_vessels batch as vessels. | `batchId`*, `allNew`, `applyFleetsAutomatically`, `captainId`, `categorize`, `defaultPipelineId`, `fleetId`, `idempotencyKey`, `landingMode`, `paths`, `prompt` | TenantAdmin |
| `lint_mission_brief` | Lint a mission brief before dispatch: BRIEF-DEP-001 dependency language ("after mission 2 lands", "depends on", "mission N") without dependsOnMissionId, BRIEF-NOOP-001 a verification-only brief that is likely to fail as NoOp, BRIEF-PATH-001 a path whose top-level directory the vessel does not have (needs vesselId), BRIEF-PATH-002 a host or parent-relative path. | `dependsOnMissionId`, `description`, `title`, `vesselId` | Authenticated |
| `list_battery_packs` | List the fixture battery packs (each a fixture repository plus its tasks, defined as data), with each task's employee, grader (command, byteComparison, seededSet, mutation, rubric) and toolchain. | `continuationToken`, `maxResults`, `skip` | Authenticated |
| `list_battery_results` | List one page of a fixture battery run's per-task results (Passed, Failed, CouldNotRun or PendingEvaluation), each with the grader's evidence and the captain's raw output. | `runId`*, `continuationToken`, `maxResults`, `order`, `skip`, `status` | Authenticated |
| `list_battery_runs` | List one page of fixture battery runs visible to the caller, newest first, without their per-task results. | `captainId`, `continuationToken`, `maxResults`, `skip`, `status`, `tenantId` | Authenticated |
| `list_blackbox_entries` | List one page of black box entries visible to the caller, newest first, filtered by vesselId, voyageId, missionId, captainId, fleetId, phase, step, kind, triage, resolution, state, fingerprint (compare failures of the same mode), pinned, isCurrent, path (any file role), resilienceScope (true for Armada's handoff and landing failures) and createdAfter/createdBefore. | `captainId`, `continuationToken`, `createdAfter`, `createdBefore`, `fingerprint`, `fleetId`, `isCurrent`, `kind`, `maxResults`, `missionId`, `order`, `path`, `phase`, `pinned`, `resilienceScope`, `resolution`, `skip`, `state`, `step`, `subjectType`, `triage`, `vesselId`, `voyageId` | Authenticated |
| `list_blackbox_fingerprints` | List one page of black box failure modes (entries grouped by fingerprint) with count, open count, first and last seen, the newest entry and its phase, step and kind. | `continuationToken`, `createdAfter`, `createdBefore`, `maxResults`, `order`, `resolution`, `skip`, `vesselId` | Authenticated |
| `list_blackbox_hotspots` | List one page of black box hotspots: directories that recur in failures (conflicted, dirty, out of scope), most entries first, with file and entry counts and when last seen. | `continuationToken`, `createdAfter`, `createdBefore`, `maxResults`, `order`, `role`, `skip`, `vesselId` | Authenticated |
| `list_blackbox_nearby_successes` | List one page of the successful landings near a failure (success flight recorder): same vessel, within blackBox.nearbySuccessWindowHours of the failure, that changed files the failure also touched; most overlap first, then closest in time. | `entryId`*, `continuationToken`, `maxResults`, `skip` | Authenticated |
| `list_blackbox_notes` | List one page of the notes on a black box entry (operator, agent, executive and system annotations, including what every recovery run did), newest first. | `continuationToken`, `entryId`, `maxResults`, `missionId`, `order`, `skip`, `voyageId` | Authenticated |
| `list_blackbox_objects` | List one page of a black box entry's objects (record.json, the briefs and evidence such as evidence/git-status.txt or evidence/diff.patch) with content type, sizes and SHA-256. | `continuationToken`, `entryId`, `maxResults`, `missionId`, `order`, `skip`, `voyageId` | Authenticated |
| `list_blackbox_resilience_gaps` | List one page of Armada resilience gaps: failure modes (fingerprints) in Armada's own handoff and landing that the black box triaged ArmadaDefect, most severe first within the page, each with occurrences, open count, first and last seen, the Armada versions it was seen in, the severity (escalated by recurrence), whether Armada could have healed it (selfHealable), whether the verdict is only suspected, the detection gap and the top proposed Armada change, and the newest entry. | `continuationToken`, `createdAfter`, `createdBefore`, `maxResults`, `order`, `phase`, `resolution`, `skip`, `vesselId` | Authenticated |
| `list_failure_cause_rules` | List the failure-cause rules visible to the caller in evaluation order (priority ascending, then name), one page at a time: the caller's tenant plus the rules for every tenant, built-in rules included. | `continuationToken`, `maxResults`, `skip` | Authenticated |
| `list_gate_reports` | List stored acceptance gate reports (G1 to G12 measures with per-pipeline counts), newest first. | `continuationToken`, `maxResults`, `skip` | TenantAdmin |
| `list_handoff_artifacts` | List the handoff artifacts of a mission (one per stage attempt), newest first, one page at a time. | `missionId`*, `continuationToken`, `maxResults`, `skip` | Authenticated |
| `list_harbor_jobs` | [Experimental] One page of the captain launches recorded on a Harbor, newest first: job ID, mission, captain, runtime, launch and end times, outcome, and whether a stop was requested. openOnly lists only jobs that have not ended; use it to find an agent left running after its mission was cancelled. (experimental) | `harborId`*, `continuationToken`, `maxResults`, `openOnly`, `skip` | Authenticated |
| `list_model_alerts` | List model alerts (a scorecard threshold crossed for a model profile, revision group, employee and vessel scope), most recently raised first, one page at a time, each with its counts, applied-action record and suggested actions (with availability and the reason when unavailable). | `continuationToken`, `duty`, `employee`, `includeIgnored`, `maxResults`, `profileId`, `skip`, `status` | Authenticated |
| `list_model_probe_runs` | List Evaluate runs, newest first, one page at a time, without their per-probe results. | `captainId`, `continuationToken`, `maxResults`, `modelEndpointId`, `skip`, `status` | Authenticated |
| `list_model_profiles` | List model profiles, newest first, one page at a time, without their revisions. | `continuationToken`, `maxResults`, `model`, `provider`, `runtime`, `skip` | Authenticated |
| `list_objectives` | Enumerate backlog objectives with optional vessel, fleet, status, backlog-state, priority, and free-text filters. | `backlogState`, `category`, `continuationToken`, `effort`, `fleetId`, `kind`, `maxResults`, `owner`, `parentObjectiveId`, `priority`, `search`, `skip`, `status`, `targetVersion`, `vesselId` | Authenticated |
| `list_prompt_templates` | List prompt templates (lightweight, paginated), optionally filtered by category. | `category`, `continuationToken`, `maxResults`, `skip` | Authenticated |
| `list_stage_outcomes` | List stage outcomes (one per stage attempt: who ran it, what was observed, what Armada did next, and the suspected cause of a shortfall), newest first, one page at a time. | `captainId`, `causeSource`, `continuationToken`, `disposition`, `duty`, `employee`, `fromUtc`, `isEvaluation`, `maxResults`, `missionId`, `model`, `skip`, `suspectedCause`, `tenantId`, `toUtc`, `vesselId`, `voyageId` | Authenticated |
| `list_standing_approvals` | List the standing approvals of your tenant, newest first, revoked ones included. | `continuationToken`, `maxResults`, `skip` | Authenticated |
| `list_vessel_dependencies` | List one page of a vessel's outdated or vulnerable dependency rows from its last health evaluation (ecosystem, packageName, projectPath, currentVersion, latestVersion, drift, isVulnerable, severity, advisoryUrl), ordered by ecosystem, package name, then project path. | `vesselId`*, `continuationToken`, `maxResults`, `skip` | Authenticated |
| `list_vessel_reservations` | List one page of a vessel's soft directory reservations: active missions whose scoped files sit in a directory the black box marks as a conflict hotspot (threshold blackBox.hotspotReservationThreshold; 0 turns reservations off). | `vesselId`*, `continuationToken`, `maxResults`, `skip` | Authenticated |
| `list_voyage_progress` | Page through voyages with their mission counts (the voyages the status tool counts in ActiveVoyages). | `continuationToken`, `includeBlockers`, `maxResults`, `order`, `skip`, `status` | Authenticated |
| `mark_conversation_read` | Mark a conversation as read (clears its unread count). | `conversationId`* | Authenticated |
| `mission_status` | Get status of a specific mission. | `missionId`*, `includeWaits` | Authenticated |
| `move_conversations` | Put your conversations in a folder, change their order in it, or take them out of their folder. | `conversationIds`*, `folderId`*, `beforeConversationId` | Authenticated |
| `move_employee` | Move an employee, with everyone below it, under another manager. | `employeeId`*, `managerId`, `ownerUserId`, `reason` | Authenticated |
| `open_dependent_updates` | Open the updates of the repositories that use what a shipped release published: in dependency order, in batches, all counted on one lineage root. | `releaseId`*, `packages` | TenantAdmin |
| `open_runtime_login_terminal` | Open a terminal on the login's host desktop that runs its sign-in command, so the operator can finish the sign-in there, then call verify_runtime_login. | `loginId`*, `idempotencyKey` | TenantAdmin |
| `papercut_summary` | List friction that captains reported during missions, collapsed into groups of the same vessel, category, and problem. | `category`, `limit`, `minSeverity`, `scanLimit`, `sinceHours`, `ungrouped`, `vesselId` | Authenticated |
| `pause_standing_order` | Pause a standing order: it stops coming due, and a wake that runs finishes. | `standingOrderId`*, `reason` | Authenticated |
| `pin_blackbox` | Pin (pinned true, the default) or unpin (pinned false) a black box entry. | `entryId`, `missionId`, `pinned`, `voyageId` | Authenticated |
| `post_outward` | Post where outsiders read, on the vessel's GitHub repository: a comment on an issue or pull request, the notes of a release whose tag exists, or a reply in a discussion. | `kind`*, `target`*, `text`*, `vesselId`*, `idempotencyKey`, `releaseId` | TenantAdmin |
| `post_to_chat` | Write in a linked channel of Slack or Teams: report, ask or warn, when somebody there has to know. | `channel`*, `text`*, `idempotencyKey`, `mention`, `replyTo`, `to` | TenantAdmin |
| `preview_authority` | Say in plain words what an employee may do without asking and what it would ask for. | `arguments`, `drafts`, `employeeId`, `reach`, `startingPoint`, `tool` | Authenticated |
| `preview_captain_selection` | Read-only current-state comparison using the configured strategy and shared routing/eligibility. | `continuationToken`, `employee`, `maxResults`, `missionId`, `skip`, `target`, `tier`, `vesselId` | Authenticated |
| `preview_company_structure` | Say what reorganizing the built-in employees into the company structure (a CEO, VP Engineering with an Engineering Manager, VP Product) would change: each rename, new manager or employee, and move, and whether Needs You asked about it and how it was answered. |  | Authenticated |
| `preview_employee_priorities` | For each captain priority of an employee, or of an unsaved list: how many captains match, may do the work now, and are free. selectedIndex is the row dispatch would draw from. | `captainPriorities`, `duty`, `employee`, `priorityAvailability`, `priorityExhaustion`, `tenantId`, `tier`, `vesselId` | Authenticated |
| `preview_fit` | Check whether a draft plan fits before you submit or dispatch it. | `plan`*, `executive`, `vesselId` | Authenticated |
| `preview_freeze` | List the work a freeze would hold, and the running work that cancel would stop. | `scope`*, `scopeId`, `tenantId` | Authenticated |
| `preview_hire` | Show what hire_employee would do without doing it: the employee, the authority asked and what it is cut down to, each guard with its limit and count, and whether it would be hired, requested or refused. | `name`*, `authority`, `captainPriorities`, `defaultCaptainId`, `description`, `duties`, `instructions`, `parentEmployeeId`, `promptTemplateName`, `reason`, `templateId`, `title` | Authenticated |
| `preview_manifest` | Say what applying an organization manifest would do: each create, change, move, retire, template and grant with its line, and the setup checklist. | `manifest`*, `grantAuthority`, `only` | Authenticated |
| `preview_mission_overlap` | Before dispatching a mission, preview what it would overlap on a vessel: its likely files (scoped-files directive plus repository paths in the brief that exist in the vessel), the active missions whose files it shares, black box conflict hotspots and directories reserved by active missions, strongest first (at most 50), the mission dispatch would chain it after when the vessel has serializeOverlappingMissions (suggestedDependsOnMissionId), the brief lint findings, and whether the dispatch would reroute the work or warn (routingAdvice). | `vesselId`*, `dependsOnMissionId`, `description`, `duty`, `employee`, `excludeMissionId`, `mode`, `ownedPaths`, `pipeline`, `standalone`, `title`, `workspaceKind` | Authenticated |
| `preview_move` | Show what moving an employee would do: where it goes, how many move with it, the authority they would lose, and why it would be refused. | `employeeId`*, `managerId`, `ownerUserId`, `reason` | Authenticated |
| `preview_release` | Say what a release of a vessel would do, and start nothing: the proposed version and why, the changes, the files, packages, registries and commands, the secrets by name, and every condition that does not hold yet. | `vesselId`*, `employeeId` | Authenticated |
| `preview_retire` | Show what retiring an employee would do: who takes its direct reports, the work and inbox items it holds, and the authority that stops with it. | `employeeId`*, `reason`, `successorId` | Authenticated |
| `preview_retune` | Show what a retune would do: classes, diff, the origin the server derives, evidence found, locked fields, an earlier revision it brings back, its effect and refusals. | `employeeId`*, `additionalInstructions`, `confirmationMessageId`, `duties`, `evidence`, `fleetId`, `instructions`, `promptTemplateName`, `reason`, `routing`, `skillIds`, `trial`, `turnSettings`, `vesselId` | Authenticated |
| `preview_secret_grant` | Say what grant_secret would do, and change nothing: which open missions would receive the secret, why the others would not, and what protects the value. | `employeeId`*, `scopes`*, `secret`*, `delegable`, `deliveryMode`, `expiresUtc`, `fileName`, `harborId`, `sourceGrantId`, `toolServerId`, `variableName` | Authenticated |
| `preview_stage_resolution` | Say who would do each stage of a pipeline if it were dispatched now, and why: the employee assigned, the one the stage names, the nearest employee with the duty below the employee that dispatches, a shared employee with the duty, or the built-in one. | `pipeline`*, `description`, `dispatchingEmployee`, `duty`, `employeeId`, `mode`, `ownedPaths`, `pipelineIsDefault`, `title`, `workspaceKind` | Authenticated |
| `preview_vessel_scaffold` | What scaffold_vessel would do with the same arguments, without doing it: the host and the remote the repository would have, and the outcome (Registered, Scaffolding, Proposed or Refused) with the problems. | `account`*, `fleetId`*, `name`*, `defaultBranch`, `description`, `instructions`, `template`, `visibility` | Authenticated |
| `preview_workflow_profile` | Preview the workflow commands a vessel would run: resolves the profile as resolve_workflow_profile does and returns resolvedProfile, resolutionMode, availableCheckTypes, and commandPreviews. | `vesselId`*, `workflowProfileId` | Authenticated |
| `probe_registry` | Ask whether a package registry answers and takes its key. | `registryId`* | Authenticated |
| `probe_tool_server` | Ask a tool server for its tools and record its health: Healthy, Unhealthy, or NotProbed for a stdio server that runs only on Harbors. | `toolServerId`* | TenantAdmin |
| `process_merge_entry` | Process a single merge queue entry by ID: creates integration branch, runs tests, and lands if passing | `entryId`*, `idempotencyKey` | TenantAdmin |
| `process_merge_queue` | Process every queued entry of your tenant, on all its vessels: creates integration branches, runs tests, and lands passing batches. | `idempotencyKey` | TenantAdmin |
| `propose_version` | Propose the version of a release with a reason a person can judge by, while the version is open. | `reason`*, `releaseId`*, `version`* | Authenticated |
| `propose_withdrawal` | Ask a person to withdraw a published release, with the reason. | `reason`*, `releaseId`* | Authenticated |
| `publish_package` | For the Publish stage of a release at a brokered registry: Armada pushes the verified files of one publish intent itself, with a key you never see. | `intentId`* | Authenticated |
| `purge_blackbox` | Purge black box entries by filter (the list_blackbox_entries filters), oldest first, up to maxEntries (1-100000, default 10000). dryRun defaults to true and reports what would go (matched, a sample of ids, bytes) without deleting; pinned entries are skipped unless includePinned. | `captainId`, `createdAfter`, `createdBefore`, `dryRun`, `fingerprint`, `fleetId`, `includePinned`, `isCurrent`, `kind`, `maxEntries`, `missionId`, `path`, `phase`, `pinned`, `resilienceScope`, `resolution`, `state`, `step`, `subjectType`, `triage`, `vesselId`, `voyageId` | AdminOnly |
| `purge_dock` | Force purge a dock and its git worktree, even if a mission references it. | `dockId`* | TenantAdmin |
| `purge_merge_entries` | Permanently delete multiple terminal merge queue entries from the database by ID. | `entryIds`* | TenantAdmin |
| `purge_merge_entry` | Permanently delete a single terminal merge queue entry from the database by ID. | `entryId`* | TenantAdmin |
| `purge_merge_queue` | Permanently delete all terminal merge queue entries (Landed, Failed, Cancelled) from the database. | `status`, `vesselId` | TenantAdmin |
| `purge_mission` | Permanently delete a mission from the database. | `missionId`* | TenantAdmin |
| `purge_voyage` | Permanently delete a voyage and all its missions from the database. | `voyageId`* | TenantAdmin |
| `put_artifact` | Store a file that is not a commit, such as a report, a table or an image, and get its id. | `name`*, `attachTo`, `attachToId`, `contentBase64`, `idempotencyKey`, `mediaType`, `missionId`, `retentionDays`, `text` | Authenticated |
| `read_battery_pack_file` | Read battery pack text file. | `packId`*, `path`* | Authenticated |
| `read_blackbox_object` | Read a chunk of one black box object without flooding context: at most 64 KB per call (length 1 to 65536, default 65536) from offset (default 0). | `name`*, `entryId`, `length`, `missionId`, `offset`, `voyageId` | Authenticated |
| `read_blackbox_section` | Read one section of a black box record: Subject, Status, Site, Mechanism, Classification, Workspace (dirty paths, checkout), Conflict (conflicted files and the missions that landed them), Scope, Configuration (each setting and where it came from), Attempts, Evidence (the object index), Analysis (findings, triage, recovery paths, recommendations), Resilience (whether Armada could have healed it, the detection gap, code pointers, proposed Armada changes as mission briefs, the regression test), Handoff (the handoff and landing step timeline, the automatic recoveries Armada already tried, dock transitions, target movement), Related, Voyage, Redaction or Truncation. | `section`*, `entryId`, `missionId`, `voyageId` | Authenticated |
| `read_incoming` | Read your inbox: what no run has dealt with yet, urgent first, then oldest. | `continuationToken`, `employee`, `kind`, `maxResults`, `skip`, `state`, `urgency` | Authenticated |
| `reanalyze_blackbox` | Re-run enrichment and analysis of a black box entry with the current rules (rewrites record.json and the briefs). | `entryId`, `idempotencyKey`, `missionId`, `voyageId` | TenantAdmin |
| `reclassify_stage_outcomes` | Re-apply the enabled failure-cause rules to every stage outcome matching the filter (paging is ignored), so a new or edited rule takes effect on past attempts; outcomes classified by hand are left alone. | `captainId`, `causeSource`, `continuationToken`, `disposition`, `duty`, `employee`, `fromUtc`, `idempotencyKey`, `isEvaluation`, `maxResults`, `missionId`, `model`, `skip`, `suspectedCause`, `tenantId`, `toUtc`, `vesselId`, `voyageId` | TenantAdmin |
| `refresh_remote_agent_card` | Fetch a remote employee's Agent Card now. | `employeeId`* | Authenticated |
| `register_tool_server` | Register an MCP tool server for employees of this tenant. | `effectClass`*, `name`*, `transport`*, `allowedTools`, `arguments`, `command`, `description`, `environment`, `headers`, `hosts`, `idempotencyKey`, `url` | TenantAdmin |
| `release_captain` | Lift a captain's quarantine, returning it to the Idle pool so tier selection can hand it work again. | `captainId`*, `idempotencyKey` | TenantAdmin |
| `remove_peer` | Remove a peer: its credential stops working at once, and the tasks it sent stay in the audit trail. | `peerId`* | TenantAdmin |
| `remove_registry` | Remove a package registry from Armada. | `registryId`* | TenantAdmin |
| `remove_tool_server` | Remove a tool server and every grant of it. | `toolServerId`* | TenantAdmin |
| `reorder_objectives` | Apply one or more explicit backlog rank updates using objective-compatible tool naming. | `items`* | TenantAdmin |
| `repair_dock` | Repair a dock's git worktree to fix a corrupted or relocated registration. | `dockId`*, `idempotencyKey` | TenantAdmin |
| `request_authority` | Ask a person to let you do something from now on without asking each time. | `kind`*, `reason`*, `idempotencyKey`, `scopes` | Authenticated |
| `reset_prompt_template` | Reset a prompt template to its embedded resource default content. | `name`*, `idempotencyKey` | Authenticated |
| `resolve_blackbox` | Set a black box entry's resolution (Open, Resolved, Duplicate, WontFix or ArmadaFixed) with an optional note (up to 2000 characters) and link (for example the landed commit or a pull request, up to 1000). | `resolution`*, `entryId`, `link`, `missionId`, `note`, `voyageId` | Authenticated |
| `resolve_workflow_profile` | Resolve the workflow profile that applies to a vessel: an explicit workflowProfileId when given, otherwise the vessel's assigned profile, then vessel, fleet, and global precedence. | `vesselId`*, `workflowProfileId` | Authenticated |
| `restart_mission` | Restart a Failed, LandingFailed, or Cancelled mission, or a stage held over its time budget, resetting it to Pending for re-dispatch, or start a Pending mission as it is. | `missionId`*, `description`, `idempotencyKey`, `requestedCaptainId`, `stageBudgetMinutes`, `title` | TenantAdmin |
| `resume_standing_order` | Resume a paused standing order or activate a draft. | `standingOrderId`*, `reason` | Authenticated |
| `retire_employee` | Retire an employee. | `employeeId`*, `reason`, `successorId` | Authenticated |
| `retry_check_run` | Retry a previously completed structured check run using the same resolved scope and command context. | `checkRunId`*, `idempotencyKey` | TenantAdmin |
| `retry_landing` | Land the finished work of a mission that did not land: a landing that failed, or one that is held (LandingHeld) because the employee that asked for the work may not land it. | `missionId`*, `idempotencyKey` | TenantAdmin |
| `retune_employee` | Change the instructions, skills, duties, routing or turn settings of an employee below you. | `employeeId`*, `additionalInstructions`, `confirmationMessageId`, `duties`, `evidence`, `fleetId`, `idempotencyKey`, `instructions`, `promptTemplateName`, `reason`, `routing`, `skillIds`, `trial`, `turnSettings`, `vesselId` | Authenticated |
| `revert_manifest` | Undo a manifest apply, last step first: retire the employees it hired, roll back the definitions it changed, move employees back and revoke what it granted. | `applyId`*, `reason` | Authenticated |
| `revoke_authority` | Take an authority item away from an employee. | `employeeId`*, `itemId`* | Authenticated |
| `revoke_secret_grant` | Take a secret grant back. | `grantId`* | Authenticated |
| `revoke_tool_server_grant` | Take a tool server away from an employee. | `employeeId`*, `toolServerId`* | TenantAdmin |
| `rollback_deployment` | Run the configured rollback flow for an existing deployment. | `deploymentId`*, `idempotencyKey` | TenantAdmin |
| `rollback_employee` | Make the definition of an earlier revision active again, as a new revision. | `employeeId`*, `number`*, `evidence`, `idempotencyKey`, `reason` | Authenticated |
| `run_battery` | Run fixture battery packs against a captain. | `captainId`*, `packs`*, `captainOverrides`, `createFixtureVessel`, `idempotencyKey`, `pipeline`, `promptVariant`, `runCount`, `seed` | Authenticated |
| `run_blackbox_gc` | Run one black box garbage collection pass now (expiry, quotas, cascades, retried deletes, orphan sweep) and return its report; dryRun true lists the candidates without deleting. | `dryRun`, `idempotencyKey` | AdminOnly |
| `run_blackbox_recovery` | Run one recovery path recorded in a black box entry's analysis (pathId, for example bbx-land-001.stash-retry). | `pathId`*, `acknowledgeDataLoss`, `confirmToken`, `dryRun`, `entryId`, `idempotencyKey`, `missionId`, `voyageId` | Authenticated |
| `run_check` | Start a structured check run for a vessel using the resolved workflow profile or an explicit command override. | `type`*, `vesselId`*, `branchName`, `commandOverride`, `commitHash`, `environmentName`, `idempotencyKey`, `label`, `missionId`, `voyageId`, `workflowProfileId` | TenantAdmin |
| `run_conversation_action` | Run one of Armada's tools as yourself and record it in a conversation, with the work it starts. toolName is the tool and arguments are its arguments. | `conversationId`*, `toolName`*, `arguments`, `idempotencyKey` | Authenticated |
| `run_fleet_action` | Start a fleet action run over vessels. | `actionId`, `applicabilityCommand`, `applicabilityCommandWindows`, `approvalOptions`, `commandText`, `commandWindows`, `concurrency`, `fromRunId`, `fromTargetStatuses`, `idempotencyKey`, `inputValues`, `inputs`, `kind`, `missionMode`, `name`, `outputParser`, `pipelineId`, `promptTemplate`, `requiredTools`, `requiresCleanWorkingTree`, `requiresNetwork`, `scanSourceActionKey`, `timeoutSeconds`, `vesselIds` | TenantAdmin |
| `run_reviewer_battery` | Measure whether the reviewers catch defects: queue one battery run for each verifying employee on each captain it uses. | `captainIds`, `createFixtureVessel`, `employees`, `idempotencyKey`, `packs`, `preview`, `runCount` | Authenticated |
| `scaffold_vessel` | Start a new project: create a repository and register it as a vessel. | `account`*, `fleetId`*, `name`*, `defaultBranch`, `description`, `idempotencyKey`, `instructions`, `template`, `visibility` | TenantAdmin |
| `schedule_wake` | Be woken once, 1 minute to 30 days from now. | `note`*, `afterMinutes`, `atUtc`, `employeeId`, `forPerson`, `idempotencyKey` | Authenticated |
| `search_blackbox` | Full-text search over the reason, summary and notes of the black box entries visible to the caller (query 1 to 200 characters), with the same filters and paging as list_blackbox_entries. | `query`*, `captainId`, `continuationToken`, `createdAfter`, `createdBefore`, `fingerprint`, `fleetId`, `isCurrent`, `kind`, `maxResults`, `missionId`, `order`, `path`, `phase`, `pinned`, `resilienceScope`, `resolution`, `skip`, `state`, `step`, `subjectType`, `triage`, `vesselId`, `voyageId` | Authenticated |
| `search_memory` | Search durable memories, most salient and newest first. | `continuationToken`, `employee`, `maxResults`, `memoryScope`, `pinned`, `search`, `skip`, `topic`, `type`, `vesselId` | Authenticated |
| `send_conversation_message` | Send a message in a conversation; its captain answers in the background. | `content`*, `conversationId`*, `idempotencyKey`, `showThinking`, `waitSeconds` | Authenticated |
| `send_message` | Send a message to other employees, or answer a thread. | `body`*, `idempotencyKey`, `messageThreadId`, `subject`, `to`, `urgency` | Authenticated |
| `set_captain_cli_permission_policy` | Set or clear a captain's CLI tool permission policy (Refuse, ApproveInArmada, or Bypass; omit policy to inherit). | `captainId`*, `policy` | TenantAdmin |
| `set_employee_cli_permission_policy` | Set or clear an employee's CLI tool permission policy (Refuse, ApproveInArmada, or Bypass; omit policy to inherit the captain's, then the server default). | `employeeId`*, `policy` | TenantAdmin |
| `set_employee_envelope` | Set the largest task an employee below you does reliably, for a duty and tier or a captain target. | `employeeId`*, `acceptMeasured`, `capabilities`, `captainTarget`, `duty`, `maxContextTokens`, `maxFiles`, `maxSteps`, `reason`, `tier` | Authenticated |
| `set_employee_exposure` | Lower who outside the tree may reach an employee over A2A: Public to Tenant or None, Tenant to None. | `employeeId`*, `exposure`* | Authenticated |
| `set_harbor_enabled` | [Experimental] Enable or disable a Harbor for routing. (experimental) | `enabled`*, `harborId`* | Authenticated |
| `set_slice_target` | Change the employee, captain or tier of one slice of a plan that waits to be dispatched, and read the plan's fit with the change. | `planId`*, `sliceNumber`*, `captainTarget`, `employee`, `reason`, `tier` | TenantAdmin |
| `set_vessel_health_override` | Set (or with remove=true, remove) a manual status override for one vessel health criterion, or for Overall. | `criterion`*, `vesselId`*, `note`, `remove`, `status` | TenantAdmin |
| `snooze_inbox_item` | Hide an item of your inbox for a while. | `itemId`*, `minutes` | Authenticated |
| `start_release_workflow` | Publish a release through a workflow of its repository, where the vessel says a workflow publishes: starts the workflow, or pushes the tag that starts it, for exactly the version and commit a person approved. | `releaseId`*, `vesselId`* | TenantAdmin |
| `start_runbook_execution` | Start a guided runbook execution with optional parameter overrides and deployment or incident context. | `runbookId`*, `checkType`, `deploymentId`, `environmentId`, `environmentName`, `idempotencyKey`, `incidentId`, `notes`, `parameterValues`, `title`, `workflowProfileId` | TenantAdmin |
| `start_trial` | Try a draft revision of an employee: a trial on a share of its real missions, or a shadow run that replays its finished missions read only. | `employeeId`*, `revisionNumber`*, `idempotencyKey`, `options`, `reason` | Authenticated |
| `status` | Get aggregate status of active work in Armada: captain counts by state, mission counts by status, active voyage counts (ActiveVoyages, InProgressVoyages, OpenVoyages), and the 10 most recent events. |  | Authenticated |
| `stop_captain` | Stop a specific captain agent, killing its process and recalling it to idle state | `captainId`*, `idempotencyKey` | TenantAdmin |
| `stop_harbor_job` | [Experimental] Ask a connected Harbor to stop one job by ID (from list_harbor_jobs), for an agent no mission or captain still points at. (experimental) | `harborId`*, `jobId`*, `idempotencyKey` | TenantAdmin |
| `stop_server` | Initiate a graceful shutdown of the Admiral server |  | AdminOnly |
| `stop_trial` | Stop a trial or shadow run early. | `trialId`*, `reason` | Authenticated |
| `suggest_pipeline` | Rank pipelines for a piece of work by how their earlier voyages did on similar work. | `description`, `limit`, `title` | Authenticated |
| `summarize_conversation` | Ask the conversation's captain to summarize the conversation so far (runs as a turn in the background). | `conversationId`*, `idempotencyKey` | Authenticated |
| `test_notification_endpoint` | Send one signed test event to a notification endpoint now, and log it. | `endpointId`*, `idempotencyKey` | TenantAdmin |
| `test_trigger` | Test a trigger with a sample payload: what it would start, for which employee, with which authority, and the objective an intake rule would write. | `triggerId`*, `eventName`, `fire`, `idempotencyKey`, `payload` | Authenticated |
| `token_usage_summary` | Summarize model token usage over a time window: time buckets with a per-model breakdown, a whole-window per-model aggregate ordered most-used first, and grand totals (input, output, cached, total). | `bucketMinutes`, `captainId`, `fromUtc`, `harborId`, `model`, `modelLimit`, `runtime`, `sinceHours`, `source`, `sourceId`, `toUtc`, `vesselId` | Authenticated |
| `transition_mission_status` | Transition a mission to a new status with validation (the same rules as PUT /api/v1/missions/{id}/status). | `missionId`*, `status`*, `targetBranch` | TenantAdmin |
| `unfreeze` | Release a freeze, so that the work it holds starts again. | `freezeId`*, `action`, `limit`, `reason` | Authenticated |
| `unstick_dock` | Unstick a wedged dock: release any captain still holding it back to Idle and reclaim its worktree so it stops pinning capacity. | `dockId`*, `idempotencyKey` | TenantAdmin |
| `update_agent_card` | Write over the Agent Card of an employee below you (a person: one they may edit). | `employeeId`*, `defaultInputModes`, `defaultOutputModes`, `description`, `documentationUrl`, `iconUrl`, `providerOrganization`, `providerUrl`, `skills` | Authenticated |
| `update_battery_pack_manifest` | Update battery pack manifest. | `manifestJson`*, `packId`* | AdminOnly |
| `update_captain` | Update a captain: its name, runtime, model or endpoint, runtime login, system instructions, reasoning effort, tier, allowed duties, Mux options, concurrency, time limits, and whether it takes new work. | `captainId`*, `active`, `allowedDuties`, `firstResponseTimeoutMs`, `loginId`, `maxConcurrency`, `model`, `modelEndpointId`, `muxAdapterType`, `muxApprovalPolicy`, `muxBaseUrl`, `muxEndpoint`, `muxMaxTokens`, `muxSystemPromptPath`, `muxTemperature`, `name`, `overrunAction`, `reasoningEffort`, `runtime`, `stageBudgetMinutes`, `systemInstructions`, `tier` | TenantAdmin |
| `update_cli_permission_rule` | Update a CLI permission rule's pattern, action, and description (admins of the rule's tenant). | `action`*, `pattern`*, `ruleId`*, `description` | TenantAdmin |
| `update_conversation` | Rename, pin or unpin, archive or unarchive one of your conversations, share it with its office or stop sharing it, change its captain (or clearCaptain), vessel, objective or command policy, or change where its turns run. | `conversationId`*, `archived`, `captainId`, `clearCaptain`, `cliPermissionPolicy`, `harborId`, `objectiveId`, `pinned`, `shared`, `title`, `vesselId`, `workingDirectory` | Authenticated |
| `update_conversation_folder` | Rename one of your conversation folders, collapse or expand it, or move it with everything in it. | `folderId`*, `beforeFolderId`, `collapsed`, `name`, `parentFolderId` | Authenticated |
| `update_employee` | Change an employee. | `employeeId`*, `captainPriorities`, `defaultCaptainId`, `description`, `duties`, `evidence`, `firstResponseTimeoutMs`, `ladder`, `name`, `overrunAction`, `ownerUserId`, `parentEmployeeId`, `priorityAvailability`, `priorityExhaustion`, `promptTemplateName`, `reason`, `scope`, `selectionStrategy`, `shared`, `stageBudgetMinutes`, `title`, `turnSettings` | Authenticated |
| `update_failure_cause_rule` | Update a failure-cause rule; omitted fields keep their stored values and match, when given, replaces the whole match. | `ruleId`*, `cause`, `description`, `enabled`, `match`, `name`, `priority` | Authenticated |
| `update_fleet` | Update an existing fleet | `fleetId`*, `defaultPipelineId`, `description`, `name` | TenantAdmin |
| `update_fleet_action` | Update a fleet action. | `actionId`*, `applicabilityCommand`, `applicabilityCommandWindows`, `commandText`, `commandWindows`, `defaultConcurrency`, `description`, `duty`, `employee`, `inputs`, `kind`, `missionMode`, `name`, `outputParser`, `pipelineId`, `promptTemplate`, `requiredTools`, `requiresCleanWorkingTree`, `requiresNetwork`, `scanSourceActionKey`, `timeoutSeconds` | TenantAdmin |
| `update_harbor` | [Experimental] Update a Harbor's operator-editable fields (name, capacity, enabled). (experimental) | `harborId`*, `enabled`, `maxConcurrentJobs`, `name` | Authenticated |
| `update_memory` | Update an existing memory by id. | `memoryId`*, `content`, `expectedVersion`, `fromUntrusted`, `key`, `pinned`, `salience`, `scope`, `sourceDetail`, `summary`, `tags`, `topic`, `type`, `vesselId` | Authenticated |
| `update_mission` | Update an existing mission's title, description, priority, vessel, voyage, branch, PR URL, employee, duty, mode, or build eligibility envelope. | `missionId`*, `branchName`, `description`, `duty`, `employee`, `mode`, `parentMissionId`, `prUrl`, `priority`, `title`, `vesselId`, `voyageId`, `workerEnvelope` | TenantAdmin |
| `update_model_alert_thresholds` | Replace the model alert thresholds (defaults and per-employee overrides) in the server settings; the next evaluation pass uses them. | `defaults`, `overrides` | Authenticated |
| `update_model_endpoint` | Update a managed model endpoint. | `endpointId`*, `apiKey`, `authHeaderName`, `authQueryParameter`, `authType`, `authUsername`, `baseUrl`, `dimensionality`, `enabled`, `headers`, `inferenceOptions`, `kind`, `model`, `name`, `provider`, `timeoutMs` | Authenticated |
| `update_model_profile` | Update the mutable parts of a model profile, as PUT /api/v1/model-profiles/{id}: capabilities, rendering (template Current, Lean or Compact), recovery policy overrides, per-profile timeouts, the administrator's tier, and notes. | `id`*, `capabilities`, `notes`, `recovery`, `rendering`, `tiering`, `timeouts` | TenantAdmin |
| `update_notification_endpoint` | Change a notification endpoint; a field left out is kept. rotateSecret makes a new signing secret, returned once. | `endpointId`*, `active`, `cooldownSeconds`, `credentialSecret`, `events`, `minSeverity`, `name`, `rotateSecret`, `url` | TenantAdmin |
| `update_objective` | Update one objective/backlog entry, including prioritization, category, linked entities, and refinement metadata. | `objectiveId`*, `acceptanceCriteria`, `backlogState`, `blockedByObjectiveIds`, `category`, `checkRunIds`, `conversationIds`, `deploymentIds`, `description`, `dueUtc`, `effort`, `evidenceLinks`, `fleetIds`, `incidentIds`, `kind`, `missionIds`, `nonGoals`, `owner`, `parentObjectiveId`, `priority`, `rank`, `refinementSummary`, `releaseIds`, `rolloutConstraints`, `status`, `suggestedPipelineId`, `tags`, `targetVersion`, `title`, `vesselIds`, `voyageIds` | TenantAdmin |
| `update_pipeline` | Update an existing pipeline's properties and stages | `name`*, `description`, `judgeStrength`, `maxArchitectSlices`, `maxParallelSlices`, `stages` | Authenticated |
| `update_playbook` | Update an existing playbook. | `id`*, `active`, `content`, `description`, `fileName` | TenantAdmin |
| `update_prompt_template` | Update a prompt template's content and description. | `content`*, `name`*, `description` | Authenticated |
| `update_registry` | Change a package registry. | `registryId`*, `brokered`, `enabled`, `keyExpiresUtc`, `keyIssuedUtc`, `keyPageUrl`, `keyReach`, `kind`, `name`, `packages`, `publishUrl`, `secretId`, `url` | TenantAdmin |
| `update_runtime_login` | Update a runtime login. | `loginId`*, `active`, `apiKey`, `configDirectory`, `harborId`, `maxConcurrentMissions`, `mode`, `name`, `notes`, `runtime` | TenantAdmin |
| `update_skill` | Change a skill. | `skillId`*, `active`, `category`, `content`, `description`, `employeeId`, `name`, `reach` | Authenticated |
| `update_standing_order` | Change a standing order. | `standingOrderId`*, `action`, `catchUp`, `cronExpression`, `employeeId`, `escalateTo`, `healthy`, `instructions`, `maxIntervalMinutes`, `mayDo`, `minIntervalMinutes`, `objective`, `pipeline`, `reason`, `schedule`, `state`, `timeZone`, `title`, `vesselId`, `workDuty`, `workEmployee` | Authenticated |
| `update_tool_server` | Change a tool server; a field left out is kept. | `toolServerId`*, `allowedTools`, `arguments`, `command`, `description`, `effectClass`, `environment`, `headers`, `hosts`, `name`, `transport`, `url` | TenantAdmin |
| `update_trigger` | Change a trigger; a field left out is kept. | `triggerId`*, `authorityKinds`, `chatLinkId`, `chatSender`, `employee`, `enabled`, `eventTypes`, `filter`, `intakeAction`, `kind`, `labelMappings`, `name`, `pipeline`, `ratePerMinute`, `rotateSecret`, `standingOrderId`, `targetKind`, `vesselId`, `workDuty`, `workEmployee` | Authenticated |
| `update_usage_selection_settings` | Replace the complete server-wide captain-selection policy live. | `settings`*, `expectedRevision` | AdminOnly |
| `update_vessel` | Update an existing vessel's properties | `vesselId`*, `auditCommand`, `autoLandEnabled`, `autoLandMaxFiles`, `autoLandMaxLines`, `autoLandPathAllowGlobs`, `autoLandPathDenyGlobs`, `defaultBranch`, `defaultPipelineId`, `definitionOfDoneBuildCommand`, `definitionOfDoneEnabled`, `definitionOfDoneTestCommand`, `definitionOfDoneTimeoutSeconds`, `enableModelContext`, `gitHubTokenOverride`, `landingMode`, `lintCommand`, `maxParallelMissionsPerVoyage`, `maxParallelVoyages`, `modelContext`, `name`, `projectContext`, `repoUrl`, `serializeOverlappingMissions`, `styleGuide`, `testCommand`, `workerEnvelope`, `workingDirectory` | TenantAdmin |
| `update_vessel_context` | Update a vessel's project context and style guide without modifying other properties | `vesselId`*, `modelContext`, `projectContext`, `styleGuide` | TenantAdmin |
| `update_workflow_profile` | Update a workflow profile. | `id`*, `abbreviatedUnitTestCommand`, `active`, `buildCommand`, `changelogGenerationCommand`, `deploymentVerificationCommand`, `description`, `e2eTestCommand`, `environments`, `expectedArtifacts`, `fleetId`, `integrationTestCommand`, `isDefault`, `languageHints`, `lintCommand`, `migrationCommand`, `name`, `ownershipScope`, `packageCommand`, `performanceCommand`, `publishArtifactCommand`, `releaseVersioningCommand`, `requiredInputs`, `rollbackVerificationCommand`, `scope`, `securityScanCommand`, `unitTestCommand`, `vesselId` | TenantAdmin |
| `usage_status` | Read sanitized account usage. | `accountKey`, `captainId`, `continuationToken`, `from`, `harborId`, `hostId`, `maxResults`, `provider`, `runtime`, `skip`, `tenantId`, `to` | Authenticated |
| `validate_battery_pack` | Validate battery pack without writing. | `packId`* | Authenticated |
| `validate_model_endpoint` | Validate a model endpoint by issuing a real request (an embedding for embedding endpoints, a short completion for inference endpoints) and update its health status. | `endpointId`*, `idempotencyKey` | Authenticated |
| `validate_workflow_profile` | Validate a workflow-profile definition without saving it. | `name`*, `abbreviatedUnitTestCommand`, `active`, `buildCommand`, `changelogGenerationCommand`, `deploymentVerificationCommand`, `description`, `e2eTestCommand`, `environments`, `expectedArtifacts`, `fleetId`, `integrationTestCommand`, `isDefault`, `languageHints`, `lintCommand`, `migrationCommand`, `ownershipScope`, `packageCommand`, `performanceCommand`, `publishArtifactCommand`, `releaseVersioningCommand`, `requiredInputs`, `rollbackVerificationCommand`, `scope`, `securityScanCommand`, `unitTestCommand`, `vesselId` | TenantAdmin |
| `verify_deployment` | Run post-deploy verification for an existing deployment. | `deploymentId`*, `idempotencyKey` | TenantAdmin |
| `verify_finding` | Check the answer to a finding you raised: Verified when you agree, which closes it, or Reopened with evidence when you do not. | `findingId`*, `result`*, `evidence`, `idempotencyKey` | Authenticated |
| `verify_runtime_login` | Probe a runtime login on its host now and record the observed status, account and expiry. | `loginId`*, `idempotencyKey` | TenantAdmin |
| `vessel_concurrency` | Get a vessel's concurrency: voyage slots in use against MaxParallelVoyages, the voyages holding them (running and Pending counts), Pending missions waiting on a recorded gate (longest first, at most 100; WaitingCount is the total) and slot wait p50/p95/max over 24 hours and 7 days. | `vesselId`* | Authenticated |
| `vessel_health` | Get one vessel's health: the row with effective (override-aware) statuses, raw findings (criterion, status, detailCode, valueA, valueB), manual overrides, and dependencyCount. | `vesselId`* | Authenticated |
| `voyage_status` | Get a voyage with its mission counts (TotalMissions, MissionCountsByStatus) and LastBlackBoxEntryId (its current black box entry, read it with get_blackbox). | `voyageId`*, `includeBlockers`, `summary` | Authenticated |
| `voyage_tree` | Get a voyage's missions arranged as logical missions. | `voyageId`* | Authenticated |
| `wake_standing_order` | Wake a standing order now. | `standingOrderId`*, `idempotencyKey`, `reason` | Authenticated |
| `whoami` | Say who you are in Armada: your definition as an employee, your place in the organization (your managers and direct reports, each with how to reach it), your skills, what you may do without asking with its limits, and the work this run belongs to. |  | Authenticated |
| `write_battery_pack_file` | Write battery pack text file. | `content`*, `packId`*, `path`* | AdminOnly |

<!-- END GENERATED: tools -->

---

## Data Types

### Models

#### ArmadaStatus

| Field | Type | Description |
|---|---|---|
| `TotalCaptains` | int | Total registered captains |
| `IdleCaptains` | int | Captains in Idle state |
| `WorkingCaptains` | int | Captains in Working state |
| `StalledCaptains` | int | Captains in Stalled state |
| `ActiveVoyages` | int | Number of active (Open or InProgress) voyages; page them with `list_voyage_progress` |
| `InProgressVoyages` | int | InProgress voyages |
| `OpenVoyages` | int | Open voyages |
| `MissionsByStatus` | object | Map of status string to count (e.g., `{"Pending": 3}`) |
| `RecentEvents` | array | The 10 most recent [ArmadaEvent](#armadaevent) objects, newest first |
| `RemoteTunnel` | [RemoteTunnelStatus](#remotetunnelstatus) | Current outbound remote tunnel status |
| `TimestampUtc` | string | ISO 8601 UTC timestamp |
| `MemoryPressureDeferrals` | long | Cumulative number of dispatch attempts deferred because the host was under memory pressure (the resource-pressure admission gate declined to launch a captain). |
| `HostedMode` | bool | Whether unrelated tenants share this Admiral |

#### RemoteTunnelStatus

| Field | Type | Description |
|---|---|---|
| `Enabled` | bool | Whether the remote tunnel feature is enabled |
| `State` | string | Tunnel state (`Disabled`, `Disconnected`, `Connecting`, `Connected`, `Error`, `Stopping`) |
| `TunnelUrl` | string \| null | Configured or normalized websocket endpoint |
| `InstanceId` | string \| null | Stable instance identifier advertised during handshake |
| `LastConnectAttemptUtc` | string \| null | Last connection attempt timestamp |
| `ConnectedUtc` | string \| null | Last successful connection timestamp |
| `LastHeartbeatUtc` | string \| null | Last heartbeat or inbound tunnel activity timestamp |
| `LastDisconnectUtc` | string \| null | Last disconnect timestamp |
| `LastError` | string \| null | Last recorded error |
| `ReconnectAttempts` | int | Consecutive reconnect attempts since the last successful connection |
| `LatencyMs` | int \| null | Last successful ping/pong latency in milliseconds |
| `CapabilityManifest` | object | Current handshake capability manifest |
| `LastErrorCode` | string \| null | Machine-readable code for `LastError`: a `RemoteTunnelErrorCodes` value for errors the Admiral detects, or the proxy's envelope ErrorCode (for example invalid_handshake). Null when there is no error. |

#### VoyageProgress

| Field | Type | Description |
|---|---|---|
| `Voyage` | object | [Voyage](#voyage) object |
| `TotalMissions` | int | Total missions in this voyage |
| `CompletedMissions` | int | Missions with status Complete |
| `FailedMissions` | int | Missions with status Failed |
| `InProgressMissions` | int | Missions currently in progress |
| `MissionCountsByStatus` | object | Count per mission status (only statuses with missions) |
| `VesselId` | string | Vessel of the earliest mission, or null |
| `VesselCount` | int | Distinct vessels the missions target |
| `Blockers` | object \| null | Why the voyage is not finished, only when the caller asked for it |

#### EnumerationResult

Paginated result wrapper returned by `enumerate`.

| Field | Type | Description |
|---|---|---|
| `Success` | bool | Whether the query succeeded |
| `MaxResults` | int | Most records in the page |
| `Skip` | int | Records to pass over from the start (default 0) |
| `ContinuationToken` | string | Token of the last result, to read the next page; not with `Skip` |
| `TotalRecords` | long | Total matching records |
| `Objects` | array | Array of entity objects for this page |
| `TotalMs` | double | Query execution time in milliseconds |

#### Fleet

| Field | Type | Description |
|---|---|---|
| `Id` | string | Fleet ID (prefix `flt_`) |
| `Name` | string | Fleet display name |
| `Description` | string \| null | Fleet description |
| `Active` | bool | Whether the fleet is active |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier. |
| `DefaultPipelineId` | string \| null | Default pipeline to use for dispatches to this fleet. Vessel setting overrides fleet setting. Null uses WorkerOnly pipeline. |

#### Vessel

| Field | Type | Description |
|---|---|---|
| `Id` | string | Vessel ID (prefix `vsl_`) |
| `FleetId` | string \| null | Parent fleet ID |
| `Name` | string | Display name |
| `RepoUrl` | string \| null | Git repository URL |
| `LocalPath` | string \| null | Bare repository clone path |
| `WorkingDirectory` | string \| null | User checkout path for merge operations |
| `DefaultBranch` | string | Default branch name (default: `"main"`) |
| `ProjectContext` | string \| null | Project context describing architecture, key files, and dependencies |
| `StyleGuide` | string \| null | Style guide describing naming conventions, patterns, and library preferences |
| `HasGitHubTokenOverride` | bool | Indicates whether a per-vessel GitHub token override is stored. MCP never returns the raw token value. |
| `LandingMode` | string \| null | [LandingModeEnum](#landingmodeenum) - per-vessel landing policy override |
| `BranchCleanupPolicy` | string \| null | [BranchCleanupPolicyEnum](#branchcleanuppolicyenum) - per-vessel branch cleanup override |
| `Active` | bool | Whether the vessel is active |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier. |
| `PreferredHarborId` | string \| null | Optional preferred Harbor (host runner) identifier for this vessel's missions. Honored by the router when the Harbor is otherwise eligible; null lets the router choose. |
| `RequiredCapabilities` | string \| null | Optional comma-separated list of capabilities a Harbor must advertise to run this vessel's missions (for example "claude,gh"). Null or empty imposes no capability requirement. |
| `gitHubTokenOverride` | string \| null | Write-only JSON input for the GitHub token override. This allows create and update requests to supply the token without Armada ever returning it. |
| `EnableModelContext` | bool | Whether model context accumulation is enabled for this vessel. When true, captains are instructed to update the model context with key information discovered during missions. |
| `ModelContext` | string \| null | Agent-accumulated context about this repository. Contains key information discovered by AI agents during missions, such as architectural insights, testing patterns, build quirks, and other knowledge useful for future missions. Updated by agents via update_vessel_context when EnableModelContext is true. |
| `RequirePassingChecksToLand` | bool | Whether successful landing requires at least one passing structured check for the current branch or mission context. |
| `ProtectedBranchPatterns` | array | Optional protected-branch glob or exact-match patterns. |
| `SecretScanEnabled` | bool | Whether the pre-land dock-boundary scanner runs built-in secret detection for this vessel. |
| `ProtectedPathPatterns` | array | Protected file-path globs the pre-land scanner blocks a mission from touching (e.g. ".github/**"). |
| `PrivateIdentifierDenylist` | array | Private identifiers (company/domain strings) the pre-land scanner blocks from leaking into added diff lines for public repos. |
| `AutoLandEnabled` | bool | Whether the auto-land predicate gates unattended landing on this vessel. When false, a passing mission lands per the usual review/landing-mode rules; when true, a mission must also satisfy the file/line/path rules below to land without review, and one that does not waits in `Review` for an approve or deny. A mission that changed no file is never held. |
| `AutoLandMaxFiles` | int | Maximum number of changed files that may auto-land unattended; 0 means no file-count limit. Clamped to non-negative. |
| `AutoLandMaxLines` | int | Maximum number of changed lines (added + removed) that may auto-land unattended; 0 means no line-count limit. Clamped to non-negative. |
| `AutoLandPathAllowGlobs` | array | Glob patterns a changed path must match to be auto-landable. When non-empty, a mission touching any path outside this allow-list holds for review. |
| `AutoLandPathDenyGlobs` | array | Glob patterns that force a hold: a mission touching any matching path never auto-lands. |
| `DefinitionOfDoneEnabled` | bool | Whether the in-dock Definition-of-Done gate runs before a mission is accepted. When true, the build and unit-test commands below run inside the mission's own checkout before landing; a failure blocks acceptance with a classified reason (Compile/TestFail/Timeout/Infra). When false, no gate runs and acceptance follows the usual rules. |
| `DefinitionOfDoneBuildCommand` | string \| null | Shell command that builds the project inside the mission's checkout (e.g. "dotnet build"). A non-zero exit classifies as Compile. Null or empty skips the build phase. |
| `DefinitionOfDoneTestCommand` | string \| null | Shell command that runs unit tests inside the mission's checkout (e.g. "dotnet test"). A non-zero exit classifies as TestFail. Null or empty skips the test phase. |
| `DefinitionOfDoneTimeoutSeconds` | int | Per-phase timeout, in seconds, for each Definition-of-Done command. Exceeding it classifies as Timeout. Clamped to [30, 7200]; defaults to `DefaultDefinitionOfDoneTimeoutSeconds`. |
| `ReleaseBranchPrefix` | string | Prefix used to classify release branches. |
| `HotfixBranchPrefix` | string | Prefix used to classify hotfix branches. |
| `RequirePullRequestForProtectedBranches` | bool | Whether work lands on protected branches only through a pull request or the merge queue. |
| `RequireMergeQueueForReleaseBranches` | bool | Whether work of a release branch lands only through the merge queue. |
| `WorkerEnvelope` | object \| null | Default eligibility envelope of Build missions (`maxFiles`, `maxSteps`, `minServedContextTokens`, `requiredTools`); null means no envelope and routing is unchanged. Returned by `get_vessel`. |
| `DefaultPipelineId` | string \| null | Default pipeline to use for dispatches to this vessel. Vessel setting overrides fleet setting. Null uses WorkerOnly pipeline. |
| `MaxParallelVoyages` | int | Most admitted voyage groups on the vessel; 0 is unlimited |
| `MaxParallelMissionsPerVoyage` | int | Most running missions of one voyage; 0 is unlimited |
| `TestCommand`, `LintCommand`, `AuditCommand` | string \| null | Command for the Test, Lint and Audit intents. It wins over a script in the repository and the ecosystem default |
| `BlackBoxRetentionDays` | int \| null | Days black box entries of the vessel are kept (0 is forever, at most 3650); null uses the server setting |
| `SerializeOverlappingMissions` | bool | Whether a dispatched mission is chained after an active one whose files it overlaps (default true) |
| `ReleasePublisher` | string | Who publishes the releases of the vessel: the agent with a granted key, or a workflow of the repository |
| `ReleaseWorkflow` | string \| null | File name of the workflow that publishes, such as `release.yml` |

#### Voyage

| Field | Type | Description |
|---|---|---|
| `Id` | string | Voyage ID (prefix `vyg_`) |
| `Title` | string | Voyage title |
| `Description` | string \| null | Voyage description |
| `Status` | string | [VoyageStatusEnum](#voyagestatusenum) value |
| `SelectedPlaybooks` | array\<[SelectedPlaybook](#selectedplaybook)\> | Ordered playbook selections recorded on the voyage |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `CompletedUtc` | string \| null | ISO 8601 completion timestamp |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `AutoMergePullRequests` | bool \| null | Override the global auto-merge setting for pull requests opened by the `PullRequest` landing mode |
| `LandingMode` | string \| null | [LandingModeEnum](#landingmodeenum) - per-voyage landing policy override |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier. |
| `SourceConversationId` | string \| null | Conversation this voyage was dispatched from (2.0.0 renamed `SourcePlanningSessionId`). |
| `SourceMessageId` | string \| null | Conversation message the dispatch was created from (2.0.0 renamed `SourcePlanningMessageId`). |
| `LineageId` | string \| null | Lineage of the voyage (`lin_`); null for one created before 2.0.0 |
| `RequestedByEmployeeId` | string \| null | Employee whose run asked for the voyage (`emp_`); null when a person or Armada did |
| `Hop`, `LineageDepth` | int | Hand-offs, and runs of employees, between what started the lineage and this voyage; 0 when a person asked for it |
| `AllowedCaptainSetId` | string \| null | Set of the only captains that may take its missions; null is no limit |
| `LandingHeld` | bool | True when its missions do not land by themselves |
| `PipelineId` | string \| null | Pipeline the voyage ran |
| `CaptainAssignments` | array | Captain assignments per employee chosen at dispatch |
| `ApprovalOptions` | object \| null | Tool permission and mission review choices of this run |
| `IsEvaluation` | bool | True for evaluation work |
| `JudgeStrength` | string \| null | Judge strength rule copied from the pipeline when the voyage was created |
| `MaxArchitectSlices`, `MaxParallelSlices` | int \| null | Slice limits copied from the pipeline when the voyage was created |
| `LastBlackBoxEntryId` | string \| null | Current [black box](#black-box) entry (`bbx_`) |
| `OverlapWarnings`, `BriefLintWarnings` | array \| null | What dispatch warned about, at most 50 each. In the dispatch response only |
| `RoutingAdvice` | array \| null | Whether the work went to another employee than the default, or who suits it better. In the dispatch response only. See [DUTIES.md](DUTIES.md#dispatch-routing) |

#### Mission

| Field | Type | Description |
|---|---|---|
| `Id` | string | Mission ID (prefix `msn_`) |
| `VoyageId` | string \| null | Parent voyage ID |
| `VesselId` | string \| null | Target vessel ID |
| `CaptainId` | string \| null | Assigned captain ID |
| `Title` | string | Mission title |
| `Description` | string \| null | Mission description |
| `Status` | string | [MissionStatusEnum](#missionstatusenum) value |
| `Priority` | int | Priority (lower = higher priority, default 100) |
| `SelectedPlaybooks` | array\<[SelectedPlaybook](#selectedplaybook)\> | Ordered playbook selections requested for the mission |
| `PlaybookSnapshots` | array\<[MissionPlaybookSnapshot](#missionplaybooksnapshot)\> | Immutable playbook materialization used for execution |
| `ParentMissionId` | string \| null | Parent mission ID for sub-tasks |
| `RescueOfMissionId` | string \| null | Server-owned original failed mission addressed by a rescue; cleared when the original is purged |
| `TierUpCount` | int | Times the mission was tiered up to a stronger captain; routing reads this, never the description |
| `TieredUpFromCaptainId` | string \| null | Captain that held the mission when it was last tiered up |
| `TieredUpFromModel` | string \| null | Model that held the mission when it was last tiered up |
| `FanOutCompletedUtc` | datetime \| null | When a plan's fan-out finished writing every slice and dependency |
| `ArchitectSourceMissionId` | string \| null | Plan mission whose plan created this slice |
| `ArchitectPlanIndex` | int \| null | Zero-based index of this slice in its plan |
| `LaunchIntentUtc` | datetime \| null | When the Admiral recorded its intent to launch the captain; null when no launch is in flight |
| `LaunchJobId` | string \| null | Identifier of the in-flight launch job |
| `Notes` | array\<MissionNote\> | Notes Armada attached after creation (handoff, review feedback, reviewer guidance, earlier review findings, output repair, resume, tier-up, integration merge), at most one per `Kind`, each with `Body` and `UpdatedUtc`. The description never changes; captains receive it followed by these notes |
| `BranchStrategy` | string | Persisted branch metadata, default New; hierarchy execution remains in the plan |
| `BaseBranchName` | string \| null | Server-owned base branch metadata |
| `Depth` | int | Server-owned hierarchy depth, default 0 |
| `ReadyUtc` | string \| null | Server-owned readiness timestamp |
| `AssignedUtc` | string \| null | Server-owned atomic assignment timestamp |
| `OwnedPathsJson` | string \| null | Server-owned writable-scope metadata |
| `ReadsPathsJson` | string \| null | Server-owned read-scope metadata |
| `BranchName` | string \| null | Git branch name created for this mission |
| `DockId` | string \| null | Assigned dock (worktree) ID |
| `ProcessId` | int \| null | OS process ID of the agent working this mission |
| `PrUrl` | string \| null | Pull request URL |
| `CommitHash` | string \| null | Git commit hash (HEAD) captured at mission completion |
| `DiffSnapshot` | string \| null | Always `null` in list/status responses. Use `get_mission_diff` to retrieve the full diff. |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `StartedUtc` | string \| null | ISO 8601 start timestamp |
| `CompletedUtc` | string \| null | ISO 8601 completion timestamp |
| `TotalRuntimeMs` | long \| null | Total execution runtime in milliseconds |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier. |
| `RequestedCaptainId` | string \| null | Optional preferred (dictated) captain identifier for this mission, referenced by captain id (cpt_ prefix). Resolved at creation from the dispatch payload, the voyage override, or the employee default. When set and that captain is idle, dispatch assigns it (bypassing the employee fence); when it is busy, dispatch falls back to an idle captain at or above `Tier`. Null means no preference (normal employee/tier routing). |
| `AssignedHarborId` | string \| null | Identifier of the Harbor (host runner) this mission was routed to when its dock was provisioned, or null when it runs on the Admiral's own host (Local mode) or has not yet been routed. |
| `Mode` | string | MissionModeEnum value. Execution mode. Implementation (default) is a write mission that lands its diff; Audit and Research are read-only modes that produce a written report and whose empty diff is treated as success rather than a no-op failure. |
| `RedispatchAttempts` | int | Number of times this mission has been automatically re-dispatched after a detected no-op completion. Bounds the auto-retry before the mission is failed and surfaced to the operator. |
| `Tier` | string \| null | CaptainTierEnum value. Optional required capability tier. Dispatch routes the mission to an idle captain at or above this tier (preferring the lowest eligible tier). Null means Standard. |
| `AgentOutput` | string \| null | Accumulated agent stdout output captured during mission execution. Used to read an architect's plan block and by pipeline handoff to pass context to the next stage. |
| `EmployeeName` | string \| null | Employee assigned to this mission (e.g. "Software Engineer", "Principal Architect", "Code Reviewer"). Null on missions of old releases is read as the Build employee. |
| `DependsOnMissionId` | string \| null | Mission ID that this mission depends on. When set, this mission cannot be assigned until the dependency completes successfully. Used by pipelines to chain employee stages. |
| `FailureReason` | string \| null | Human-readable reason for failure or landing failure. Set when a mission transitions to Failed or LandingFailed status. |
| `FailureKind` | string \| null | MissionFailureKindEnum value. Structured classification of the failure, set at the point the mission fails (null while the mission has not failed, or for failures recorded before the column existed). Recovery decisions switch on this value; `FailureReason` is human-readable text only and is never parsed. |
| `WaitForVoyageWorkers` | bool | When true, a Build stage waits for other implementation pipelines, including reviews and checks, to settle (Complete, WorkProduced, Failed, Cancelled, or LandingFailed). Its own downstream stages and the Plan stage are excluded. Reworks inherit the barrier set from the structured architect plan (`waitForOtherMissions`). |
| `RequiresReview` | bool | Whether this mission requires an explicit review approval before the pipeline may continue. Copied from the owning pipeline stage when the mission is created. |
| `ReviewDenyAction` | string | ReviewDenyActionEnum value. Action to take if the review gate for this mission is denied. |
| `ReviewComment` | string \| null | Reviewer comment from the most recent review decision. |
| `ReviewedByUserId` | string \| null | User identifier for the most recent reviewer. |
| `ReviewRequestedUtc` | string \| null | Timestamp when this mission most recently entered the review gate. |
| `ReviewDeadlineUtc` | string \| null | UTC deadline by which a mission parked in Review must be actioned. When elapsed, the review watchdog raises it and frees the retained dock and captain so a forgotten review cannot pin capacity indefinitely. Null when the mission is not awaiting review. |
| `ReviewedUtc` | string \| null | Timestamp when this mission's most recent review decision was made. |
| `EmployeeId` | string \| null | Employee that does the mission (`emp_`) |
| `RevisionId` | string \| null | Revision of the employee's definition the mission ran under (`erv_`) |
| `Duty` | string \| null | Duty of the work; null for the duty the employee name stands for |
| `LineageId` | string \| null | Lineage of the mission (`lin_`); null for one created before 2.0.0 |
| `Hop`, `LineageDepth` | int | Hand-offs, and runs of employees, between what started the lineage and this mission; 0 when a person asked for it |
| `RequestedByEmployeeId` | string \| null | Employee whose run asked for the mission; null when a person or Armada did |
| `AllowedCaptainSetId` | string \| null | Set of the only captains that may take the mission; null is no limit |
| `WorkspaceKind` | string | Where the mission works: `Dock` (default), `Scratch` or `None`. Only a Dock lands |
| `LandingHeld` | bool | True when the finished work does not land by itself, because the employee that asked for it may not land it |
| `LandingReleasedUtc`, `LandingReleasedBy`, `LandingProposedUtc` | string \| null | When a held landing was released, by whom (`usr_` or `emp_`), and when it was last put before its approvers |
| `CaptainTarget`, `CaptainTargetSource` | object, string \| null | Captain target of the mission, and whether it came from the `Mission` or its `Stage` |
| `WorkerEnvelope` | object \| null | Eligibility envelope tightened for this mission; null uses the vessel default |
| `StageFirstResponseTimeoutMs`, `StageBudgetMinutes`, `StageOverrunAction` | int, int, string \| null | Stage time settings copied from the pipeline when the voyage was created |
| `StageElapsedMs`, `StageSegmentStartedUtc` | long, string \| null | Time the stage has run in finished segments, and when the current one started |
| `FirstOutputUtc`, `LastHeartbeatUtc` | string \| null | First and latest output of the current run |
| `PromptChars`, `PromptTokens` | int, long \| null | Size of the instructions of the last launch; tokens are estimated |
| `OutputRepairAttempts`, `NoOpRedispatchAttempts`, `ModelTimeoutRecoveries`, `ProcessExitRecoveries`, `AdmiralRestartRecoveries`, `HostLostRecoveries`, `StallRecoveryAttempts` | int | Recoveries spent, one counter for each cause (see [RECOVERY.md](RECOVERY.md)) |
| `FirstResponseTimeouts`, `StageReroutes` | int | First-response timeouts on the current captain, and reroutes of the stage for time |
| `ReworkRound`, `ReworkTieredUp` | int, bool | Rework round (0 when the work was never sent back), and whether that round went to another captain |
| `TieredUpFromLoginId` | string \| null | Runtime login (`rlg_`) of the captain that held the mission when it was last tiered up |
| `IsRescue`, `IsEvaluation` | bool | True for a mission that recovery dispatched, and for evaluation work |
| `StartCommit` | string \| null | Target-branch commit the dock started from |
| `LastBlackBoxEntryId` | string \| null | Current [black box](#black-box) entry (`bbx_`) |
| `AssignmentBlocker`, `Activity` | object \| null | Why a pending mission waits, and what the captain is doing now. Computed when one mission is read |
| `Waits` | array \| null | The 100 most recent waits, oldest first. Only with `includeWaits` on `mission_status` |
| `OverlapWarnings`, `BriefLintWarnings` | array \| null | What dispatch warned about, at most 50 each. In the dispatch response only |
| `RoutingAdvice` | object \| null | Whether the work went to another employee than the default, or who suits it better. In the dispatch response only. See [DUTIES.md](DUTIES.md#dispatch-routing) |
| `RestoredMissionIds` | array \| null | Missions a restart returned to `Pending` with this one. In the restart response only |

#### Captain

| Field | Type | Description |
|---|---|---|
| `Id` | string | Captain ID (prefix `cpt_`) |
| `Name` | string | Display name |
| `Runtime` | string | [AgentRuntimeEnum](#agentruntimeenum) value |
| `Model` | string \| null | Optional model override for this captain |
| `State` | string | [CaptainStateEnum](#captainstateenum) value |
| `MaxConcurrency` | int | Maximum simultaneous execution assignments (1..256, server ceiling applies) |
| `ActiveMissionCount` | int | Server-owned number of Assigned/InProgress execution slots |
| `ActiveMissionIds` | string[] | Server-owned execution mission IDs; use each mission for its dock and process |
| `CurrentSessionId` | string \| null | Server-owned exclusive analysis owner |
| `ProcessId` | int \| null | Exclusive-session process ID; execution process IDs are on each mission |
| `RecoveryAttempts` | int | Number of recovery attempts after stalls |
| `LastHeartbeatUtc` | string \| null | ISO 8601 last heartbeat timestamp |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier. |
| `ModelEndpointId` | string \| null | Identifier of the inference ModelEndpoint this captain drives, when `Runtime` is `ApiEndpoint`. Null for CLI-harness runtimes. Must reference a configured Inference endpoint. |
| `SystemInstructions` | string \| null | User-supplied system instructions for this captain. Injected into every mission's instructions before vessel context and mission details. Use this to specialize captain behavior, add guardrails, or provide persistent context. |
| `AllowedDuties` | string[] | Duties the captain may carry, for example `["Build","Judge"]`. An empty list allows every duty |
| `ReasoningEffort` | string \| null | ReasoningEffortEnum value. Optional reasoning-effort level for this captain, translated to each runtime's native control at launch (Claude Code thinking budget, Codex model_reasoning_effort, Mux --effort). Runtimes without a native control ignore it. Null means "use the runtime default". |
| `Tier` | string \| null | CaptainTierEnum value. Optional capability/cost tier used by dispatch to route missions of a given complexity. Null means the tier is auto-classified from the model name at selection time (8B parameters or fewer is Economy; unknown is Standard). A Claude Code, Codex or Gemini captain with no model and no tier ranks as Standard but can take Premium work. |
| `RuntimeOptionsJson` | string \| null | Runtime-specific configuration serialized as JSON. Use this for settings that should not be promoted into generic captain fields. |
| `CliPermissionPolicy` | string \| null | CliPermissionPolicyEnum value (`Refuse`, `ApproveInArmada`, `Bypass`) for the captain's own CLI tools, or null to inherit the server default. Changed only with `set_captain_cli_permission_policy`; `update_captain` keeps it. See [CAPTAINS.md](CAPTAINS.md#cli-tool-permissions). |
| `QuarantineUntilUtc` | string \| null | UTC time until which the captain is quarantined and excluded from dispatch selection. Null when the captain is not quarantined; a time in the past means the quarantine has expired and will be lifted on the next health tick. |
| `QuarantineReason` | string \| null | Why the captain was quarantined (e.g. "provider usage limit", "auth failure", "crash loop"). Null when not quarantined. |
| `LastProcessAliveUtc` | string \| null | UTC time the captain's OS process was last observed alive by the supervisor. This is distinct from `LastHeartbeatUtc`, which advances only on real agent output: stall detection compares output-heartbeat age so a process that is alive but silent is still detected as stalled, while liveness telemetry stays fresh here. |
| `Active` | bool | Whether the captain may take new work |
| `LoginId`, `Login` | string, object \| null | Runtime login (`rlg_`) the captain runs as, and a summary of it; null is the login of the host |
| `ModelProfileId` | string \| null | Model profile (`mdl_`) of the model as served |
| `LaunchHarborId`, `LaunchesOnAdmiral` | string \| null, bool | Harbor the captain launches on; null, and true, for the Admiral host |
| `HarborUpdateRecommended` | bool | Whether the Harbor of its current work lacks a capability this Admiral expects |
| `FirstResponseTimeoutMs`, `StageBudgetMinutes`, `OverrunAction` | int, int, string \| null | Stage time settings of the captain |
| `UsageCaptureEnabled`, `UsageCaptureIntervalSeconds`, `UsageCaptureMode`, `UsageCaptureCommand`, `UsageCaptureHarborId`, `UsageCaptureActive` | various | Account usage capture (see [Account usage](#account-usage)) |

#### CaptainToolAccessResult

| Field | Type | Description |
|---|---|---|
| `CaptainId` | string | Captain ID |
| `CaptainName` | string | Captain display name |
| `Runtime` | string | [AgentRuntimeEnum](#agentruntimeenum) value |
| `ToolsAccessible` | bool | Whether Armada currently considers the catalog reachable through this captain |
| `AvailabilityVerified` | bool | Whether Armada actively verified availability instead of inferring it |
| `AvailabilitySource` | string | Machine-readable availability source such as `mux-probe` or `runtime-assumption` |
| `Summary` | string | Human-readable explanation of availability and caveats |
| `EndpointName` | string \| null | Mux endpoint name when applicable |
| `ToolsEnabled` | bool \| null | Whether the runtime reported tool calling enabled when applicable |
| `EffectiveToolCount` | int \| null | Runtime-reported total tool count when applicable |
| `ArmadaToolCount` | int | Number of Armada MCP tools in the returned catalog |
| `Tools` | array | Ordered list of [CaptainToolSummary](#captaintoolsummary) objects |
| `ConfiguredServerCount` | int | Number of configured external or internal tool sources Armada inspected. |
| `AskApprovalGated` | bool | True when conversation turns run by this captain connect to Armada's MCP server with a run token, so mutating Armada tool calls are held as approval cards. False means the captain's Armada actions in a conversation run without approval cards. |
| `ReachableServerCount` | int | Number of configured sources that Armada successfully reached. |
| `Servers` | array | Source summaries discovered for this captain runtime. |
| `ToolCount`, `McpToolCount`, `RuntimeBuiltInToolCount` | int | Named tools in all, from MCP servers, and built into the runtime |
| `SnapshotUtc` | string | When the runtime was probed |

#### CaptainToolSummary

| Field | Type | Description |
|---|---|---|
| `Name` | string | Tool name |
| `Description` | string | Human-readable tool description |
| `InputSchemaJson` | string \| null | Serialized JSON input schema when available |
| `RegistrationSource` | string | Registration origin for the tool, such as an MCP server name or the internal runtime. |
| `SourceKind` | string | CaptainToolSourceKindEnum value. Source kind for the tool, such as MCP server or internal runtime support. |

#### ArmadaEvent

| Field | Type | Description |
|---|---|---|
| `Id` | string | Event ID (prefix `evt_`) |
| `EventType` | string | Event type (e.g., `"mission.created"`, `"captain.stalled"`) |
| `EntityType` | string \| null | Entity type (e.g., `"mission"`, `"captain"`, `"voyage"`) |
| `EntityId` | string \| null | Entity ID |
| `CaptainId` | string \| null | Related captain ID |
| `MissionId` | string \| null | Related mission ID |
| `VesselId` | string \| null | Related vessel ID |
| `VoyageId` | string \| null | Related voyage ID |
| `Message` | string | Human-readable event description |
| `Payload` | string \| null | Optional JSON payload |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier. |
| `EmployeeId`, `RevisionId`, `ExecutiveId`, `LineageId`, `ObjectiveId`, `Duty`, `TriggerKind`, `LoginId` | string \| null | What the work was done for and by: employee, revision, executive, lineage, objective, duty, what triggered it, and runtime login |

#### Dock

| Field | Type | Description |
|---|---|---|
| `Id` | string | Dock ID (prefix `dck_`) |
| `VesselId` | string | Parent vessel ID |
| `CaptainId` | string \| null | Assigned captain ID |
| `BranchName` | string \| null | Git branch name |
| `WorktreePath` | string \| null | Filesystem path to the worktree |
| `Active` | bool | Whether the dock is active |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier. |
| `HarborId` | string \| null | Identifier of the Harbor (host runner) that owns this dock, or null when the dock is on the Admiral's own host (Local mode). A dock's worktree lives on exactly one host, so this pins the mission's later host operations to that Harbor (dock affinity). |
| `State` | string | DockStateEnum value. Authoritative lifecycle state of the dock. Occupancy is tracked here rather than inferred from captain/mission rows, so a stuck or orphaned dock can be detected and reclaimed deterministically. |
| `LeaseExpiresUtc` | string \| null | UTC time at which the current lease expires. A leased dock whose lease has elapsed without renewal is eligible for reclamation even in a multi-instance deployment. Null when the dock is not leased. |
| `OwnerToken` | string \| null | Opaque token identifying the current lease holder (typically the owning captain plus a generation stamp). Used for compare-and-swap lease acquisition and renewal so two instances cannot both claim the same dock. Null when the dock is not leased. |
| `GitAnchorsJson` | string \| null | Resolved git anchors captured at dock provisioning, serialized as JSON (start commit, target branch, working branch, recent-commit and subject-term summaries). This is a documented, intentional raw-JSON snapshot for the dashboard and for a resuming captain - not a general data blob. Null when anchors were not resolved. |
| `ReclaimRequestedUtc` | string \| null | UTC time at which the release of this dock was first asked for while its worktree is not confirmed removed (State `Reclaiming`). Null when no release is pending. |
| `ReclaimReason` | string \| null | Why a leased dock may be removed anyway. Null when the pending release respects the lease, or none is pending. |
| `ReclaimAttempts` | integer | How often the removal of the worktree was tried for the pending release. |
| `ReclaimLastError` | string \| null | Why the last attempt did not confirm that the worktree is gone. Null when no attempt failed. |
| `RepositoryPath`, `CheckoutPath` | string \| null | On a Harbor: the repository the worktree was added from, and the working directory of the checkout it lands in |

#### Playbook

| Field | Type | Description |
|---|---|---|
| `Id` | string | Playbook ID (prefix `pbk_`) |
| `TenantId` | string \| null | Owning tenant |
| `UserId` | string \| null | Owning user |
| `FileName` | string | Markdown file name |
| `Description` | string \| null | Human-readable description |
| `Content` | string | Markdown body |
| `Active` | bool | Whether the playbook is available for new selections |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `Scope` | string | Armada.Core.Enums.ScopeEnum value. Ownership scope: tenant-wide playbooks are visible to everyone in the tenant but editable only by tenant/global admins; user-specific playbooks are owned by `UserId`. Defaults tenant-wide. |

#### WorkflowProfile

| Field | Type | Description |
|---|---|---|
| `Id` | string | Workflow profile ID (prefix `wfp_`) |
| `TenantId` | string \| null | Owning tenant |
| `UserId` | string \| null | Owning user |
| `OwnershipScope` | string | `TenantWide` (visible to the tenant, editable by tenant/global admins) or `UserSpecific` (owned by `UserId`) |
| `Name` | string | Profile name |
| `Description` | string \| null | Description |
| `Scope` | string | Application scope: `Global`, `Fleet`, or `Vessel` |
| `FleetId` / `VesselId` | string \| null | Target for `Fleet` / `Vessel` scope |
| `IsDefault` | bool | Default profile at its scope (at most one) |
| `Active` | bool | Whether the profile is used for resolution |
| `SourceTemplate` | string \| null | Set when Armada generated the profile; cleared once a person edits it |
| `LanguageHints` | string[] | Language or framework hints |
| `LintCommand`, `BuildCommand`, `UnitTestCommand`, `IntegrationTestCommand`, `E2ETestCommand`, `MigrationCommand`, `SecurityScanCommand`, `PerformanceCommand`, `PackageCommand`, `DeploymentVerificationCommand`, `RollbackVerificationCommand`, `PublishArtifactCommand`, `ReleaseVersioningCommand`, `ChangelogGenerationCommand` | string \| null | Commands stage checks and delivery helpers run |
| `RequiredInputs` | object[] | `{ Provider, Key, EnvironmentName, Description }` secret or configuration references |
| `ExpectedArtifacts` | string[] | Expected build or release artifacts |
| `Environments` | object[] | `{ EnvironmentName, DeployCommand, RollbackCommand, SmokeTestCommand, HealthCheckCommand, DeploymentVerificationCommand, RollbackVerificationCommand }` |
| `CreatedUtc` / `LastUpdateUtc` | string | ISO 8601 timestamps |

#### SelectedPlaybook

| Field | Type | Description |
|---|---|---|
| `PlaybookId` | string | Selected playbook ID |
| `DeliveryMode` | [PlaybookDeliveryModeEnum](#playbookdeliverymodeenum) | How the playbook is delivered to the model; `InstructionWithReference` when omitted |

#### MissionPlaybookSnapshot

| Field | Type | Description |
|---|---|---|
| `PlaybookId` | string \| null | Source playbook ID |
| `FileName` | string | Source file name |
| `Description` | string \| null | Source description |
| `Content` | string | Frozen markdown body used for execution |
| `DeliveryMode` | [PlaybookDeliveryModeEnum](#playbookdeliverymodeenum) | Resolved delivery mode |
| `ResolvedPath` | string \| null | Absolute runtime path when materialized outside the worktree |
| `WorktreeRelativePath` | string \| null | Relative dock path when attached into the worktree |
| `SourceLastUpdateUtc` | string | ISO 8601 source update timestamp captured into the snapshot |

#### MergeEntry

| Field | Type | Description |
|---|---|---|
| `Id` | string | Merge entry ID (prefix `mrg_`) |
| `MissionId` | string \| null | Associated mission ID |
| `VesselId` | string | Target vessel ID |
| `BranchName` | string | Branch to merge |
| `TargetBranch` | string | Target branch (default `"main"`) |
| `Status` | string | [MergeStatusEnum](#mergestatusenum) value |
| `Priority` | int | Queue priority (lower = higher) |
| `BatchId` | string \| null | Batch identifier during testing |
| `TestCommand` | string \| null | Custom test command |
| `TestOutput` | string \| null | Test output/error |
| `TestExitCode` | int \| null | Test exit code |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `TestStartedUtc` | string \| null | ISO 8601 test start timestamp |
| `CompletedUtc` | string \| null | ISO 8601 completion timestamp |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier. |
| `RetryCount` | int | Number of times processing this entry has been attempted. Bounds automatic retries so a persistently failing entry is not retried forever. |
| `LeaseExpiresUtc` | string \| null | UTC time at which the current processing lease on this entry expires. A non-terminal entry (e.g. stuck in Testing) whose lease has elapsed is recovered by the queue driver rather than blocking the queue head indefinitely. Null when not being processed. |

#### Harbor

A registered host-side runner. Only `name`, `maxConcurrentJobs`, and `enabled` are operator-editable via MCP; the remaining runtime fields are reported by the link.

| Field | Type | Description |
|---|---|---|
| `Id` | string | Harbor ID (prefix `hbr_`) |
| `TenantId` | string \| null | Owning tenant ID |
| `UserId` | string \| null | Owning user ID |
| `Name` | string | Human-facing Harbor name |
| `Capabilities` | array | Advertised [HarborCapability](#harborcapability) entries |
| `ConnectionStatus` | string | [HarborConnectionStatusEnum](#harborconnectionstatusenum) value |
| `MaxConcurrentJobs` | int | Maximum concurrent jobs the Harbor accepts (default 4, minimum 1) |
| `Enabled` | bool | Whether the Harbor is enabled for routing (default true) |
| `ProtocolVersion` | string \| null | Protocol version reported at handshake |
| `OsPlatform` | string \| null | OS platform reported at handshake (e.g. `Windows`, `Linux`, `macOS`) |
| `Architecture` | string \| null | Processor architecture reported at handshake (e.g. `X64`, `Arm64`) |
| `LastSeenUtc` | string \| null | ISO 8601 last heartbeat or message timestamp |
| `LastConnectedUtc` | string \| null | ISO 8601 last link-establishment timestamp |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `PublishingHost` | bool | Whether this is a publishing host: work that receives no secret is not placed on it |
| `MissingCapabilities`, `UpdateRecommended` | array, bool | Capabilities this Admiral expects that the Harbor lacks, and whether to update it |

#### HarborCapability

| Field | Type | Description |
|---|---|---|
| `Name` | string | Capability name (e.g. a runtime like `claude` or a host tool like `git`) |
| `Available` | bool | Whether the capability is currently available on the host |
| `Detail` | string \| null | Optional human-readable detail (e.g. a version string) |

#### PromptTemplate

| Field | Type | Description |
|---|---|---|
| `Id` | string | Prompt template ID |
| `Name` | string | Template name (e.g. `"mission.rules"`, `"employee.worker"`) |
| `Description` | string \| null | Template description |
| `Category` | string \| null | Template category |
| `Content` | string | Template content |
| `IsBuiltIn` | bool | Whether this is a built-in template |
| `Active` | bool | Whether the template is active |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier (null for tenant-wide objects). |
| `Scope` | string | Armada.Core.Enums.ScopeEnum value. Ownership scope: tenant-wide objects are visible to everyone in the tenant but editable only by tenant/global admins; user-specific objects are owned by `UserId`. Defaults tenant-wide. |
| `CreatedUtc` | string | Creation timestamp in UTC. |
| `LastUpdateUtc` | string | Last update timestamp in UTC. |

#### Employee

The fields of the [REST `Employee`](REST_API.md#employees) record.

#### Pipeline

| Field | Type | Description |
|---|---|---|
| `Id` | string | Pipeline ID |
| `Name` | string | Pipeline name |
| `Description` | string \| null | Pipeline description |
| `Stages` | array | Ordered list of [PipelineStage](#pipelinestage) objects |
| `IsBuiltIn` | bool | Whether this is a built-in pipeline |
| `Active` | bool | Whether the pipeline is active |
| `JudgeStrength` | string \| null | Judge strength rule (`Off`, `Wait`, `ProceedAndFlag`). Null reads as `Off`, which is what a pipeline stored before 1.5.0 has; voyages copy the rule when they are created |
| `MaxArchitectSlices` | int \| null | Most slices a plan may have (1.7.0): null uses the size probe's recommendation, 0 is unlimited; voyages copy it when they are created |
| `MaxParallelSlices` | int \| null | Most slices of one plan that run at once (1.7.0): null uses the server's `MaxParallelSlices`, 0 is no slice limit; voyages copy it when they are created |
| `TenantId` | string \| null | Tenant identifier. |
| `UserId` | string \| null | Owning user identifier (null for tenant-wide objects). |
| `Scope` | string | Armada.Core.Enums.ScopeEnum value. Ownership scope: tenant-wide objects are visible to everyone in the tenant but editable only by tenant/global admins; user-specific objects are owned by `UserId`. Defaults tenant-wide. |
| `CreatedUtc` | string | Creation timestamp in UTC. |
| `LastUpdateUtc` | string | Last update timestamp in UTC. |
| `IsComposed`, `ComposedByEmployeeId`, `ComposedForVoyageId` | bool, string, string \| null | True for a stage list composed for one voyage, with who composed it and for which voyage |

#### PipelineStage

| Field | Type | Description |
|---|---|---|
| `EmployeeName` | string | Employee name for this stage |
| `IsOptional` | bool | Reserved: stored and returned, but dispatch runs every stage regardless |
| `Description` | string \| null | Stage description |
| `Id` | string | Unique identifier. |
| `PipelineId` | string \| null | Pipeline identifier this stage belongs to. |
| `Order` | int | Execution order within the pipeline (1-based). |
| `RequiresReview` | bool | Whether this stage requires an explicit review approval before the pipeline may continue. |
| `ReviewDenyAction` | string | ReviewDenyActionEnum value. Action to take when the review gate is denied. |
| `EmployeeId` | string \| null | ID of that employee (`emp_`) |
| `Duty` | string \| null | Duty of the stage; null for the duty the employee name stands for |
| `CaptainTarget` | object \| null | Captain target of the stage. A mission target or a voyage assignment wins over it |
| `FirstResponseTimeoutMs`, `StageBudgetMinutes`, `OverrunAction` | int, int, string \| null | Stage time settings |

#### ModelEndpoint

A managed reference to an external embedding or inference model behind a provider API. The `apiKey` is write-only: it is accepted on create/update but is never returned on reads. Reads expose `HasApiKey` instead.

| Field | Type | Description |
|---|---|---|
| `Id` | string | Model endpoint ID (prefix `mep_`) |
| `TenantId` | string \| null | Owning tenant ID |
| `UserId` | string \| null | Owning user ID |
| `Name` | string | Display name |
| `Kind` | string | `Embedding` or `Inference` |
| `Provider` | string | `Ollama`, `OpenAI`, `OpenAICompatible`, `Anthropic`, `Gemini`, `VoyageAI`, `AzureOpenAI`, `VertexAI`, `Bedrock`, `OllamaCloud`, or `XAI` |
| `BaseUrl` | string | Provider API base URL. For Azure OpenAI this is the resource endpoint; for Vertex AI and Bedrock it is an optional override (the endpoint is derived from `region`). |
| `Model` | string \| null | Model name to target. For Azure OpenAI this is the deployment name; for Bedrock, the Bedrock model id. |
| `Region` | string \| null | Cloud region. Required for `VertexAI` and `Bedrock`. |
| `Project` | string \| null | GCP project id. Required for `VertexAI`. |
| `ApiVersion` | string \| null | Ignored since 1.5.0. `AzureOpenAI` uses the v1 API, which takes no API version. |
| `AccessKeyId` | string \| null | AWS access key id for `Bedrock`. The paired secret access key is supplied write-only via `apiKey`. |
| `Dimensionality` | int | Embedding dimensionality (default 0) |
| `TimeoutMs` | int | Request timeout in milliseconds (default 120000, clamped to [1000, 600000]) |
| `Enabled` | bool | Whether the endpoint participates in health sweeps (default true) |
| `HasApiKey` | bool | Read-only. Whether a provider key/credential is stored. For `AzureOpenAI` this is the API key, for `VertexAI` the service-account JSON, for `Bedrock` the AWS secret access key. |
| `AuthType` | string | `ProviderDefault`, `None`, `Bearer`, `Basic`, `Header`, or `QueryParameter` |
| `AuthUsername` | string \| null | User name for `Basic` |
| `AuthHeaderName` | string \| null | Header that carries the secret for `Header` |
| `AuthQueryParameter` | string \| null | Query parameter that carries the secret for `QueryParameter` |
| `Headers` | array | Extra headers, each `{ name, value: null, hasValue }`; values are never returned |
| `HealthStatus` | string | `Unknown`, `Healthy`, or `Unhealthy` |
| `LastHealthCheckUtc` | string \| null | ISO 8601 timestamp of the last probe |
| `LastHealthError` | string \| null | Error text from the last failed probe |
| `LastLatencyMs` | int \| null | Latency of the last probe in milliseconds |
| `HealthHistory` | array | Rolling series of recent probes (oldest first), each `{ timestampUtc, success }`, capped at 500 |
| `UptimePercentage` | double | Read-only. Percentage of retained probes that succeeded (0-100), derived from `healthHistory` |
| `ConsecutiveSuccesses` | int | Read-only. Trailing run of successful probes |
| `ConsecutiveFailures` | int | Read-only. Trailing run of failed probes |
| `FirstHealthCheckUtc` | string \| null | Read-only. Earliest retained probe timestamp |
| `LastHealthyUtc` | string \| null | Read-only. Most recent successful probe timestamp |
| `LastUnhealthyUtc` | string \| null | Read-only. Most recent failed probe timestamp |
| `CreatedUtc` | string | ISO 8601 creation timestamp |
| `LastUpdateUtc` | string | ISO 8601 last update timestamp |
| `Scope` | string | ScopeEnum value. Ownership scope: a tenant-wide endpoint is visible to everyone in the tenant but editable only by tenant/global admins; a user-specific endpoint is owned by `UserId`. Defaults to tenant-wide (existing rows and admin-created rows); regular users create user-specific endpoints. |
| `InferenceOptions` | object | Inference defaults and tool limits |
| `DiscoveredContextLength`, `DiscoveredContextSource`, `ContextDiscoveredUtc` | int, string, string \| null | Context window the model server reported, where it was read, and when |
| `apiKey` | string \| null | Write-only JSON input for the API key. Lets create/update supply the key without Armada ever returning it. |

`Anthropic` cannot be paired with `kind` `Embedding`, and `VoyageAI` cannot be paired with `kind` `Inference`; both combinations are rejected with an error.

#### ModelEndpointProbeResult

Returned by `validate_model_endpoint`.

| Field | Type | Description |
|---|---|---|
| `Success` | bool | Whether the probe request succeeded |
| `BaseUrl` | string \| null | Base URL that was probed |
| `LatencyMs` | int | Round-trip latency in milliseconds |
| `StatusCode` | int \| null | HTTP status code returned by the provider, when available |
| `Error` | string \| null | Error text when the probe failed |
| `EmbeddingDimensions` | int \| null | Dimensionality returned by an embedding probe |
| `SampleText` | string \| null | Sample completion text returned by an inference probe |
| `Note` | string \| null | Validation only: set for an Admiral-local address (`localhost`, a loopback IP), saying a Harbor-hosted mission calls that address on the Harbor's computer, which the check did not reach |
| `TimestampUtc` | string | ISO 8601 timestamp of when the probe ran |
| `DiscoveredContextLength`, `DiscoveredContextSource`, `ContextDiscoveryNote` | int, string, string \| null | Context window found, where it was read, and why none was found |

#### ModelEndpointHealthSweepResponse

Returned by `health_check_model_endpoints`.

| Field | Type | Description |
|---|---|---|
| `DistinctBaseUrlsProbed` | int | Number of distinct base URLs probed during the sweep |

---

### Enumerations

#### MissionStatusEnum

| Value | Description |
|---|---|
| `Pending` | Not yet assigned to a captain |
| `Assigned` | Assigned to a captain, not yet started |
| `InProgress` | Captain actively working |
| `WorkProduced` | Agent exited successfully; work ready for landing |
| `PullRequestOpen` | Pull request created, awaiting merge confirmation |
| `Testing` | Work complete, under automated testing |
| `Review` | Awaiting human review |
| `WaitingForApproval` | Stopped on an unanswered command prompt or proposal with its work kept; the answer returns it to `Pending` |
| `Complete` | Successfully completed (code landed) |
| `Failed` | Mission failed |
| `LandingFailed` | Landing (merge/PR) failed; may be retried |
| `Cancelled` | Mission was cancelled |
| `Blocked` | Held because a stage it depends on failed, or after its time budget; it waits until that is resolved |
| `Verifying` | The agent exited; the stage checks are queued or running |
| `AwaitingAnswer` | The run ended and waits for the answer to an escalation, which starts it again; or a finished review waits for the decision of a dispute over its finding, which sends the work back or runs the review again |
| `AwaitingAmendment` | The run ended and waits for an amended plan, or its refusal, which starts it again |

#### LandingModeEnum

| Value | Description |
|---|---|
| `LocalMerge` | Merge the branch into the default branch in the vessel's working directory; nothing is pushed |
| `MergeAndPush` | Integrate and verify in the mission dock, then push the exact verified commit to the remote target branch (the default); a dirty developer checkout is left untouched |
| `PullRequest` | Create a pull request and poll for merge confirmation |
| `MergeQueue` | Enqueue the branch into Armada's merge queue |
| `None` | No automated landing: the mission stops at `WorkProduced` with its work on the branch, to be merged by hand (the dashboard and TUI offer Merge in Manage Branches). The Admiral moves it to `Complete` once its commit is contained in the target branch, checked right after a Manage Branches merge and on every health check |

#### BranchCleanupPolicyEnum

| Value | Description |
|---|---|
| `LocalOnly` | Delete the local branch after landing |
| `LocalAndRemote` | Delete both local and remote branches after landing |
| `None` | Do not delete branches after landing |

#### VoyageStatusEnum

| Value | Description |
|---|---|
| `Building` | Being created; none of its missions starts until it is `Open` |
| `Open` | Created, no mission has started |
| `InProgress` | Has active missions in progress |
| `Complete` | All missions completed |
| `Failed` | Ended with one or more failed missions |
| `Cancelled` | Voyage was cancelled |

#### PlaybookDeliveryModeEnum

| Value | Description |
|---|---|
| `InlineFullContent` | Include the full markdown body directly in the rendered mission instructions |
| `InstructionWithReference` | **Default.** Materialize the playbook outside the worktree and instruct the model to read the resolved path (on a Harbor, where the captain cannot read the Admiral's files, it is attached into the dock instead) |
| `AttachIntoWorktree` | Materialize the playbook under the dock worktree and instruct the model to read it there |

#### CaptainStateEnum

| Value | Description |
|---|---|
| `Idle` | Available for assignment |
| `Working` | Actively working on a mission |
| `Stalled` | Process appears stalled (no heartbeat) |
| `Stopping` | In process of stopping |
| `Quarantined` | Left out of dispatch for a while after a usage limit, a sign-in failure or repeated crashes |
| `Analyzing` | Runs one analysis job outside any mission |

#### MergeStatusEnum

| Value | Description |
|---|---|
| `Queued` | Waiting to be picked up |
| `Testing` | Merged into integration branch, tests running |
| `Passed` | Tests passed |
| `Failed` | Tests failed |
| `Landed` | Successfully merged to target |
| `Cancelled` | Removed from queue |

#### HarborConnectionStatusEnum

| Value | Description |
|---|---|
| `Unknown` | No link established yet, or the state is not yet known |
| `Connected` | The Harbor currently has a live link to the Admiral |
| `Degraded` | The link is present but impaired (e.g. missed heartbeats) |
| `Disconnected` | The Harbor is registered but has no live link |

#### AgentRuntimeEnum

| Value | Description |
|---|---|
| `ClaudeCode` | Anthropic Claude Code CLI |
| `Codex` | OpenAI Codex CLI |
| `Gemini` | Google Gemini CLI |
| `Antigravity` | Google Antigravity CLI |
| `Cursor` | Cursor agent CLI |
| `Mux` | Mux CLI |
| `OpenCode` | OpenCode CLI (OpenAI-compatible providers) |
| `Pi` | pi coding agent CLI (pi.dev; many providers) |
| `ApiEndpoint` | A model endpoint called by Armada itself, without a CLI |
| `Custom` | Custom agent runtime |

---

## Client Configuration

### Claude Desktop

Add Armada as an MCP server in your Claude Desktop configuration (`claude_desktop_config.json`):

```json
{
  "mcpServers": {
    "armada": {
      "url": "http://localhost:7891/mcp",
      "headers": { "Authorization": "Bearer <token>" }
    }
  }
}
```

### Claude Code

Add Armada as an MCP server via the CLI:

```bash
claude mcp add --transport http armada http://localhost:7891/mcp --header "Authorization: Bearer <token>"
```

Or add to your project's `.mcp.json`:

```json
{
  "mcpServers": {
    "armada": {
      "type": "http",
      "url": "http://localhost:7891/mcp",
      "headers": { "Authorization": "Bearer <token>" }
    }
  }
}
```

### Generic MCP Client

Any MCP-compatible client can connect to the Armada MCP server using the HTTP transport at the configured URL. The server advertises its tools via the standard MCP `tools/list` method, and those a list leaves out through [`find_tools`](#tool-lists-and-find_tools).

**Tool discovery example (JSON-RPC):**

```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "method": "tools/list"
}
```

**Tool call example (JSON-RPC):**

```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "method": "tools/call",
  "params": {
    "name": "status",
    "arguments": {}
  }
}
```

**Response:**

```json
{
  "jsonrpc": "2.0",
  "id": 2,
  "result": {
    "content": [
      {
        "type": "text",
        "text": "{\"TotalCaptains\":4,\"IdleCaptains\":1,...}"
      }
    ]
  }
}
```

### Employee prompt improvements

The default employee guidance and additive replication procedure are documented in [Prompt and Handoff Improvements](../archive/PROMPT_AND_HANDOFF_IMPROVEMENTS.md). Live prompt-template edits apply when future mission instructions are generated; they do not rewrite in-flight briefs. No request fields, output signals, plan schema, or endpoints change. Embedded defaults in upgraded builds include the guidance; startup upgrades only recognized untouched previous defaults and retains operator-edited templates.

Synthetic activity generation is an operator CLI/global-admin REST workflow (`POST /api/v1/activity/synthetic`), with no new MCP write tool. Existing enumerate/history/token-summary tools can read the generated synthetic records. See [synthetic activity guide](SYNTHETIC_ACTIVITY.md).

### Strict captain assignments

Set `captainAssignments[].strictCaptain` to `true` alongside `captainId` to wait for that selected captain instead of falling back when busy/unavailable. The default is `false`; tier fallback remains unchanged. Exact employee overrides take precedence over `*`. Strict selection also prevents automatic rework tier-up to a different captain: an exhausted or stagnant chain reports remediation and preserves its work. Without a selected captain this flag has no effect. C# clients share `CaptainAssignmentOverride.StrictCaptain`. See [PIPELINES.md](PIPELINES.md#validated-slice-contracts) for plan validation and full-pipeline rework.

## Account usage

`usage_status` is an authenticated, read-only tool that executives call without approval. Optional `captainId`,
`harborId`, `hostId`, `runtime`, `provider`, `accountKey`, `from`, `to`, `tenantId`,
`maxResults`, `skip` and `continuationToken` select the same tenant-scoped public views as REST.
Without dates it returns latest account groups; dates select bounded snapshots.
A page has 25 objects by default and at most 100. A global administrator
can explicitly select one tenant; omission does not combine tenants.

`capture_captain_usage` requires `captainId`; optional `harborId` selects and saves
the credential Harbor for this captain, including idle and scheduled capture. The
Harbor must belong to the captain's tenant. It requires tenant administration and
remains a mutation of a conversation. Without a saved Harbor, automatic resolution uses the
current dock or standalone Admiral; a dockless split captain returns HostUnresolved.
A call that omits `captainId` (an empty or absent `arguments` object) is a
JSON-RPC protocol error, not a tool result:
`{"jsonrpc":"2.0","error":{"code":-32602,"message":"Tool 'capture_captain_usage' arguments is missing required property 'captainId'.","data":{"tool":"capture_captain_usage","argument":"captainId"}},"id":2}`.
Stateful and stateless calls return the same protocol error.
Required names are case-sensitive, as in JSON Schema. A `captainId` of the
wrong type is still a schema-validation tool result with `isError: true`, and
other tools keep that form for missing arguments too. The tool returns the
same queued receipt or original passive observation as REST. Shared attempts
return the existing JobId with JoinedExisting. Disabled capture, cooldown and
unavailable hosts are explicit errors; AuthMissing observations remain readable
with empty windows and their original observation time. Neither tool exposes
credentials or ordinary-user raw excerpts. Foreign identifiers are NotFound;
invalid filters are InvalidArgument; insufficient role is Forbidden.


`get_usage_pricing_status` (authenticated, no arguments) returns the status of the optional Weathertop rate catalog
behind the usage cost fields, the same `UsagePricingStatus` as `GET /api/v1/usage/pricing`: `Enabled`, `BaseUrl`,
`State` (`Disabled`, `Pending`, `Ready`, `Stale`, `Error`), `LastAttemptUtc`, `LastSuccessUtc`, `LastError`, `AsOf`,
`ProviderCount`, `ModelCount`, `HistoryModelCount`. While pricing is
enabled, `token_usage_summary` also fills `EstimatedCost`, `Cost`, `CostByProvider` and `Pricing`
([USAGE_COST.md](USAGE_COST.md)).


### Usage examples and failures

```json
{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"usage_status","arguments":{"provider":"anthropic","hostId":"hbr_example","maxResults":25}}}
```

```json
{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"capture_captain_usage","arguments":{"captainId":"cpt_example","harborId":"hbr_example"}}}
```

The IDs above are illustrative. A status page with no observations has Objects=[],
TotalRecords=0 and ContinuationToken=null; it does not imply zero account usage. AuthMissing
is an observation status with empty windows and a stable error code. It remains
readable and tells the operator to authenticate on the named credential host.
A capture receipt has JobId, Status, JoinedExisting and NextEligibleUtc. Passive
capture returns original observations without refreshing their age or starting a
model prompt. Capture is on by default; nullable settings inherit on and Disabled
mode wins. Custom executable configuration remains administrator-only.

Tool errors use the existing isError result envelope. Disabled or unresolved capture
is Conflict, cooldown is Conflict carrying its stable code, and disconnected hosts
are Unavailable. NotFound is used for invisible IDs before validating secondary
filters; Forbidden covers an authenticated caller lacking tenant administration.
Only the missing required capture argument uses the -32602 protocol error described
above. REST Retry-After headers have no MCP header equivalent; use the returned
structured error details and the next eligible time when supplied. Both tools
retain tenant isolation even for a GlobalAdmin; explicit tenant selection never
combines tenants. See REST_API.md, Account Usage, for settings, history resolution,
retention and completion-time attribution. MCP adds no resources or prompts.

## v1.3.0 verification capacity

A mission in `Verifying` retains its captain/dock association and exited-process recovery record but occupies no execution slot. Captain `ActiveMissionCount` and `ActiveMissionIds` describe Assigned/InProgress execution, excluding verification; a captain with only verification work may be Idle and accept independent work. Checks keep their branch safety fence. Successful verification completes without reclaiming a captain slot. A failed check remains Verifying while a repair waits for current captain/global/runtime/endpoint/vessel admission. Health ticks replay this work after restart even when the captain is Idle. Disabling/quarantining the captain or filling its capacity prevents a repair launch.

`mission.stage_check` event payloads add an optional `verificationVersion` UTC timestamp matching the mission version checked. Armada reuses persisted results only for that exact verification version; stale results cannot complete/relaunch newer work. No endpoint or mission/captain response fields were added. Existing verification associations remain available through mission reads and event history; recall includes verification even when the captain's active execution count is zero.

## v1.3.0 concurrency overrun events

Existing event reads expose `concurrency.limit_exceeded` from health-tick observation. `Payload` contains `Gate` (`captain`, `vessel_voyages`, `voyage_missions`, `global`, `runtime`, `endpoint`), `Count`, `Limit`, and `Cause` (`limit_lowered`, `unexpected`, `unknown`). Captain/vessel events retain the resource's scope. Global/runtime/endpoint observations have null tenant/user scope and are visible only to global administrators because usage may cross owners. No contributing mission IDs, endpoint URLs or credentials appear in payloads. Endpoint events identify the affected endpoint; the dashboard opens its existing configuration editor.

Global occupancy counts Assigned/InProgress in a single SQL snapshot. Runtime and endpoint accounting match admission, including staged legacy Working-state compatibility and normalized shared endpoint URLs. Different alias limits are ambiguous and stay unknown. Unchanged observations are deduplicated within the process; startup resets the baseline. Observation does not preempt running work.

`mission.admission_stuck` is scoped to its mission and links to that mission. Its payload contains `ReadyObservations` (3), `MissionVersionUtc`, `BlockedSinceUtc` (when the mission first waited for this reason), and `LastResult` (the last dispatch result summary). It is raised when the same Pending version was attempted by three consecutive heartbeat dispatch passes and every admission gate was open each time, yet no captain claim landed (for example a lost claim, a lock timeout, or an assignment error). The monitor reads the typed result each dispatch attempt records and never evaluates admission itself, so it claims, launches and persists nothing. Dependency, capacity, memory, launch-policy, placement and launch-failure waits are typed blockers and do not count. It is an investigation signal, not an automatic retry or cancel. Unchanged episodes are deduplicated; a version change, a blocker, or a pass that skips the mission resets the count. Event endpoints and response fields remain unchanged.

## v1.3.0 mission worktree isolation

Live mission diffs and instruction files resolve only the mission's recorded `DockId`, checked against its tenant/vessel and the caller's dock access. A captain's singular dock pointer and same-branch active docks are never substitutes. Saved diff files/database snapshots and instruction snapshots remain available through the existing paths. When neither the mission's dock nor a saved artifact is available, REST retains its 404 response and MCP `get_mission_diff` returns `Unavailable`; existing Harbor-access failures retain 503/Unavailable. Response fields are unchanged. Dashboard diff viewers show the error separately from a successful empty diff.

## v1.3.0 waiting diagnostics

Pending mission reads include `AssignmentBlocker` (`assignmentBlocker` after camel-case client normalization). REST `GET /api/v1/missions/{id}` and MCP `mission_status` compute the same explanation; non-Pending missions have no blocker. The existing safety, capacity, tenant and user restrictions still apply.

Captain eligibility uses the same selection path as dispatch, including unresolved voyage overrides, strict pins, employee defaults/priorities, tiers, author exclusions, Worker envelopes and runtime/endpoint capacity. Diagnostics resolve preferences on a temporary view without changing the mission version, claiming slots, launching work or recording envelope decision events. `CaptainConcurrencyLimit` identifies full eligible captains even when unrelated captains are free. A Working captain with spare slots includes `EligibleForMission` and a `Detail` explanation when its routing rules exclude this mission. Snapshot readiness does not reserve capacity or guarantee launch success.

Dependency readiness is checked before capacity, using the same path as dispatch. Missing or unfinished dependencies report `DependencyNotFinished`; a `WorkProduced` dependency whose handoff is not prepared reports `DependencyHandoffPending`. Integration missions report `WaitingForVoyageWorkers` until sibling pipelines settle. A failed sibling summary predicts `Blocked` when `BlockDependentsOfFailedStages` is enabled, otherwise `Cancelled`; reading diagnostics does not apply that transition or claim slots. Dispatch applies it on the next pass. Existing reason values and response fields are unchanged.

New reasons: `RuntimeMissionLimit`, `EndpointMissionLimit` and `EndpointUnavailable`. A free captain does not imply dispatch readiness when its runtime or shared endpoint is full. Endpoint unavailability has no concurrency-increase recommendation.

`Advice` is an optional/additive list of at most 25 items, each containing `Text`, nullable `Action`, `TargetType`, `TargetId`, `Setting`, nullable `CurrentValue` and nullable `SuggestedValue`. Actions are `EditVessel`, `EditCaptain`, `AddCaptain`, `EditSettings`, `EditEndpoint`, `OpenMission` or `OpenVoyage`. The client maps these known actions to local routes; the server never supplies an executable URL. Non-global-admin callers retain the text with `Action` omitted/null. Configuration writes retain their existing authorization checks.

Suggestions are the smallest supported finite increase that admits another mission now (`running + 1` when full). When a limit is lowered below usage, existing work continues and new admissions wait; suggestions account for the actual running count. Advice never suggests increasing a CLI captain above its normal serial setting. File-only runtime/server-ceiling settings are explained as settings.json changes rather than linking to a nonexistent editor.

Example (admin):

```json
{
  "Reason": "VoyageMissionLimit",
  "Advice": [{
    "Text": "To admit one more mission now, raise maximum parallel missions per voyage from 2 to 3.",
    "Action": "EditVessel", "TargetType": "vessel", "TargetId": "vsl_example",
    "Setting": "MaxParallelMissionsPerVoyage", "CurrentValue": 2, "SuggestedValue": 3
  }]
}
```

## v1.3.0 mission tree, waits and concurrency

- `voyage_tree` (`voyageId`): the same `VoyageTree` as `GET /api/v1/voyages/{id}/tree`.
- `vessel_concurrency` (`vesselId`): the same `VesselConcurrency` as `GET /api/v1/vessels/{id}/concurrency`, with the same per-user listing rule.
- `mission_status` accepts `includeWaits`; when true the mission carries `Waits`, its recorded wait intervals.
- `enumerate` for missions accepts `employee` (an employee ID or name, 2.0.0), `parentMissionId`, `rootsOnly` and `waitingGate`; for captains it accepts `maxConcurrency` (an exact slot count) and `loginId` (1.6.0).
- `create_mission` accepts `parentMissionId` (visible to the caller, same voyage or a standalone mission on the same vessel) and `branchStrategy` (`New`, `ContinueParent` or `ForkFromParent`; anything else is `InvalidArgument`).
- `restart_mission` results carry `RestoredMissionIds`.

All of these are read-only except `create_mission` and `restart_mission`; `voyage_tree` and `vessel_concurrency` are available to executives.
