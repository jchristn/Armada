# Telemetry and Observability

Armada can export OpenTelemetry metrics, logs and traces to a Prometheus / Loki / Tempo / Grafana stack.
Telemetry is **disabled by default**: a fresh install exports nothing until an operator opts in.

## How it works

- Armada's code emits measurements through the .NET base class library (`System.Diagnostics.Metrics`).
  Emitting costs nothing until a host subscribes, so the core libraries take no dependency on any
  telemetry framework.
- When telemetry is enabled, the Admiral hosts an OpenTelemetry pipeline (via the
  [Radiant](https://www.nuget.org/packages/Radiant) host) that observes Armada's meter plus the web
  server and HTTP client instrumentation, and exports to:
  - an **OTLP collector** (optional push, e.g. an OpenTelemetry Collector),
  - an **in-process Prometheus scrape endpoint** (`/metrics`, default port `9464`), and/or
  - **Loki** (optional direct log push).
- When a Loki or OTLP endpoint is set, the Admiral's own log stream (Info and above) is also exported as logs, so
  exception traces land in Loki next to the metrics.

## Settings

Add a `telemetry` block to `settings.json`:

```json
{
  "telemetry": {
    "enabled": true,
    "serviceName": "armada",
    "otlpEndpoint": null,
    "prometheusEnabled": true,
    "prometheusPort": 9464,
    "lokiEndpoint": "http://loki:3100"
  }
}
```

| Field               | Default    | Description                                                                 |
|---------------------|------------|-----------------------------------------------------------------------------|
| `enabled`           | `false`    | Master switch. When false, no telemetry host is started.                    |
| `serviceName`       | `armada`   | Logical service name reported to the backend. Blank falls back to `armada`. |
| `otlpEndpoint`      | `null`     | OTLP collector endpoint (e.g. `http://collector:4317`). Null disables OTLP push. |
| `prometheusEnabled` | `true`     | Serve an in-process Prometheus scrape endpoint.                             |
| `prometheusPort`    | `9464`     | Port for the scrape endpoint. Clamped to `[1, 65535]`.                      |
| `lokiEndpoint`      | `null`     | Loki push endpoint (e.g. `http://loki:3100`). Null disables Loki export.    |

The terminal UI (`armada tui`) has its own, separately configured telemetry with the same fields, set in
`~/.armada/tui.json` and also off by default; see [TUI.md](TUI.md#telemetry).

## Metrics

The Admiral exposes reliability counters under the `Armada` meter. Exported to Prometheus they appear
as `armada_*_total` series:

| Prometheus series                       | Meaning                                             |
|-----------------------------------------|-----------------------------------------------------|
| `armada_concurrency_limit_violations_total` | New or changed captain/vessel/global/runtime/endpoint overruns; bounded labels `gate` and `cause` |
| `armada_admission_stuck_total` | Pending missions left unclaimed by three consecutive dispatch passes with every admission gate open; no identifying labels |
| `armada_captains_stalls_total`          | Captain stalls detected                             |
| `armada_captains_recoveries_total`      | Captain auto-recovery attempts                      |
| `armada_missions_failed_total`          | Missions that reached Failed                        |
| `armada_stage_outcomes_total` | One per stage attempt; labels `duty`, `runtime`, `model`, `disposition`, `failure_kind`, `runtime_failure_kind`, `contract_repair`. Rates by model and duty show which models fail, need repairs, or tier up |
| `armada_stage_attempts_duration_seconds` | Stage attempt duration histogram; labels `duty`, `runtime`, `model`, `disposition`. Recorded when the attempt's duration is known |
| `armada_stage_repairs_total`            | Repairs applied to stage attempts; labels `duty`, `runtime`, `model`, `kind` (a contract repair kind, or `Rerun` for an output-repair relaunch) |
| `armada_stage_tier_ups_total`        | Stage attempts moved up to another captain; labels `duty`, `runtime`, `model` (moved up from), `failure_kind` |
| `armada_routing_choices_total` | Attempts of work stages (2.0.0); labels `source` (person, executive, planner, default, ladder: who chose the captain), `tier`, `size_band` and `outcome` (first_pass, tiered_up, rework, failed) |
| `armada_plans_fit_total` | Plans checked for fit (2.0.0); labels `result` (the worst slice: fits, toolarge, nocandidate, unknown), `fits` (true, false) and `where` (plan, voyage, preview) |
| `armada_plans_slices` | Histogram of slices per plan checked for fit (2.0.0); label `where` |
| `armada_envelopes_set_total` | Employee envelopes written (2.0.0); label `outcome` (configured, accepted, cleared) |
| `armada_missions_runtime_exceeded_total`| Missions force-failed for exceeding the max runtime |
| `armada_reviews_overdue_total`          | Reviews released after going overdue                |
| `armada_handoffs_redriven_total`        | Dangling pipeline handoffs re-driven                |
| `armada_docks_provisioned_total`        | Docks provisioned                                   |
| `armada_docks_reclaimed_total`          | Docks reclaimed                                     |
| `armada_mergequeue_processed_total`     | Merge-queue entries processed to a terminal state   |
| `armada_fleet_action_targets_total`     | Fleet action targets finished; labels `kind` (Command, Mission) and `outcome` (Succeeded, Failed, TimedOut, Skipped, Cancelled) |
| `armada_health_evaluations_total`       | Vessel health evaluations, one per vessel; label `outcome` (Succeeded, Failed, Cancelled) |
| `armada_vessel_import_items_total`      | Vessel import items processed; label `outcome` (Created, SkippedExisting, SkippedNotSelected, Failed) |

The `duty` label says what the employee does in the stage: `Plan`, `Specify`, `Build`, `Test`, `Lint`, `ReviewUsability`,
`Judge`, `Record`, `Research`, `Triage`, `Release`, `Operate`, `SecurityReview`, `Document`, or `General` for an employee with no other duty. A task's attribution
carries `Manage` or `Converse` for work an employee does in its own turns. It replaced the `persona` label in 2.0.0; see
[UPGRADING.md](UPGRADING.md#the-persona-metric-label-is-now-duty). The stage metrics label the model by name. A model name
longer than 64 characters or containing whitespace is reported as `Other`. No employee name and no mission, captain,
employee or tenant identifier is ever a label.

Concurrency overrun monitoring runs after slot reconciliation on each health tick. The gates are `captain` (reserved
mission slots), `vessel_voyages` (occupied voyage slots on a vessel), `voyage_missions` (running missions in the busiest
voyage group on a vessel), `global`, `runtime` and `endpoint`. The causes are:

- `limit_lowered`: an observed limit reduction is draining, and the count is not growing.
- `unexpected`: an overrun or growth that no observed limit change explains.
- `unknown`: the first observation after startup, or an order of samples that cannot be told apart.

An over-capacity first observation is not proof of an admission bug. The counter goes up only when an overrun's count,
limit or cause changes, not on every tick, so it is not a gauge of current overruns. Filter on `cause="unexpected"` and
look in Activity > Events for which captain, vessel or endpoint it was; ids and names never appear in metric labels, and
events about shared resources do not name missions or voyages. As in admission, a runtime with several positive limits
uses the strictest one, and endpoint aliases share usage by their normalized base URL; aliases with different limits stay
`unknown`, because their shared usage may be legitimate. Events about server-wide gates are for administrators only. The
global count is one SQL count of Assigned and InProgress missions. Wait-time metrics are under
[Mission wait time](#mission-wait-time).

Stuck admission is a signal for investigation, not an automatic fix. It reads the results each heartbeat dispatch pass
recorded and never evaluates admission itself. A Pending mission that was left waiting with every admission gate open on
three consecutive passes, without changing in between, is reported once: one count and a `mission.admission_stuck`
event. A pass that did not run (no capacity, memory pressure, an error) starts every count over, and so does any other
blocker or any change to the mission.

### Every instrument

This is the whole list of what the Admiral measures. A test (`Services.TelemetryCoverage`) compares it with the code, so an
instrument cannot arrive without a row, a test and a panel. "Shown on" names the Grafana dashboards that query it. An
instrument that no dashboard shows says "API only": read it from Prometheus or through the API. A histogram has the series
`_bucket`, `_sum` and `_count`. The sections below say what the values mean. The terminal UI has its own instruments, which
are API only; see [TUI.md](TUI.md#telemetry).

A histogram in seconds sets its own bucket limits; the default limits begin at 5 s, so a p95 under 5 s would read as about
4.75 s. `TelemetryBuckets` holds the shared layouts: `Call` (5 ms to 5 minutes) for requests and steps, `Work` (0.1 s to 4
hours) for work and waits, and `Answer` (0.5 s to 30 days) for findings and escalations that wait for an answer.

| Instrument | Prometheus series | Kind | Labels | Shown on |
|---|---|---|---|---|
| `armada.a2a.auth.failures.total` | `armada_a2a_auth_failures_total` | Counter | `direction`, `reason` | A2A |
| `armada.a2a.cards.fetches.total` | `armada_a2a_cards_fetches_total` | Counter | `direction`, `reason` | A2A |
| `armada.a2a.peer_tasks.total` | `armada_a2a_peer_tasks_total` | Counter | `outcome` | A2A |
| `armada.a2a.push.deliveries.total` | `armada_a2a_push_deliveries_total` | Counter | `outcome` | A2A |
| `armada.a2a.remote_task.duration` | `armada_a2a_remote_task_duration_seconds` | Histogram | `protocol`, `state` | A2A |
| `armada.a2a.remote_tasks.total` | `armada_a2a_remote_tasks_total` | Counter | `protocol`, `state` | A2A |
| `armada.a2a.request.duration` | `armada_a2a_request_duration_seconds` | Histogram | `binding`, `direction`, `method`, `outcome` | A2A |
| `armada.a2a.requests.total` | `armada_a2a_requests_total` | Counter | `binding`, `direction`, `method`, `outcome` | A2A |
| `armada.a2a.tasks.active` | `armada_a2a_tasks_active` | Gauge | `direction`, `state` | A2A |
| `armada.a2a.tasks.total` | `armada_a2a_tasks_total` | Counter | `direction`, `state` | A2A |
| `armada.admission.lock_timeouts` | `armada_admission_lock_timeouts_total` | Counter | `gate` | Concurrency |
| `armada.admission.lock_wait_seconds` | `armada_admission_lock_wait_seconds` | Histogram | `lock` | Concurrency |
| `armada.admission.stuck` | `armada_admission_stuck_total` | Counter | none | Concurrency |
| `armada.approvals.total` | `armada_approvals_total` | Counter | `kind`, `via` | Attention and Escalations |
| `armada.artifacts.bytes` | `armada_artifacts_bytes_total` | Counter | `origin` | Storage |
| `armada.artifacts.refused.total` | `armada_artifacts_refused_total` | Counter | `reason` | Storage |
| `armada.artifacts.stored.total` | `armada_artifacts_stored_total` | Counter | `origin` | Storage |
| `armada.assignments.fan_outs.total` | `armada_assignments_fan_outs_total` | Counter | `join`, `state` | Agent Traffic |
| `armada.assignments.total` | `armada_assignments_total` | Counter | `outcome` | Organization |
| `armada.attention.items.total` | `armada_attention_items_total` | Counter | `kind`, `outcome` | Attention and Escalations |
| `armada.attention.open` | `armada_attention_open` | Gauge | `kind` | Attention and Escalations |
| `armada.attention.wait` | `armada_attention_wait_seconds` | Histogram | `kind`, `outcome` | Attention and Escalations |
| `armada.authority.decisions.total` | `armada_authority_decisions_total` | Counter | `actor`, `class`, `result` | Attention and Escalations |
| `armada.blackbox.bytes` | `armada_blackbox_bytes` | Gauge | `target` | Storage |
| `armada.blackbox.capture_failures` | `armada_blackbox_capture_failures_total` | Counter | none | Reliability |
| `armada.blackbox.entries` | `armada_blackbox_entries_total` | Counter | `kind`, `phase`, `step`, `triage` | Reliability |
| `armada.blackbox.gc_deleted` | `armada_blackbox_gc_deleted_total` | Counter | `reason` | Storage |
| `armada.captains.recoveries` | `armada_captains_recoveries_total` | Counter | none | Reliability |
| `armada.captains.slots_in_use` | `armada_captains_slots_in_use` | Gauge | `runtime` | Concurrency |
| `armada.captains.slots_total` | `armada_captains_slots_total` | Gauge | `runtime` | Concurrency |
| `armada.captains.stalls` | `armada_captains_stalls_total` | Counter | none | Reliability |
| `armada.chat.failures.total` | `armada_chat_failures_total` | Counter | `code`, `part`, `provider` | Agent Traffic |
| `armada.chat.posts.delay` | `armada_chat_posts_delay_seconds` | Histogram | `outcome`, `provider` | Agent Traffic |
| `armada.chat.posts.total` | `armada_chat_posts_total` | Counter | `outcome`, `provider` | Agent Traffic |
| `armada.chat.received.delay` | `armada_chat_received_delay_seconds` | Histogram | `outcome`, `provider` | Agent Traffic |
| `armada.chat.received.total` | `armada_chat_received_total` | Counter | `outcome`, `provider` | Agent Traffic |
| `armada.chat.wakes.total` | `armada_chat_wakes_total` | Counter | `provider` | Agent Traffic |
| `armada.concurrency.limit_violations` | `armada_concurrency_limit_violations_total` | Counter | `gate`, `cause` | Concurrency, Reliability |
| `armada.consults.duration` | `armada_consults_duration_seconds` | Histogram | `outcome` | Agent Traffic |
| `armada.consults.total` | `armada_consults_total` | Counter | `outcome` | Agent Traffic |
| `armada.directory.lookups.total` | `armada_directory_lookups_total` | Counter | `actor`, `outcome` | Organization |
| `armada.disputes.total` | `armada_disputes_total` | Counter | `outcome` | Agent Traffic, Guards and Freezes |
| `armada.docks.provisioned` | `armada_docks_provisioned_total` | Counter | none | Reliability |
| `armada.docks.reclaimed` | `armada_docks_reclaimed_total` | Counter | none | Reliability |
| `armada.elevations.total` | `armada_elevations_total` | Counter | `client`, `outcome` | Attention and Escalations |
| `armada.employees.count` | `armada_employees_count` | Gauge | `kind`, `status` | Organization |
| `armada.envelopes.set.total` | `armada_envelopes_set_total` | Counter | `outcome` | Organization |
| `armada.escalations.open` | `armada_escalations_open` | Gauge | none | Guards and Freezes |
| `armada.escalations.time_to_answer` | `armada_escalations_time_to_answer_seconds` | Histogram | `kind`, `level`, `outcome` | Guards and Freezes |
| `armada.escalations.total` | `armada_escalations_total` | Counter | `kind`, `level`, `outcome` | Guards and Freezes |
| `armada.findings.dispositions.total` | `armada_findings_dispositions_total` | Counter | `disposition`, `verification` | Agent Traffic |
| `armada.findings.time_to_disposition` | `armada_findings_time_to_disposition_seconds` | Histogram | `disposition`, `verification` | Agent Traffic |
| `armada.findings.total` | `armada_findings_total` | Counter | `severity`, `target` | Agent Traffic |
| `armada.fleet_action.target_duration` | `armada_fleet_action_target_duration_seconds` | Histogram | `kind` | Fleet Operations |
| `armada.fleet_action.targets` | `armada_fleet_action_targets_total` | Counter | `kind`, `outcome` | Fleet Operations |
| `armada.freezes.active` | `armada_freezes_active` | Gauge | `origin`, `scope` | Guards and Freezes |
| `armada.freezes.total` | `armada_freezes_total` | Counter | `origin`, `scope` | Guards and Freezes |
| `armada.guards.frozen_lineages` | `armada_guards_frozen_lineages` | Gauge | none | Guards and Freezes |
| `armada.guards.release.duration` | `armada_guards_release_duration_seconds` | Histogram | none | Guards and Freezes |
| `armada.guards.trips.total` | `armada_guards_trips_total` | Counter | `action`, `guard` | A2A, Agent Traffic, Guards and Freezes, Organization |
| `armada.handoffs.redriven` | `armada_handoffs_redriven_total` | Counter | none | Reliability |
| `armada.health.criterion_duration_seconds` | `armada_health_criterion_duration_seconds` | Histogram | `criterion` | Fleet Operations |
| `armada.health.evaluations` | `armada_health_evaluations_total` | Counter | `outcome` | Fleet Operations |
| `armada.hires.total` | `armada_hires_total` | Counter | `origin`, `outcome` | Organization |
| `armada.inbox.delivery_lag` | `armada_inbox_delivery_lag_seconds` | Histogram | `kind`, `urgency` | Wakes and Triggers |
| `armada.inbox.depth` | `armada_inbox_depth` | Histogram | none | Wakes and Triggers |
| `armada.inbox.items.total` | `armada_inbox_items_total` | Counter | `kind`, `outcome`, `urgency` | Wakes and Triggers |
| `armada.inbox.redeliveries.total` | `armada_inbox_redeliveries_total` | Counter | none | Wakes and Triggers |
| `armada.insights.rollup.duration` | `armada_insights_rollup_duration_seconds` | Histogram | `table` | Reliability |
| `armada.insights.rollup.lag` | `armada_insights_rollup_lag_seconds` | Histogram | `table` | Reliability |
| `armada.lineages.closed.total` | `armada_lineages_closed_total` | Counter | `outcome`, `root` | Guards and Freezes |
| `armada.lineages.duration` | `armada_lineages_duration_seconds` | Histogram | `root` | Guards and Freezes |
| `armada.lineages.frozen_longest` | `armada_lineages_frozen_longest_seconds` | Gauge | none | Guards and Freezes |
| `armada.lineages.hops` | `armada_lineages_hops` | Histogram | `root` | Guards and Freezes |
| `armada.lineages.open` | `armada_lineages_open` | Gauge | `root` | Guards and Freezes |
| `armada.lineages.work_items` | `armada_lineages_work_items` | Histogram | `root` | Guards and Freezes |
| `armada.login.cooldowns` | `armada_login_cooldowns_total` | Counter | `captains`, `runtime` | Runtime Logins |
| `armada.memory.injected_tokens` | `armada_memory_injected_tokens` | Histogram | `origin`, `scope` | Agent Traffic |
| `armada.memory.writes.total` | `armada_memory_writes_total` | Counter | `origin`, `scope` | Agent Traffic |
| `armada.mergequeue.processed` | `armada_mergequeue_processed_total` | Counter | none | Reliability |
| `armada.messages.delivery_lag` | `armada_messages_delivery_lag_seconds` | Histogram | `kind`, `outcome`, `urgency` | Agent Traffic |
| `armada.messages.total` | `armada_messages_total` | Counter | `kind`, `outcome`, `urgency` | Agent Traffic |
| `armada.missions.active` | `armada_missions_active` | Gauge | `runtime` | Concurrency |
| `armada.missions.failed` | `armada_missions_failed_total` | Counter | none | Reliability |
| `armada.missions.gate_wait_seconds` | `armada_missions_gate_wait_seconds` | Histogram | `gate` | Concurrency |
| `armada.missions.queue_seconds` | `armada_missions_queue_seconds` | Histogram | `duty`, `root` | Concurrency, Pipeline Reliability |
| `armada.missions.runtime_exceeded` | `armada_missions_runtime_exceeded_total` | Counter | none | Reliability |
| `armada.missions.slot_wait_seconds` | `armada_missions_slot_wait_seconds` | Histogram | `gate_last`, `duty` | Concurrency, Fleet Operations |
| `armada.missions.starving` | `armada_missions_starving_total` | Counter | `gate` | Concurrency |
| `armada.missions.waiting` | `armada_missions_waiting` | Gauge | `gate` | Concurrency |
| `armada.notifications.attempts.total` | `armada_notifications_attempts_total` | Counter | `event`, `state` | Wakes and Triggers |
| `armada.org.depth` | `armada_org_depth` | Gauge | none | Organization |
| `armada.org.span` | `armada_org_span` | Histogram | none | Organization |
| `armada.plans.fit.total` | `armada_plans_fit_total` | Counter | `fits`, `result`, `where` | Captain Selection |
| `armada.plans.slices` | `armada_plans_slices` | Histogram | `where` | Captain Selection |
| `armada.proposals.total` | `armada_proposals_total` | Counter | `outcome` | Attention and Escalations |
| `armada.proposals.wait` | `armada_proposals_wait_seconds` | Histogram | `outcome` | Attention and Escalations |
| `armada.publish.approvals.total` | `armada_publish_approvals_total` | Counter | `kind`, `state` | Publishing |
| `armada.publish.attempts.total` | `armada_publish_attempts_total` | Counter | `outcome`, `registry` | Publishing |
| `armada.publish.blocked.total` | `armada_publish_blocked_total` | Counter | `condition` | Publishing |
| `armada.publish.confirm.duration` | `armada_publish_confirm_duration_seconds` | Histogram | `kind` | Publishing |
| `armada.publish.duration` | `armada_publish_duration_seconds` | Histogram | `outcome`, `registry` | Publishing |
| `armada.publish.intents.total` | `armada_publish_intents_total` | Counter | `kind`, `state` | Publishing |
| `armada.publish.keys.suspect.total` | `armada_publish_keys_suspect_total` | Counter | `kind` | Publishing |
| `armada.publish.outward.posts.total` | `armada_publish_outward_posts_total` | Counter | `kind`, `state` | Publishing |
| `armada.publish.probes.total` | `armada_publish_probes_total` | Counter | `answer`, `kind` | Publishing |
| `armada.publish.propagation.targets.total` | `armada_publish_propagation_targets_total` | Counter | `state` | Publishing |
| `armada.publish.propagation.updates.total` | `armada_publish_propagation_updates_total` | Counter | `outcome` | Publishing |
| `armada.publish.propagations.total` | `armada_publish_propagations_total` | Counter | none | Publishing |
| `armada.publish.releases.total` | `armada_publish_releases_total` | Counter | `dry_run`, `state` | Publishing |
| `armada.publish.settlements.total` | `armada_publish_settlements_total` | Counter | `settlement` | Publishing |
| `armada.publish.stages.total` | `armada_publish_stages_total` | Counter | `stage` | Publishing |
| `armada.publish.workflows.total` | `armada_publish_workflows_total` | Counter | `state` | Publishing |
| `armada.retunes.total` | `armada_retunes_total` | Counter | `class`, `origin`, `outcome` | Organization |
| `armada.reveals.total` | `armada_reveals_total` | Counter | `outcome`, `via`, `what` | Attention and Escalations |
| `armada.review.rounds` | `armada_review_rounds` | Histogram | none | Agent Traffic |
| `armada.reviews.overdue` | `armada_reviews_overdue_total` | Counter | none | Reliability |
| `armada.routing.choices.total` | `armada_routing_choices_total` | Counter | `outcome`, `size_band`, `source`, `tier` | Captain Selection |
| `armada.runtime_login.renewals` | `armada_runtime_login_renewals_total` | Counter | `runtime`, `result` | Runtime Logins |
| `armada.runtime_login.verifications` | `armada_runtime_login_verifications_total` | Counter | `result`, `runtime` | Runtime Logins |
| `armada.runtime_logins` | `armada_runtime_logins` | Gauge | `runtime`, `status` | Runtime Logins |
| `armada.selection.cooldowns` | `armada_selection_cooldowns_total` | Counter | `outcome` | Captain Selection |
| `armada.selection.decisions` | `armada_selection_decisions_total` | Counter | `mode`, `outcome`, `strategy`, `target_kind`, `trigger` | Captain Selection, Runtime Logins |
| `armada.selection.observe_divergence` | `armada_selection_observe_divergence_total` | Counter | `strategy` | Captain Selection |
| `armada.selection.persistence_failures` | `armada_selection_persistence_failures_total` | Counter | `stage` | Captain Selection |
| `armada.selection.reconciliation` | `armada_selection_reconciliation_total` | Counter | `outcome` | Captain Selection |
| `armada.selection.reservations` | `armada_selection_reservations` | Gauge | `state` | Captain Selection |
| `armada.selection.retention.deleted` | `armada_selection_retention_deleted_total` | Counter | none | Captain Selection |
| `armada.selection.stage.duration` | `armada_selection_stage_duration_seconds` | Histogram | `outcome`, `stage` | Captain Selection |
| `armada.selection.waits` | `armada_selection_waits_total` | Counter | `mode`, `reason` | Captain Selection |
| `armada.sessions.prompt_chars` | `armada_sessions_prompt_chars` | Histogram | `outcome`, `runtime` | Usage |
| `armada.sessions.turns.total` | `armada_sessions_turns_total` | Counter | `outcome`, `runtime` | Usage |
| `armada.stage_attempts.duration_seconds` | `armada_stage_attempts_duration_seconds` | Histogram | `disposition`, `duty`, `model`, `runtime` | Pipeline Reliability |
| `armada.stage_outcomes` | `armada_stage_outcomes_total` | Counter | `contract_repair`, `disposition`, `duty`, `failure_kind`, `model`, `runtime`, `runtime_failure_kind` | Pipeline Reliability |
| `armada.stage_repairs` | `armada_stage_repairs_total` | Counter | `duty`, `kind`, `model`, `runtime` | Pipeline Reliability |
| `armada.stage_tier_ups` | `armada_stage_tier_ups_total` | Counter | `duty`, `failure_kind`, `model`, `runtime` | Pipeline Reliability |
| `armada.storage.collection_duration` | `armada_storage_collection_duration_seconds` | Histogram | none | Storage |
| `armada.storage.collections` | `armada_storage_collections_total` | Counter | `outcome` | Storage |
| `armada.storage.observed_bytes` | `armada_storage_observed_bytes` | Gauge | `category` | Storage |
| `armada.storage.stage_duration` | `armada_storage_stage_duration_seconds` | Histogram | `stage` | Storage |
| `armada.tool_servers.probes.total` | `armada_tool_servers_probes_total` | Counter | `health` | Reliability |
| `armada.tools.calls.total` | `armada_tools_calls_total` | Counter | `outcome`, `source` | Reliability |
| `armada.trials.total` | `armada_trials_total` | Counter | `kind`, `outcome` | Organization |
| `armada.triggers.fires.total` | `armada_triggers_fires_total` | Counter | `kind`, `outcome` | Wakes and Triggers |
| `armada.turns.duration` | `armada_turns_duration_seconds` | Histogram | `kind`, `outcome` | Attention and Escalations |
| `armada.turns.queue_wait` | `armada_turns_queue_wait_seconds` | Histogram | `kind`, `outcome` | Attention and Escalations |
| `armada.turns.total` | `armada_turns_total` | Counter | `kind`, `outcome` | Attention and Escalations |
| `armada.usage.active` | `armada_usage_active` | Gauge | `operation` | Usage |
| `armada.usage.duration` | `armada_usage_duration_seconds` | Histogram | `operation`, `outcome`, `runtime` | Usage |
| `armada.usage.observation_age` | `armada_usage_observation_age_seconds` | Gauge | none | Usage |
| `armada.usage.observation_age_at_capture` | `armada_usage_observation_age_at_capture_seconds` | Histogram | none | Usage |
| `armada.usage.operations` | `armada_usage_operations_total` | Counter | `operation`, `outcome`, `runtime` | Usage |
| `armada.usage.retention.deleted` | `armada_usage_retention_deleted_total` | Counter | `kind` | Usage |
| `armada.vault.deliveries.total` | `armada_vault_deliveries_total` | Counter | `mode`, `run_kind` | Publishing |
| `armada.vault.grants.total` | `armada_vault_grants_total` | Counter | `act` | Publishing |
| `armada.vault.redactions.total` | `armada_vault_redactions_total` | Counter | `stream` | Publishing |
| `armada.vault.resolutions.total` | `armada_vault_resolutions_total` | Counter | `operation`, `outcome`, `provider` | Publishing |
| `armada.vault.secrets.expiring` | `armada_vault_secrets_expiring` | Gauge | `stage`, `window` | Publishing |
| `armada.vault.withheld.total` | `armada_vault_withheld_total` | Counter | `reason`, `run_kind` | Publishing |
| `armada.vessel_import.items` | `armada_vessel_import_items_total` | Counter | `outcome` | Fleet Operations |
| `armada.vessels.scaffolds.total` | `armada_vessels_scaffolds_total` | Counter | `outcome` | Organization |
| `armada.vessels.unlimited` | `armada_vessels_unlimited` | Gauge | none | Concurrency |
| `armada.vessels.voyage_slots_in_use` | `armada_vessels_voyage_slots_in_use` | Gauge | none | Concurrency |
| `armada.vessels.voyage_slots_total` | `armada_vessels_voyage_slots_total` | Gauge | none | Concurrency |
| `armada.wakes.interval` | `armada_wakes_interval_seconds` | Histogram | `outcome` | Wakes and Triggers |
| `armada.wakes.lag` | `armada_wakes_lag_seconds` | Histogram | `source` | Wakes and Triggers |
| `armada.wakes.total` | `armada_wakes_total` | Counter | `outcome`, `source` | Attention and Escalations, Wakes and Triggers |
| `armada.websocket.commands.duration` | `armada_websocket_commands_duration_seconds` | Histogram | `command`, `outcome` | Reliability |
| `armada.websocket.commands.total` | `armada_websocket_commands_total` | Counter | `command`, `outcome` | Reliability |
| `armada.workspaces.created.total` | `armada_workspaces_created_total` | Counter | `kind` | Storage |

### Mission wait time

Each time admission is attempted for a Pending mission, Armada records the gate it stopped at in
`mission_wait_intervals`. One interval stays open per mission. It closes when the gate changes, when the mission is
assigned, or when it leaves Pending (the health tick closes waits for missions cancelled or deleted elsewhere). Gates
are only observed when admission runs, so timings are accurate to one scheduler tick (`HeartbeatIntervalSeconds`)
plus direct dispatch calls. At Admiral startup, intervals the previous process left open end at the restart time with
detail `admiral restart`; the next evaluation opens fresh ones. A mission's `ReadyUtc` is its first capacity-gate
observation (voyage, mission, branch, global, captain, endpoint, runtime or placement slot), or its assignment time
when it was admitted on first sight. `AssignedUtc` is stamped at assignment.

Prometheus carries fleet-wide series only. Per-vessel and per-mission numbers come from the REST API (and the matching
MCP tools): `GET /api/v1/missions/{id}/waits`, `GET /api/v1/vessels/{id}/concurrency` (slots, waiting missions and
24 h / 7 d slot wait percentiles) and `GET /api/v1/metrics/concurrency` (wait by gate in time buckets, filterable by
vessel or by the captain that took the waiting missions). See
[REST_API.md](REST_API.md#v130-mission-tree-waits-and-concurrency).

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_missions_slot_wait_seconds` | histogram | `gate_last`, `duty` | Assignment minus `ReadyUtc`; `gate_last` is the last capacity gate, or `None` |
| `armada_missions_queue_seconds` | histogram | `duty`, `root` (2.0.0: the kind of the lineage root, or `none`) | Time Pending before assignment (from creation, or from the first wait after a re-pend) |
| `armada_missions_gate_wait_seconds` | histogram | `gate` | One observation per closed interval |
| `armada_admission_lock_wait_seconds` | histogram | `lock` (`vessel`, `capacity`) | Time to acquire an admission lock |
| `armada_admission_lock_timeouts_total` | counter | `gate` (`vessel`, `capacity`) | Admission lock waits that timed out |
| `armada_missions_starving_total` | counter | `gate` | Missions waiting longer than `Concurrency.StarvationWarningMinutes`, once per wait; also a `mission.starving` event |
| `armada_workspaces_created_total` | counter | `kind` | Scratch workspaces created: `Mission`, `Persistent`, or `Ephemeral` for a mission of workspace kind None (2.0.0) |
| `armada_artifacts_stored_total` | counter | `origin` | Artifacts stored, by origin (`Mission`, `Turn`, `A2A`, `Person`) (2.0.0) |
| `armada_artifacts_bytes_total` | counter | `origin` | Bytes of artifacts stored (2.0.0) |
| `armada_artifacts_refused_total` | counter | `reason` | Artifact writes refused: `SecretInContent` or `StorageLimitExceeded` (2.0.0) |
| `armada_missions_waiting` | gauge | `gate` | Pending missions by current gate |
| `armada_missions_active` | gauge | `runtime` | Missions holding captain slots |
| `armada_captains_slots_in_use` / `armada_captains_slots_total` | gauges | `runtime` | Occupied and configured captain slots (inactive captains count 0) |
| `armada_vessels_voyage_slots_in_use` / `armada_vessels_voyage_slots_total` | gauges | none | Summed over vessels with a voyage limit |
| `armada_vault_resolutions_total` | counter | `operation` (`resolve`, `check`), `provider`, `outcome` | Secret references the Admiral resolved or checked, by how it ended (`Available`, `NotFound`, `AccessDenied`, ...). Each also makes a `vault.resolve` or `vault.check` span with the secret's name, its provider and the state, never a value (2.0.0) |
| `armada_vault_deliveries_total` | counter | `mode`, `run_kind` | Secrets handed to runs. Handing one run its secrets makes a `vault.deliver` span with their names, the run and the Harbor (2.0.0) |
| `armada_vault_withheld_total` | counter | `reason`, `run_kind` | Granted secrets that a run was not handed (2.0.0) |
| `armada_vault_grants_total` | counter | `act` (`granted`, `passed_down`, `revoked`) | Acts on secret grants (2.0.0) |
| `armada_vault_secrets_expiring` | gauge | `stage` (`Notice`, `Urgent`, `Expired`), `window` (`expired`, `3d`, `7d`, `30d`, `later`) | Secrets close to their expiry. `stage` follows the life of the secret: a quarter of it left, three days left, or past it. `window` is the time left (2.0.0) |
| `armada_vault_redactions_total` | counter | `stream` (`log`, `event`, `handoff`, `message`, `artifact`, `a2a`, `blackbox`) | Texts that a delivered secret was found in and removed from, by where they went (2.0.0). A steady rate means that a tool prints a secret |
| `armada_vessels_unlimited` | gauge | none | Vessels with no voyage limit |

Wait histograms use buckets of 1, 5, 15, 30, 60, 120, 300, 600, 1800, 3600 and 7200 seconds. Gauges read a snapshot the
concurrency monitor refreshes each health tick; scraping never queries the database. `duty` is the
duty of the mission's employee, as for the stage metrics above. A mission that names no employee counts as `Build`.
Per-vessel, per-captain and per-mission waits are served by the REST API, not Prometheus labels.

Example alerts:

```yaml
- alert: ArmadaConcurrencyLimitViolation
  expr: increase(armada_concurrency_limit_violations_total{cause="unexpected"}[15m]) > 0
  labels: { severity: warning }
  annotations: { summary: "A capacity limit was exceeded without an observed limit reduction" }
- alert: ArmadaSlotWaitHigh
  expr: histogram_quantile(0.95, sum by (le) (rate(armada_missions_slot_wait_seconds_bucket[1h]))) > 1800
  for: 1h
  labels: { severity: info }
  annotations: { summary: "Missions wait more than 30 minutes for a slot at p95; add captain slots or raise vessel limits" }
```

Two histograms cover the slow paths: `armada_fleet_action_target_duration_seconds` (label `kind`) and
`armada_health_criterion_duration_seconds` (label `criterion`). Labels stay low-cardinality on purpose:
vessel IDs, paths, and shell commands never appear in metric labels. Health evaluations also emit spans from the
`Armada` activity source, one root span per evaluation job with a `stage:<Criterion>` child per
criterion.

The pipeline also subscribes to the `Watson` (web server), `Microsoft.AspNetCore.Hosting`, and `System.Net.Http`
meters, so whichever of those emit are exported alongside these.

### Organization

Added in 2.0.0. The numbers cover every tenant. The health check counts the employees at most once a minute, in three
queries that return groups and not rows per employee, and a scrape reads the last count.

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_employees_count` | gauge | `status` (`Active`, `Frozen`, `Retired`), `kind` | Employees. All twelve combinations are reported, also when they are 0 |
| `armada_org_depth` | gauge | none | Levels below the root in the deepest organization. 0 means that nobody has a manager |
| `armada_org_span` | histogram | none | Direct reports per manager. Each count adds one value for every manager |

`kind` is the first of these that fits: `executive` (has an office), `remote` (runs in another system), `manager` (someone
reports to it) and `contributor`. Retired employees count in `armada_employees_count` only.

Every count adds the managers again to `armada_org_span`, so its totals grow with time. Read it over a window. This is the
median number of direct reports:

```promql
histogram_quantile(0.5, sum by (le) (rate(armada_org_span_bucket[15m])))
```

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_retunes_total` | counter | `origin`, `class`, `outcome` | Retunes. `origin` is `person`, `person_directed` or `self_initiated`; `class` is the first class the retune touches; `outcome` is `activated`, `trial` (a trial or shadow run started), `rolled_back` or `refused` |
| `armada_trials_total` | counter | `kind`, `outcome` | Trials (`kind=trial`) and shadow runs (`kind=shadow`) that ended. `outcome` is `better`, `worse`, `inconclusive` or `stopped` |
| `armada_directory_lookups_total` | counter | `actor`, `outcome` | Directory searches (REST, MCP `find_employees`, the socket). `actor` is `person` or `employee` (an employee's run); `outcome` is `found` or `none` |

Hires, assignments and the guards of the organization (`tree_depth`, `span`, `headcount`, `hire_rate`, `retune_interval`,
`retune_oscillation`, `shadow_replays`) are counted by `armada_hires_total`, `armada_assignments_total` and
`armada_guards_trips_total` in [Turns, decisions and guards](#turns-decisions-and-guards).

The "Armada Organization" dashboard shows headcount, depth and span, with hires, retunes, trials, assignments, directory
lookups and the guard trips of hiring and retuning. Employee names never appear in a metric; the organization chart is in
the product.

### Peers and remote employees

Added in 2.0.0. Peer names, employee names and endpoints never appear in a metric.

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_a2a_peer_tasks_total` | counter | `outcome` (`admitted`, `out_of_scope`, `rate_limited`, `other`) | Tasks peers asked to send, by what Armada decided |
| `armada_a2a_auth_failures_total` | counter | `direction`, `reason` | Credentials that were refused: a wrong, suspended or removed one |
| `armada_a2a_remote_tasks_total` | counter | `protocol` (`A2A`, `ArmadaHttp`), `state` | Tasks sent to remote employees, by how they ended |
| `armada_a2a_remote_task_duration_seconds` | histogram | `protocol`, `state` | How long a task sent to a remote employee took, to its end |
| `armada_a2a_cards_fetches_total` | counter | `direction`, `reason` | Reads of Agent Cards. `inbound` is a read of a card of this Armada, by anyone (`public`) or with a credential (`tenant`). `outbound` is a read of a remote card: `unchanged`, `changed`, `refused` (a signature that does not verify) or `failed` |

The alert `ArmadaA2AAuthenticationFailures` fires when more than 20 credentials are refused in 15 minutes for 5 minutes:
a peer with an old credential, or someone guessing. The "Armada A2A" dashboard shows these series and those of the A2A
server. Many `rate_limited` outcomes mean a peer's rates or the tenant's `MaxPeerTasksPerHour` are too low for what it sends.

### Inboxes and notifications

Added in 2.0.0. Labels hold kinds and outcomes, never an employee or an endpoint.

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_inbox_depth` | histogram | none | Items waiting in an employee's inbox when a run takes its items |
| `armada_inbox_redeliveries_total` | counter | none | Items a failed run returned for redelivery |
| `armada_inbox_items_total` | counter | `kind`, `urgency`, `outcome` (`delivered`, `expired`, `refused`) | Inbox items handed to a run, expired unread, or refused |
| `armada_inbox_delivery_lag_seconds` | histogram | `kind`, `urgency` | Time from filing an inbox item to handing it to a run |
| `armada_notifications_attempts_total` | counter | `event`, `state` (`Delivered`, `Failed`, `Pending`) | Attempts to deliver to a notification endpoint; `Pending` is an attempt that will be retried |

See [REPORTS_AND_BRIEFS.md](REPORTS_AND_BRIEFS.md) and [NOTIFICATIONS.md](NOTIFICATIONS.md).

### WebSocket commands

Added in 2.0.0. Clients run commands over the socket, and each command calls the REST route it maps to.

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_websocket_commands_total` | counter | `command`, `outcome` | Commands answered, or dropped because the socket closed |
| `armada_websocket_commands_duration_seconds` | histogram | `command`, `outcome` | Time from reading the command to its reply, with the route's own time in it |

`command` is a name from the [command list](WEBSOCKET_API.md). An unknown name, a removed one and a message that cannot be
read all count as `Other`, so a client cannot add label values. `outcome` is one of four:

| `outcome` | When |
|---|---|
| `Succeeded` | The reply was `command.result` |
| `Refused` | The request was at fault: an unknown command, a bad argument, no permission, no such entity, a conflict or too many requests |
| `Failed` | The server was at fault: an internal error, a timeout or something that was not available |
| `Cancelled` | The socket closed before the reply was ready |

The "Armada Reliability" dashboard shows both. This is the rate of failed commands:

```promql
sum by (command) (rate(armada_websocket_commands_total{outcome="Failed"}[5m]))
```

### Turns, decisions and guards

Added in 2.0.0. No id, name, reason or message text is ever a label. A value that Armada does not know counts as `Other`.

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_turns_total` | counter | `kind`, `outcome` | Turns that ended. `kind` is `office` (a conversation), `management` (a manager acting on its team), `consult` or `wake` |
| `armada_turns_duration_seconds`, `armada_turns_queue_wait_seconds` | histogram | `kind`, `outcome` | Time a turn ran, and time it waited before it started |
| `armada_authority_decisions_total` | counter | `result`, `class`, `actor` | Answers of the authority check. A preview is not counted. `taken_on` is a manager that took on a request from below (`act_for_team`) |
| `armada_proposals_total`, `armada_proposals_wait_seconds` | counter, histogram | `outcome` | Proposals that ended, and how long they waited |
| `armada_approvals_total` | counter | `kind`, `via` | Approvals. `via` is `session` for a person in a client and `harness` for a person's harness |
| `armada_reveals_total` | counter | `what`, `via`, `outcome` | Attempts to read a stored credential (`what=credential`) or a vault secret (`what=secret`) back |
| `armada_tools_calls_total` | counter | `source`, `outcome` | Tool calls. `source` is `armada` for Armada's own MCP tools and `tool_server` for a [tool server](TOOL_SERVERS.md) a conversation turn used; `outcome` is `ok` or `error` |
| `armada_tool_servers_probes_total` | counter | `health` | Probes of tool servers: `healthy`, `unhealthy` or `not_probed` |
| `armada_publish_propagations_total`, `armada_publish_propagation_targets_total` | counter | `state` (targets) | Propagations opened by releases, and the repositories in them by the state they started in ([PUBLISHING.md](PUBLISHING.md)) |
| `armada_publish_outward_posts_total` | counter | `kind`, `state` | Outward posts: `Posted`, `Failed` or `Unconfirmed`. Any `Unconfirmed` post needs a look on GitHub |
| `armada_publish_workflows_total` | counter | `state` | Releases published by a workflow, when started and when ended |
| `armada_publish_releases_total`, `armada_publish_stages_total` | counter | `state`, `dry_run`; `stage` | Release pipelines that ended, and the stages they entered ([PUBLISHING.md](PUBLISHING.md)) |
| `armada_publish_blocked_total` | counter | `condition` | Publishes refused, by the condition that did not hold |
| `armada_publish_attempts_total`, `armada_publish_duration_seconds` | counter, histogram | `registry`, `outcome` | Packages a release tried to publish, and the time from the push to its outcome. `outcome` is `published`, `already_published` (the registry held the same content), `verification_failed` (it holds other content), `failed` (the push did not finish; the registry is asked what it took) or `dry_run` |
| `armada_publish_propagation_updates_total` | counter | `outcome` | Repositories a propagation finished with |
| `armada_publish_intents_total`, `armada_publish_settlements_total` | counter | `kind`, `state`; `settlement` | Claims on a version by the state they reached, and what a registry's answer meant for a push that had stopped |
| `armada_publish_probes_total`, `armada_publish_confirm_duration_seconds` | counter, histogram | `kind`, `answer`; none | Questions to registries, and the time from a push until the registry serves it with the right digest |
| `armada_publish_approvals_total` | counter | `kind`, `state` | Version and withdrawal cards answered or closed |
| `armada_publish_keys_suspect_total` | counter | none | Registry keys a registry refused during a publish |
| `armada_vault_deliveries_total`, `armada_vault_withheld_total`, `armada_vault_grants_total` | counter | `mode`, `run_kind`; `reason`, `run_kind`; `act` | Secrets handed to runs, granted secrets that were withheld, and grants made, passed down or revoked |
| `armada_elevations_total` | counter | `client`, `outcome` | Attempts to elevate a session |
| `armada_attention_items_total`, `armada_attention_wait_seconds` | counter, histogram | `kind`, `outcome` | Items a person answered, and how long they waited |
| `armada_attention_open` | gauge | `kind` | Items that wait for a person |
| `armada_guards_trips_total` | counter | `guard`, `action` | Guards that tripped, one label per guard of [Guards](GUARDS.md#the-guards) in snake case. `action` is what the guard did: `refused`, `frozen`, `escalated` (to a manager or a person), `skipped`, `stopped` or `returned`. `budget` is a [budget](BUDGETS.md) that was used up, with the action `warned` or `frozen` |
| `armada_assignments_total` | counter | `outcome` | Work a manager assigned with `assign_work`. `outcome` is `accepted` or `refused` when it is assigned, and `completed` or `failed` when its task ends |
| `armada_chat_received_total`, `armada_chat_received_delay_seconds` | counter, histogram | `provider`, `outcome` | Messages from [chat services](CHAT.md), and the time from the arrival of one until Armada had taken it up. `provider` is `slack` or `teams`; `outcome` is `handled`, `ignored` (nothing answers in that channel) or `refused` (the person may not write there, or a freeze held) |
| `armada_chat_posts_total`, `armada_chat_posts_delay_seconds` | counter, histogram | `provider`, `outcome` | Posts, and the time from queueing one until the service took it. `outcome` is `sent` or `undelivered` |
| `armada_chat_failures_total` | counter | `provider`, `part`, `code` | Failures of a `connection` (each attempt), a `post` that was given up, or a `call` of Teams that did not pass the check. A `code` that [CHAT.md](CHAT.md#when-a-connection-does-not-work) does not list is `Other` |
| `armada_chat_wakes_total` | counter | `provider` | Messages that started a turn of an employee |
| `armada_consults_total` | counter | `outcome` | Questions an employee asked another. `outcome` is `answered` (inside the call), `ticketed` (answered later), `timed_out`, `refused` or `failed` |
| `armada_consults_duration_seconds` | histogram | `outcome` | Time from a question to its answer, or to the end of a consult without one |
| `armada_messages_total` | counter | `kind`, `urgency`, `outcome` | Messages to employees, per recipient. `kind` is the sender, `employee` or `person`; `outcome` is `delivered` (a turn took it up) or `refused` |
| `armada_messages_delivery_lag_seconds` | histogram | `kind`, `urgency`, `outcome` | Time from sending a message to the turn that took it up |
| `armada_escalations_total` | counter | `kind`, `level`, `outcome` | Steps of escalations. `kind` is `blocking` or `question`, `level` who holds it |
| `armada_escalations_time_to_answer_seconds` | histogram | `kind`, `level`, `outcome` | Time from raising an escalation to its answer |
| `armada_escalations_open` | gauge | none | Escalations that wait for an answer |
| `armada_disputes_total` | counter | `outcome` | Disputes opened, and how they ended |
| `armada_a2a_requests_total`, `armada_a2a_request_duration_seconds` | counter, histogram | `direction`, `binding`, `method`, `outcome` | A2A requests and the time they took; a stream is timed to its first event, and a task sent to a remote employee to its end. `outcome` is `ok`, `refused` or `failed` ([A2A_API.md](A2A_API.md)) |
| `armada_a2a_tasks_total`, `armada_a2a_tasks_active` | counter, gauge | `direction`, `state` | A2A tasks by the states they reached (`accepted` and `rejected` when asked for), and those that have not ended by their state now |
| `armada_a2a_push_deliveries_total` | counter | `outcome` | Push notification attempts: `succeeded`, `retrying` or `abandoned` |
| `armada_assignments_fan_outs_total` | counter | `join`, `state` | Fan-outs that closed. `join` is `all`, `any` or `quorum`; `state` is `met`, `failed` or `timed_out` |
| `armada_guards_frozen_lineages` | gauge | none | Lineages a guard froze and nobody released |
| `armada_guards_release_duration_seconds` | histogram | none | Time from a guard's freeze to its release |
| `armada_freezes_total`, `armada_freezes_active` | counter, gauge | `scope`, `origin` | Freezes placed, and freezes in force |
| `armada_hires_total` | counter | `origin`, `outcome` | Hires. `origin` is `person` or `executive`; `outcome` is `created`, `requested` (a hire request) or `refused` |
| `armada_vessels_scaffolds_total` | counter | `outcome` | New repositories asked for: `registered`, `scaffolding` (a mission writes it first), `proposed` or `refused` |
| `armada_lineages_open` | gauge | `root` | Lineages that are not closed |
| `armada_lineages_frozen_longest_seconds` | gauge | none | How long the oldest freeze on a lineage has held, by a guard or a person; 0 when none does |
| `armada_lineages_closed_total` | counter | `root`, `outcome` | Lineages closed. `outcome` is `finished` or `closed_by_person` |
| `armada_lineages_hops`, `armada_lineages_work_items`, `armada_lineages_duration_seconds` | histogram | `root` | Size and length of a lineage, recorded when it closes |
| `armada_memory_writes_total` | counter | `scope`, `origin` | Memory writes. `scope` is `Tenant`, `Employee`, `Team` or `Organization`; `origin` is `person`, `run` or `lesson` |
| `armada_memory_injected_tokens` | histogram | `scope`, `origin` | Estimated tokens (characters / 4) of pinned notes placed in a prompt; `origin` is `mission` or `turn` |
| `armada_sessions_turns_total`, `armada_sessions_prompt_chars` | counter, histogram | `outcome`, `runtime` | Conversation turns and their prompt length. `outcome` is `resumed` (continued the last turn's session), `fresh`, or `fell_back` (could not continue it and ran fresh) |
| `armada_triggers_fires_total` | counter | `kind`, `outcome` | Deliveries triggers received. `kind` is `webhook`, `event`, `github` or `chat`; `outcome` is `accepted`, `bad_signature`, `replayed`, `too_large`, `rate_limited`, `disabled` or `ignored` ([TRIGGERS.md](TRIGGERS.md)) |

The gauges are counted by the health check, at most once a minute. "Armada Attention and Escalations", "Armada Guards and
Freezes" and "Armada Organization" show these series, "Armada Agent Traffic" those of consults, messages and findings, and
"Armada A2A" those of A2A.

### Findings and reviews

Added in 2.0.0. No id, name or text is ever a label.

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_findings_total` | counter | `severity`, `target` | Findings raised. `target` is what they are about, such as `change` or `plan` |
| `armada_findings_dispositions_total` | counter | `disposition`, `verification` | Answers, counted with `verification` `pending` when they are given and again with `verified` or `reopened` when the author checks them |
| `armada_findings_time_to_disposition_seconds` | histogram | `disposition`, `verification` | Time from a finding being raised to its first answer |
| `armada_review_rounds` | histogram | none | Review rounds a piece of work took until it passed |

A reviewer's precision is not a metric. Each finding stores `Upheld`: true when its addressee fixed or deferred it, or when a
dispute over it was decided for its author. Precision is the upheld findings over the findings raised.

Detection, which is how many defects a reviewer catches, is not a metric either. It needs changes whose defects are known, so it is
counted from the stored reviews of seeded changes (`review_detections`): seeded defects reported over seeded defects present. Both
measures, with their counts and intervals, are in `GET /api/v1/employees/{id}/track-record`. See
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#do-the-reviewers-catch-defects).

### Traces

Armada gives each [lineage](LINEAGE.md) one trace. One trace id runs from the message, wake, trigger or inbound task that
opened the work to the release that published it, across every turn, mission, Harbor and peer in between. The traces go to
the OTLP endpoint; the Docker stack keeps them in Tempo. Without an OTLP endpoint there are no spans, and no trace context
is sent anywhere.

The root span `armada.lineage` is written and closed as soon as the lineage opens. Work that stays open for days
therefore holds no span open: what follows attaches to the closed root. These are its children, or children of one
another:

| Span | From | To |
|---|---|---|
| `armada.turn` | The turn runs | It ends. `armada.turn.kind` is `office`, `management`, `consult` or `wake` |
| `armada.authority.decision` | A run asks whether it may | The answer |
| `armada.tool.call` | A captain calls a tool of Armada's MCP server | The answer. It joins the turn or stage of the run by the run token that made the call |
| `armada.mission.dispatch`, `armada.mission.selection` | A mission is launched, and a captain is chosen for it | Done, or not |
| `armada.mission.stage` | The captain process of a stage starts | It exits |
| `armada.stage.check` | A check of a stage starts | Its result |
| `armada.consult`, `armada.message.delivery` | A question or message is sent | It is answered, or taken up |
| `armada.escalation.wait` | An escalation is raised | It is answered. The span is written then, so a long wait holds nothing open |
| `armada.landing` | A mission starts to land | It landed, or not |
| `armada.notification.send` | A webhook is sent | Its answer |
| `armada.a2a.request`, `armada.a2a.remote_task` | An A2A request arrives; a task goes to a remote employee | The answer, or the first event of a stream; the end of the task |
| `armada.publish.*` | A stage of a release, a push or a propagation starts | It ends |

A lineage that another caused joins the trace of the first. A standing order or a trigger starts its own trace, with a link
to what set it up, so a year of nightly wakes is not one trace. A span that nothing closed, because its process is gone, is
closed after 12 hours.

#### How the trace crosses processes

| To | Carries it |
|---|---|
| A captain process, here or on a Harbor | The environment variable `TRACEPARENT` (W3C trace context). A runtime that reads it adds its own spans. A `TRACEPARENT` of the Admiral's own environment is never passed on |
| A Harbor | `TraceParent` on every launch and job message; the answers carry it back |
| A peer or a remote employee, and their calls here | The HTTP header `traceparent`, in both directions |
| A push notification or webhook endpoint | `traceparent` of the work it tells about |
| A signed [trigger](TRIGGERS.md) | `traceparent` of the caller, which the lineage then continues. A request whose signature is wrong starts nothing |

Spans carry ids (`armada.lineage.id`, `armada.employee.id`, `armada.mission.id`, `armada.turn.id`, `armada.duty`), names and
outcomes. They never carry a prompt, a message, the arguments of a tool or the value of a secret.

### Lineage in logs

A log line written inside a run has these fields, in every component:

| Field | Holds |
|---|---|
| `armada.lineage.id` | The lineage |
| `armada.employee.id` | The employee that runs |
| `armada.mission.id` | The mission, when the run is one |
| `armada.turn.id` | The turn, when the run is one |
| `armada.duty` | What the employee does in the run |

They are structured metadata, not Loki labels: the labels are the service, the level and the component. Loki writes the
dots as underscores:

```logql
{service_name="armada"} | armada_lineage_id="lin_..."
```

An administrator finds this query, and the trace, as links on the page of each lineage in the dashboard.

### Alert rules

The stack evaluates `docker/armada/observability/prometheus-rules.yml`. [ALERTS.md](ALERTS.md) describes every rule, how to be
notified, and the alerts Armada shows to the owners of an organization.

## Docker stack

`docker/armada/compose.yaml` includes a ready-to-run observability stack:

- **otel-collector** receives OTLP from the Admiral and exports metrics, traces and logs.
- **prometheus** (loopback port `9090`) scrapes `otel-collector:9465` and evaluates the alert rules.
- **tempo** (loopback port `3200`) retains traces.
- **loki** (loopback port `3100`) receives background logs through the collector.
- **grafana** (loopback port `3001`, username `admin`, configured password) includes
  Prometheus, Loki and Tempo datasources and the Reliability, Fleet Operations,
  Pipeline Reliability, Storage, Usage, Captain Selection, Concurrency, Runtime Logins,
  Attention and Escalations, Agent Traffic, Guards and Freezes, Organization, Wakes and
  Triggers, Publishing, and A2A dashboards.
- **alertmanager** is commented out. [ALERTS.md](ALERTS.md#be-notified) says how to turn it on.

Bring everything up with:

```bash
cd docker/armada
export ARMADA_INITIAL_ADMIN_PASSWORD='choose-a-password'
export ARMADA_GRAFANA_ADMIN_PASSWORD='choose-another-password'
docker compose up -d
```

The two passwords can also live in `docker/armada/.env`, which works the same on Windows. A first start needs the master
key and, on Linux, directory ownership as well: [DOCKER.md](DOCKER.md#quick-start) has every step for both.

Open Grafana at http://127.0.0.1:3001 -> Dashboards -> Armada -> "Armada Usage".

Config files live under `docker/armada/observability/`:

- `prometheus.yml`: scrape config
- `prometheus-rules.yml`: alert rules
- `alertmanager.yml`: receivers of the optional Alertmanager
- `otel-collector.yaml`: OTLP receivers (4317 gRPC, 4318 HTTP) and exporters to Prometheus, Tempo and Loki
- `tempo.yaml`: Tempo config
- `loki-config.yaml`: single-binary Loki config
- `grafana/provisioning/`: datasource and dashboard providers
- `grafana/dashboards/armada-reliability.json`: the reliability dashboard
- `grafana/dashboards/armada-pipeline-reliability.json`: pipeline reliability per model and duty: completion rate, failure kinds, runtime failure kinds, repairs, tier-ups, dispatch latency and attempt duration (filter by model and duty)
- `grafana/dashboards/armada-fleet-operations.json`: fleet actions, vessel health, and vessel import
- `grafana/dashboards/armada-usage.json`: usage capture operations
- `grafana/dashboards/armada-captain-selection.json`: captain selection, admission and reservations
- `grafana/dashboards/armada-concurrency.json`: slot wait, waits by gate, slot utilization, admission locks and limit violations
- `grafana/dashboards/armada-wakes.json`: wakes by outcome and source, wake lag and interval, trigger deliveries, inbox items
- `grafana/dashboards/armada-organization.json`: headcount, depth and span, hires, retunes, trials, assignments, directory lookups and the guard trips of hiring and retuning
- `grafana/dashboards/armada-attention.json`: what waits for a person, answers and decisions with the time they took, elevations and reveals, and turns
- `grafana/dashboards/armada-guards.json`: guard trips, freezes and the time to release them, and lineages
- `grafana/dashboards/armada-agent-traffic.json`: consults, messages, findings, disputes, fan-outs and memory
- `grafana/dashboards/armada-a2a.json`: A2A requests, cards, tasks in and out, refused credentials, push notifications and chains stopped at the hop limit
- `grafana/dashboards/armada-publishing.json`: keys close to their expiry, releases and their stages, refused publishes, publish intents and what became of stopped pushes, answers of registries, secrets handed to runs, and outward posts
- `grafana/dashboards/armada-storage.json`: file bytes, database allocation and storage collections
- `grafana/dashboards/armada-runtime-logins.json`: logins by runtime and status, signed-out or expired logins, verifications by result, login cooldowns, and selections by strategy and by target kind

## Local (non-Docker) use

Set `telemetry.enabled` to `true` in your `settings.json` and leave `prometheusEnabled` on. The Admiral
serves metrics at `http://localhost:9464/metrics`; point any Prometheus at that target.

## Usage operations

The Usage dashboard (`/d/armada-usage`) distinguishes scheduling, queued work,
host execution, provider reads, parsing, storage, queries and retention. Its
`Armada` meter uses only operation, runtime, outcome and retention kind labels;
account, captain, tenant and host IDs and arbitrary errors are excluded.

| Instrument | Meaning |
|---|---|
| `armada.usage.operations` | Operation count by bounded outcome |
| `armada.usage.duration` (seconds) | Stage duration, including queued work |
| `armada.usage.active` | Active operation depth; queued/host operations distinguish waiting and execution |
| `armada.usage.observation_age` (seconds) | Increasing age of the most recently committed observation in this process; absent until the first observation |
| `armada.usage.observation_age_at_capture` (seconds) | Distribution of observation age when persisted |
| `armada.usage.retention.deleted` | Raw, rollup and inactive metadata rows removed |

The aggregate age gauge is a process health signal, not a per-account freshness
claim. Per-account observation age remains in product history. Spans use the
existing Armada ActivitySource and propagate only W3C trace context to the host
request. A host needs its own configured exporter to deliver its provider spans.
Telemetry listener/export failures cannot fail capture or dispatch. The server
also subscribes to Watson's activity source; no duplicate HTTP counters are added.

The bundled compose files send OTLP to `otel-collector:4317`. The collector
exports metrics on its private `9465` endpoint for Prometheus, traces to Tempo,
and background logs through Loki's OTLP endpoint. Direct Admiral Prometheus/Loki
exports are disabled in the bundled settings to avoid duplicate series and logs.
Existing standalone installations can keep their direct exporters.

Set both `ARMADA_INITIAL_ADMIN_PASSWORD` and `ARMADA_GRAFANA_ADMIN_PASSWORD`
before starting compose. Grafana uses username `admin` and the configured password;
there is no shipped shared Grafana password. Prometheus, Grafana, Loki and Tempo
published ports bind to 127.0.0.1. Collector ingestion and scraping stay inside the
compose network. Use a tunnel or authenticated reverse proxy for remote access.
Configuration mounts are read-only and image versions are pinned. The collector's
health extension is available on its private 13133 port; Tempo readiness is `/ready`.

The dashboard home page's External services card links administrators to the Usage
operations dashboard, Prometheus and Tempo. Browser URLs default to the browser's
hostname on ports 3001, 9090 and 3200. Set `VITE_GRAFANA_URL`,
`VITE_PROMETHEUS_URL` and `VITE_TEMPO_URL` at frontend build time for reverse-proxy
or remote installations; these are public URLs, never credential fields.

## Captain selection

The Captain Selection dashboard (`/d/armada-captain-selection`) shows decisions by
mode and outcome, new waiting states by reason, how often Observe would have chosen
a different captain than actual routing, stage latency, admission transaction
outcomes, reservations by state, reconciliation and provider cooldown outcomes,
ledger persistence failures, history retention, and (2.0.0) work attempts by tier and
the first-pass rate by size band. The External services card on
the dashboard home page links to it next to the Usage dashboard.

| Instrument | Labels | Meaning |
|---|---|---|
| `armada.selection.decisions` | `mode`, `outcome`, `trigger`, `target_kind`, `strategy` | Recorded decisions: Admitted, or a materially new Waiting state (not every dispatch cycle). `target_kind` (1.6.0) is the captain target kind the decision honored (`Captain`, `Login`, `Runtime`, or `None`); `strategy` is the effective strategy (`FirstAvailable`, `MostRemainingAllowance`, `MostUsedAllowance`) |
| `armada.selection.waits` | `mode`, `reason` | New waiting states by semantic reason code |
| `armada.selection.observe_divergence` | `strategy` | Observe admissions where the configured strategy would have chosen another captain |
| `armada.selection.stage.duration` (seconds) | `stage`, `outcome` | `evidence`, `evaluation`, `transaction`, `reconcile` and `retention` stages. Transaction outcomes are Admitted, Conflict, Replayed and Error |
| `armada.selection.reservations` | `state` | Reservation rows by lifecycle state, refreshed by the reconciler each health tick |
| `armada.selection.reconciliation` | `outcome` | Rows Settled, Unsettled, Uncertain, Released or Unchanged per reconciler pass |
| `armada.selection.cooldowns` | `outcome` | Provider usage-limit exits: Recorded, Ignored or Unattributed |
| `armada.selection.persistence_failures` | `stage` | Evidence, History or Admission ledger operations that could not be confirmed; the mission waits and no process starts |
| `armada.selection.retention.deleted` | none | Decisions removed by `UsageSelection.DecisionRetentionDays` |

Labels are fixed semantic codes. A value that is not a PascalCase code (free text,
identifiers, provider messages) is reported as `Other`, so tenant, user, captain,
mission, account, snapshot and model values never become labels. Each stage also
emits a `selection.<stage>` span on the `Armada` activity source with the mission
ID as a span attribute and an error status when the stage did not finish.
Evidence and evaluation stages include read-only previews.

Counters reset when the Admiral restarts; the durable decision ledger remains the
audit record. A failing listener or exporter cannot fail selection or admission,
while a failed ledger write still keeps the mission waiting.

History retention runs with the other data-expiry work, about every 100 health
ticks, on every database provider. It removes at most 20 batches of 500 decisions
per pass and keeps decisions that still hold an active, unsettled or uncertain
reservation or whose mission is pending or running.

## Wakes

Wakes of standing orders (2.0.0, [STANDING_ORDERS.md](STANDING_ORDERS.md)) ride the `Armada` meter.

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_wakes_total` | counter | `source`, `outcome` | Wakes that ended |
| `armada_wakes_lag_seconds` | histogram | `source` | From the instant a wake was due to the start of its turn or dispatch |
| `armada_wakes_interval_seconds` | histogram | `outcome` | The interval a scheduled wake was planned with |

The Grafana dashboard "Armada Wakes and Triggers" (`armada-wakes.json`, `/d/armada-wakes`) shows wakes by outcome and
source, their lag and interval, trigger deliveries, and inbox items. "Armada Attention and Escalations" has two panels on
the wakes that needed a person. The alert `ArmadaWakesLate` in `prometheus-rules.yml` fires when one wake in twenty starts
more than a minute late for ten minutes.

## Runtime logins

Runtime login instruments (1.6.0) ride the same `Armada` meter. Labels are bounded enum names: a login's id, name,
account email, organization and config directory never become labels.

| Prometheus series | Type | Labels | Meaning |
|---|---|---|---|
| `armada_runtime_logins` | gauge | `runtime`, `status` | Logins by runtime and status (`Unverified`, `SignedIn`, `SignedOut`, `Expired`, `Unreachable`, `Error`, or `Inactive` for a drained or disabled login). Refreshed after every login change made through the API and on each health check |
| `armada_runtime_login_verifications_total` | counter | `runtime`, `result` | Verifications by result: the observed status, or `Error` when the probe failed |
| `armada_login_cooldowns_total` | counter | `runtime`, `captains` | Usage-limit cooldowns applied to a login's captains; `captains` is `Single` (one captain on the login) or `Shared` (siblings held too) |
| `armada_runtime_login_renewals_total` | counter | `runtime`, `result` | Idle Claude login renewals (Renewed, InUse, Rejected, Failed) |

Selection decisions carry `target_kind` and `strategy` labels (see Captain selection above), so a panel can show how
often "lowest usage" targets are used. `GET /api/v1/status/health` reports signed-out, expired, expiring and
unreachable logins as a warning section (counts only), never as a failure.

The Grafana dashboard "Armada Runtime Logins" (`armada-runtime-logins.json`) is built from these series and the two
selection labels. Its "Signed out or expired logins" stat is the one to alert on: a nonzero value means captains on
those logins are quarantined until someone signs in again. The dashboard has no usage-percent-per-login panel yet.
Per-login usage is stored and shown on the dashboard's usage views, but no metric carries it, because a login id label
per window would multiply the series count; the panel waits on a bounded metric design (see
[BACKLOG.md](BACKLOG.md)).
