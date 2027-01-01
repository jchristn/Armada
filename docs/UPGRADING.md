# Upgrading, Backups, and Restores

Going back to the version you came from means restoring a backup taken before the upgrade. There is no downgrade, and the
upgrade to 2.0 drops the old tables once it has moved and checked their rows. This guide covers how an Armada Admiral
moves its database forward between releases, what it does to protect your data on the way, and how to get back to a
known-good state when you need to. It also lists the retention settings that keep long-running installs from growing
without bound.

## Supported upgrade paths

Upgrade 1.7.0, any later 1.x release or 2.0.0 directly to 2.1.0. The Admiral applies every pending schema migration, in order,
the first time the new version starts.

An installation older than 1.7.0 must go through 1.7.0: install it, start it once so it migrates the database and rewrites
the settings file, and then install 2.1.0. An Admiral of 2.0.0 or later refuses to start on an older database. It checks before the
backup and the migrations, so nothing is changed, logs a message that says to install 1.7.0 first, and exits with code 3.
Restoring a backup ZIP taken before 1.7.0 is refused before the live database
is touched. Releases before 1.7.0 upgrade to 1.7.0 as their own notes below say.

Downgrades are not supported. If you start an older Admiral against a database that a newer one already migrated, it logs a warning naming both schema versions and does not try to migrate. Restore the backup you took before the upgrade instead (the steps are below).

## Upgrading an install

<a id="the-devops-engineer"></a>
### Coming to the release after 2.1.0

**The DevOps Engineer.** A new duty, `Operate`, covers building and pushing images, deployments, servers and scripts. A new built-in
employee holds it ([DUTIES.md](DUTIES.md#operate)).

- A tenant that has the company structure gets the DevOps Engineer below VP Engineering at the first start, once. A tenant that kept
  the flat organization of a 2.0 preview gets it when it [reorganizes](#the-company-structure); until then a mission with the duty
  runs with the same instructions and no employee.
- **When you have a DevOps Engineer already**, yours stays as it is, with its duties, instructions and place, and the new one is
  called `DevOps Engineer (built-in)`. Work that names "DevOps Engineer" goes to yours, work that names only the duty to the
  built-in one. To use yours for both, give it the duty `Operate` and name it in the work.
- **When you do not want it**, take the duty away from it. It is not added again.
- The instructions of VP Engineering and the Engineering Manager now say who does operations work. A template you edited stays as it
  is: to get the same behavior, add to your VP Engineering template that operations work goes to the DevOps Engineer.
- **Check the captains with a list of allowed duties.** Armada does not change such a list, as with every earlier duty. When every
  captain has one, no captain may do `Operate` work, and it stays Pending with a blocker that says so. Add `Operate` to at least
  one captain that has the tools the work needs, such as Docker, and the logins. A captain with an empty list takes it as it is.
- A failed `Operate` mission is never run again on its own. It waits for you, as a failed release does.
- Clients of 2.1.0 and earlier show a new duty by its plain name, and the typed Python client refuses a value it does not know:
  update the clients that read employees or missions.

<a id="security-research-triage-and-documentation"></a>
**The Security Engineer, the Researcher and the Triager, and documentation.** A new duty `SecurityReview` belongs to a new Security
Engineer below the Engineering Manager. `Research` and `Triage`, which no built-in employee held, now belong to a Researcher and a
Triager below VP Product. The Technical Writer gets the new duty `Document` ([DUTIES.md](DUTIES.md#document)).

- A tenant with the company structure gets each new employee once, at the first start, and a flat one when it reorganizes. An
  employee of yours that has one of the names keeps it, and the new one is called `Researcher (built-in)`, for example. When you do
  not want one, take its duty away: it is not added again.
- **Your own `Research` and `Triage` employees keep their work.** One that is shared, or below the executive that dispatches, comes
  before the built-in one, and so does another built-in employee that you gave the duty. An employee of yours that is neither
  was never found by its duty, and such work was refused; it goes to the built-in one now. Share yours to get it.
- **`NoEmployeeForDuty` is rarer.** A `Research` or `Triage` mission that was refused because nobody had the duty now runs. It is
  still refused where the built-in employee does not have the duty, or is not there. Take the duty away to keep the refusal.
- **The Technical Writer gets `Document` once**, after the duties it has. Remove it and it stays removed. `Record`, its
  instructions and the pipelines that use it do not change, and a template you made for the Technical Writer stays with `Record`.
- **A mission that names the Technical Writer without a duty is now documentation work**, not a memory recording. Add
  `--duty Record` (`Duty` on the API), or name `Recorder`, in scripts that want memories. Pipeline stages are not affected.
- The instructions of the Engineering Manager and VP Product now name their new reports, unless you edited the template.
- **Captains with a list of allowed duties** need `SecurityReview`, `Document`, `Research` and `Triage` on at least one list, or that
  work stays Pending.

<a id="who-does-the-work-of-fleet-actions-triggers-and-standing-orders"></a>
**Who does the work of fleet actions, triggers and standing orders** ([DUTIES.md](DUTIES.md#who-does-what)).

- **The built-in Mission fleet actions have a duty now.** Test actions go to the QA Engineer, lint and cleanliness to the Code
  Quality Engineer, documents to the Technical Writer and the security review to the Security Engineer. An action that you edited stays
  as it is, and so do your own actions.
- **The review stays.** The Test, Lint and Document actions run one stage and then the `Judge` stages of the vessel's default
  pipeline; its Plan and Test stages no longer run for them. Name a pipeline in the action to keep all of its stages. Actions with the
  duty `Build` run the default pipeline as before.
- Improve test coverage and Add a test project no longer fix a defect that a test exposes. They report it.
- **A fleet action saved with only a duty keeps only the duty.** Before, the employee that held it then was stored with it. An action
  stored that way keeps its employee, and its one stage without a review, until you save it with an empty employee.
- Triggers and standing orders have two new optional fields, `WorkEmployeeId` and `WorkDuty`. Those you have keep their pipeline, and
  a standing order without one keeps the vessel's default pipeline. The database gets the columns at the first start (migration 325).
- **An edited `executive.system` template** gets the section `Choose who does the work` added to each turn, unless it has a section
  with that heading. An unedited one is updated at the first start.

**Captains for conversations and disputes** ([EXECUTIVES.md](EXECUTIVES.md#captains-for-conversations-and-disputes)).

- A new server setting lists the captains that answer when neither the conversation nor the employee names one. It is empty after the
  upgrade, so any usable captain answers, as before. Set it when a self-hosted captain should not decide disputes.
- **A `PUT /api/v1/settings` with an `Executives` group keeps the fields it does not send.** Before, they went back to their
  defaults. A script that relied on that must send the defaults.


Back up first (see [Backups during normal operation](#backups-during-normal-operation), or dump a server database),
then replace the binaries the way you installed them. The new Admiral migrates the database on its first start.

| Install type | How to upgrade |
|--------------|----------------|
| Source checkout with the `armada` global tool | `git pull`, then `scripts/linux/update.sh`, `scripts/macos/update.sh`, or `scripts\windows\update.bat`. The script stops repo-backed MCP stdio hosts and the server, reinstalls the `Armada.Helm` tool, redeploys the dashboard, and starts the server again. |
| Startup scripts ([RUN_ON_STARTUP.md](RUN_ON_STARTUP.md)) | `git pull`, then `scripts/<os>/update-startup.sh` or `scripts\windows\update-startup.bat`. These republish `~/.armada/bin` and restart the registered server. |
| Docker ([DOCKER.md](DOCKER.md)) | `git pull`, then `docker/update.sh` (or `docker\update.bat`), optionally with the compose file, for example `docker/update.sh armada/compose.split.yaml`. The compose files name release tags (`jchristn77/armada-server:v2.1.0` and so on), so the script pulls the tags the pulled checkout names, recreates the stack, and keeps `db/`, `logs/`, and the named volumes. |
| Packages (`.msi`, Inno, `.pkg`, Deb/Rpm) | Install the new package over the old one. The package re-registers the service (see "Service and startup registration" in [OPERATIONS.md](OPERATIONS.md)). |

Use the update script that matches how you installed; they are not interchangeable (for example `update.bat`
updates the global-tool install and does not touch the `ArmadaAdmiral` startup entry).

### Coming from 2.0.0 to 2.1.0

2.1.0 adds folders for conversations and removes nothing. There is nothing to change in scripts, clients or settings: clients
and Harbors of 2.0.0 keep working with a 2.1.0 Admiral, and clients of 2.1.0 work with a 2.0.0 Admiral, without the folders.

- **Back up first.** Migration 322 adds the table `conversation_folders` and two columns to `conversations`, and migration 323
  the table `conversation_question_sets`, and migration 324 the column `from_run` to `conversation_messages`. A SQLite database is backed up by the Admiral itself. On PostgreSQL take a dump and confirm it for the
  schema version that the startup message names ([The database upgrade](#the-database-upgrade-to-20)). Going back to 2.0.0 means restoring that backup.
- Every conversation starts outside folders, in the order it had.
- With Docker Compose or Kubernetes, use the files of this release, or change the image tags in yours to `v2.1.0`.

### Runbooks for coming from 1.x

Each runbook is the whole order of steps for one kind of installation. The sections after it explain each step. In all of them,
let running missions finish first, and keep the backup until you are sure that you will not go back.

#### One machine

1. Stop the Admiral (`armada server stop`), every `armada mcp stdio` process and the Harbor app on this machine. The update
   replaces the files they run from.
2. Update with the script or the package that you installed with ([which one](#upgrading-an-install)). The update scripts stop
   the Admiral and start the new one themselves, so do step 4 before you run one.
3. See what the upgrade would do: `armada doctor --upgrade-check`. Fix what it calls a stop.
4. On PostgreSQL, take a `pg_dump` and confirm it ([how](#the-database-upgrade-to-20)). On SQLite the Admiral takes the backup.
5. Start the Admiral (`armada server start`) and sign in with `armada login`. Use `armada login --code` when the password was
   still `password`: the code is in `first-sign-in.txt` in the data directory, `~/.armada`.
6. `armada mcp install`, and a new token for each script ([how](#scripts-that-sent-x-api-key)).
7. `armada doctor`. It names what is left over: old keys, old copies of `settings.json`, captains that need a login.
8. Update VS Code, the mobile app and, if you use one, the Harbor app on this machine, and pair it.

Timed on 2026-12-19 with the .NET tool on a Mac: a 1.7.0 installation with one vessel, one captain, two missions and a SQLite
database took 25 seconds for steps 1 to 7. That is the time of the commands, with a script typing the answers and the package already
downloaded; reading the upgrade check comes on top. Where that run stumbled:

- The 2.0.0 CLI could not stop the 1.7.0 Admiral, which knows no sign-in of 2.0. Stop it first, as above. When you have already
  updated, `armada server stop` now uses the old key in `settings.json`.
- The one-time code was not mentioned at the start. `armada server start` now names its file and the command that takes it.
- The upgrade check listed settings that hold nothing. It now lists only the ones that were set.
- In the first minute `armada doctor` warns that the numbers of Insights were never written. Run it again after that.

#### Docker Compose

[DOCKER.md](DOCKER.md#upgrading-from-1x-to-200) has the same steps command by command, for Linux, macOS and Windows, with the
`git pull` conflict in `armada.json` and how to go back.

1. Copy `docker/armada/db` and `docker/armada/armada.json` to a safe place while the stack is stopped.
2. `git pull`. Merge your own changes into the new `docker/armada/compose.yaml`: 2.0.0 adds the volume `admiral-data` and the
   secret `armada-master-key`, and both are needed.
3. Set `ARMADA_INITIAL_ADMIN_PASSWORD` and `ARMADA_GRAFANA_ADMIN_PASSWORD`. Compose does not start without them. An existing password other than `password` stays.
4. `docker/update.sh`, or `docker\update.bat` on Windows. It makes the master key when there is none. Copy `docker/armada/secrets/master.key` to a place apart from
   the database.
5. Read `docker compose -f docker/armada/compose.yaml logs armada-server`. The Admiral logs the upgrade check before it migrates
   and one line about the result after. On PostgreSQL it stops there until you confirm the dump. Add
   `ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION` with the number from the log to `environment`, and start it again.
6. Sign in, and make new tokens for what used `default` or the API key.

`armada doctor --upgrade-check` cannot read this installation, because the paths in `armada.json` are those of the container.

#### Kubernetes with seeded settings

1. Back up (`k3s/backup.sh`, or the commands in [KUBERNETES.md](KUBERNETES.md#backups)).
2. Add the Secret `armada-admiral-master-key` from `secrets.example.yaml`, and apply it before anything else. Keep a copy of the key.
3. Change `settings.json` of your overlay. With `ARMADA_SETTINGS_SEED_MODE=Always` the file is written again at every start, so what
   the Admiral moves in it is lost and moved again each time. Use the new names
   ([list](#settings-that-moved-or-changed)), replace each plain secret with its `Secret` form, remove `apiKey`, and add the
   sections `a2a` and `vault` of `k8s/admiral/settings.json`.
4. On PostgreSQL, take a `pg_dump` and set `ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION` on the Admiral's container.
5. Change the image tags and apply. On k3s, `k3s/upgrade.sh v2.0.0` does this and waits.
6. Read the log of the pod `armada-admiral-0` for the result. The upgrade report on the What Changed page names the keys that are
   still in your template.
7. Give the onboarding service a new token of the kind `provisioning`, and pair each Harbor again.

#### An Admiral with Harbors on other computers

1. Follow the runbook of the Admiral's own installation, up to its first sign-in. Missions that need a Harbor wait from now on.
2. On each computer, quit the Harbor app, install Harbor 2.0.0 and start it.
3. In **Settings** > **General**, choose **Pair This Harbor...**. It fills in the **Harbor token** field (called "Access key" in 1.x). The old value, a personal token or the API key, is refused.
4. The window says **Connected**. When it says **Refused**, the reason is under it ([what each means](HARBOR.md#refused-links)).
5. Check that the waiting missions start.

A computer that you update later does no harm: it takes no work until then.

### Changes to act on when coming to 2.0.0

Update the VS Code extension together with the Admiral: 2.0.0 reports client contract 2.0, and an extension refuses an
Admiral of another contract major with a message that says which side to update. Migration 155 runs on the first start on SQLite and PostgreSQL: it adds
four nullable columns to `tenants` (`state`, `state_reason`, `state_changed_utc`, `deletion_scheduled_utc`; a null
state reads as `Active`) and creates the `tenant_entitlements` table, which stays empty until you use it. Every existing tenant keeps working, with no limits.

#### Update Harbors with the Admiral

The Harbor link moves to protocol 2.0, and each side refuses a 1.x partner with a message that says what to install. A
computer in split mode takes no work until its Harbor and the Admiral are both at 2.0.0 or later, in either order of
updating:

1. Let running missions finish, or stop them. A captain that runs while its Harbor is replaced does not report to the new
   Admiral.
2. Update the Admiral, then install the 2.0.0 Harbor on each computer. Quit and start the Harbor app. **Reconnect** does
   not load the new version.
3. Check that each Harbor window says **Connected**. A 2.0.0 Harbor that says **Refused** shows the reason under it. See
   [Refused links](HARBOR.md#refused-links).

2.0.0 adds a built-in pipeline named **Release**, which runs only as a release and never from a dispatch. If you already
have a pipeline of your own with that name, it stays as it is and can still be dispatched; releases then run with their
default stage settings. To set employees and time limits for the stages of a release, rename your pipeline and restart the
Admiral, which then adds the built-in one. Publishing needs a Claude Code, Pi or API endpoint captain, or a registry with
brokered delivery. See [PUBLISHING.md](PUBLISHING.md).

#### The database upgrade to 2.0

This upgrade moves data, checks the moved rows against the old tables, and then drops the old tables and columns in the
same start. The drops are one transaction at the very end, so an interrupted upgrade has dropped everything or nothing.
Because only a backup leads back, the backup rules are stricter than for any other upgrade. They apply to a database at
schema version 155 or lower, and to one whose upgrade has not finished. New databases and later upgrades keep the rules
under [How an upgrade runs](#how-an-upgrade-runs).

See what it would do first. Run the 2.0 CLI on the Admiral's host before the new Admiral starts for the first time. The old one
may run or be stopped:

```bash
armada doctor --upgrade-check          # add --json for a machine-readable report
```

It changes nothing. It lists what would move and what would be dropped, the persona names that match no persona, the
captain restrictions and settings that cannot be kept, the auto-approve switches that are on, a default administrator
password or token, the Harbors to update, and whether a backup is confirmed. It exits with code 1 when something would stop the upgrade. The Admiral runs
the same check before it migrates and logs what it finds.

Before you start the new version:

1. Stop everything that uses the old one: the Admiral, and every `armada mcp stdio` process that an MCP client (Claude
   Code, Codex, an editor) started. On SQLite the upgrade waits 10 seconds for them and then stops with a message. It
   changes nothing in that case.
2. On PostgreSQL, take a `pg_dump` and confirm it for exactly the target schema version, with
   `database.confirmedBackupForSchemaVersion` or `ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION`. The Admiral refuses to start
   until then and prints the dump command and the number. It does so also when
   `database.requireBackupConfirmationForMigrations` is off, and a higher number does not count.

| What happens | What you do |
|---|---|
| The start is interrupted (power, a full disk, a killed process) | Start the 2.0 Admiral again. It continues where it stopped, on the backup it already has |
| It stops because moved rows do not match the old ones | Nothing has been dropped. The message says what differs. Fix the cause and start again, or restore the backup |
| It stops because another process has the SQLite database open | Stop that process and start again |
| It stops because the backup failed its integrity check | The database itself is probably damaged. Repair it or restore an earlier backup, then start again |

Each of these stops prints `Startup refused: ...` and exits with code 3.

What moves:

| In 1.x | In 2.0 |
|---|---|
| A persona | An employee with the same name, description, scope, prompt template, captain priorities, ladder and limits, and a first revision that holds that definition. A built-in one takes the name of its role in [the company structure](#the-company-structure). Its duty follows from a built-in name (Worker builds, Judge judges). One of your own that was built on a built-in template takes that template's duty, for example Build for `persona.worker`, and any other is `General`. An inactive persona becomes a retired employee |
| A built-in persona, which 1.x kept in the default tenant only | The same built-in employee in every tenant, under its new name and manager. Missions, pipelines and captains of the other tenants, the administrator's own system tenant included, named the built-in personas without having them. The added ones start without the captain priorities and limits of the default tenant's, because 1.x did not apply those outside that tenant |
| A persona without a tenant | An employee of the default tenant. When that tenant has a persona of the same name, this one becomes `Name (2)` |
| A persona name on missions, pipeline stages, outcomes, submissions, handoffs, fleet actions and runs, battery results, model alerts and voyage assignments | The same name, and the id of the employee. A name that fits no persona of the row's tenant, or more than one, gets no id and is in the report |
| `AllowedPersonas` on a captain | Allowed duties. Several personas can share a duty, so a captain may be allowed more than before; the report names each such captain. A list that was empty or unreadable allowed nothing and becomes `General` only, because a captain with no allowed duties takes any |
| `PreferredPersona` on a captain | Nothing. The report lists each one. Put the captain in the captain priorities of that employee to keep the preference |
| Token usage, stage outcomes, captain selection decisions, events and Harbor jobs | The same rows, with the employee, revision and duty of their mission where it has an employee. What started the work was not recorded, so every other row reads `Unattributed` and reports count it apart |
| Persona overrides of a project profile | The same overrides, with the employee and its duty added |
| `configDirectory` in the options of a Mux captain | A runtime login per tenant, host and directory, and the captain bound to it. A directory longer than 1,024 characters stays where it is and is reported; that captain does not launch until you bind it to a login |
| The API key of a model endpoint (`model_endpoints.api_key`) and the GitHub token of a vessel (`vessels.github_token_override`), in the clear | Secrets of the vault named `model-endpoint.<id>.api-key` and `vessel.<id>.github-token`, encrypted, and their ids on the rows |
| `RequiredSecrets` on a workflow profile, a list of names | Entries of `RequiredInputs`: each name becomes an environment variable input |

What is dropped at the end: `voyages.captain_overrides_json`, `voyages.auto_push`, `voyages.auto_create_pull_requests`, the tables
`persona_captain_priorities`, `persona_escalation_rungs` and `personas`, `captains.allowed_personas`, `captains.preferred_persona`
and `credentials.bearer_token`, `model_endpoints.api_key`, `vessels.github_token_override` and
`workflow_profiles.required_secrets_json`, and the table `tenant_create_requests`, which held the idempotency keys of tenant creation for 24 hours. Keys sent before the
upgrade are not known after it.

One report of all this is stored in the table `upgrade_reports`: each persona with its employee, the row counts, what could
not be kept, what was dropped, what did not match when a start stopped, and the files that hold old tokens. The Admiral logs a
one-line summary of it. Where `settings.json` is written from a template at every start, as in `k8s/`, the report also names
the keys to take out of the template.

The backup is in `{DataDirectory}/backups/upgrade-2.0-<UTC timestamp>-v<from>-to-v<to>/`. Armada never deletes it. It holds
the tokens and keys of the old version in the clear, so delete it yourself once you are sure that you will not go back.
`armada doctor` warns about it, and about any other copy from 1.x, while it exists.

#### Removed in 2.0.0

The upgrade moves the one value that matters, the Mux option. The two
renames, persona to employee and escalation to tier-up, and the end of page numbers have their own sections below. The table
explains the removals that need a decision. [REMOVED_IN_2.0.md](REMOVED_IN_2.0.md) lists every removed route, field, tool, command,
event, setting and SDK member with its replacement: search it for the names that your scripts use.

| Removed | What to use | What an old caller sees |
|---|---|---|
| `configDirectory` in Mux captain runtime options, MCP `muxConfigDirectory` on `create_captain` and `update_captain`, CLI `--mux-config-dir` | A Mux runtime login with that directory (`Captain.LoginId`, `--login`) | REST, WebSocket and MCP answer the removal notice. The CLI prints it |
| Setting `mcp.missionScopedTokens` | Nothing: every mission has a run token ([below](#missions-act-as-their-employee)) | `armada config set` prints the notice. The key is ignored in `settings.json` |
| `POST /api/v1/captains/stop-all`, MCP and WebSocket `stop_all`, `armada captain stop-all` | `armada freeze tenant --cancel --reason "..."`, then `armada unfreeze <id>` ([below](#stopping-everything-is-a-freeze)) | REST, WebSocket and MCP answer the removal notice |
| MCP `restore` | `POST /api/v1/restore` from a signed-in session | The removal notice |
| `Voyage.CaptainOverridesJson` | `Voyage.CaptainAssignments` | The field is absent |
| `Voyage.AutoPush`, `Voyage.AutoCreatePullRequests` | `LandingMode` | The fields are absent. They had no effect since 1.0.1 |
| Setting `escalationRules` | An Event trigger on the event each rule watched, and a notification endpoint ([below](#escalation-rules-are-event-triggers)) | `armada config set` prints the notice. The key is ignored in `settings.json` |
| Setting `idleCaptainTimeoutSeconds` | Nothing: it had no effect | `armada config set` prints the notice. The key is ignored in `settings.json` |
| Setting `requireAuthForShutdown` | Nothing: stopping, restarting, rebuilding and rolling back always need a global admin | The same |
| Prompt template `agent.launch_prompt` | Nothing: no launch used it | An unedited built-in row is deleted at startup. An edited one is kept as a custom template |
| Prompt templates `persona.*`, their category `persona`, and the placeholders `{MissionPersona}` and `{PersonaPrompt}` | `employee.*`, `employee`, `{MissionEmployee}` and `{EmployeePrompt}` | The upgrade renames the stored ones (below). A request for an old name answers `404`, and an old placeholder reaches the captain as it is written |
| The 13 whole-list routes removed in 1.3.0 (`GET /api/v1/inbox` and so on) | Their `POST .../enumerate` forms | `404` instead of `410` |
| `AllowConcurrentMissions` on vessels, `includeMissions` on MCP `voyage_status`, `dependsOn` in an `armada-plan` | The two numeric limits, `enumerate`, `parent` | MCP `add_vessel` and `update_vessel` answer the removal notice for `allowConcurrentMissions`. A REST body member and a plan field with these names are ignored, so change a custom Architect template that still writes `dependsOn` |
| The legacy dashboard, the pages an Admiral without the React build served at `/dashboard` | The React dashboard. Installers and Docker images include it. From source, run `scripts/common/deploy-dashboard.sh` (`scripts\windows\deploy-dashboard.bat` on Windows) | `/dashboard` answers `503` with a page that says the dashboard is not built and how to build it. `/dashboard/i18n/armada.json` and `/img/` answer as before |
| The `persona` label on metrics | The `duty` label ([below](#the-persona-metric-label-is-now-duty)) | A query that filters or groups by `persona` finds no new data, and nothing reports an error |
| `AutoApprove` on vessels (column `vessels.auto_approve`), `autoApprove` and `clearAutoApprove` on MCP `add_vessel` and `update_vessel` | The policy of the employee, or a command rule with scope `Vessel` ([below](#command-policies-replace-the-auto-approve-switches)) | REST, WebSocket and MCP answer the removal notice |
| `autoApprove` in captain runtime options and on MCP `create_captain` and `update_captain` | `CliPermissionPolicy` of the captain or the employee | The same |
| `AutoApprove` on conversations (column `conversations.auto_approve`) | An [authority](#conversations-that-approved-by-themselves) of the executive | REST, WebSocket and MCP answer the removal notice |
| Setting `ask.proposalExpiryMinutes` | Nothing: a proposal waits until a person answers it | Dropped from `settings.json` at the first start. A `PUT` with it answers the removal notice |
| Settings `permissions.askDefaultPolicy`, `permissions.promptTimeoutSeconds`, `permissions.timeoutDecision` | `permissions.turnDefaultPolicy`, `permissions.promptParkSeconds`; nothing | The first start renames them in `settings.json`. A `PUT` with an old name answers the removal notice |
| `RequiredSecrets` on workflow profiles (column `workflow_profiles.required_secrets_json`) | `RequiredInputs` with the provider `EnvironmentVariable` and the name as key | The upgrade moves the stored ones. A REST body that still sends names answers the removal notice |
| Settings `gitHubToken`, `push.expoAccessToken`, `remoteControl.password`, `remoteControl.enrollmentToken` and the keys of the black box storage targets, as plain text | The same settings with `Secret` added to the name, which name a secret of the vault ([below](#secrets-leave-settingsjson)) | The first start moves the value into the vault. A value sent to `PUT /api/v1/settings` is stored in the vault and not in the file |
| Metric `armada_stage_escalations_total` | `armada_stage_tier_ups_total` | A query for the old name finds no new data, and nothing reports an error |

A Mux captain whose options name a config directory gets a runtime login for it during the upgrade. A captain that already
has a login with a directory keeps that login.

#### Settings that moved or changed

The first start of 2.0.0 renames these keys in `settings.json` and keeps the old file beside it as `settings.json.before-2.0-<time>`.
Values stay as they were. Change them yourself only where something writes the file again at every start: a template, a ConfigMap,
a configuration tool. A key that is there under both names keeps the value of the new one.

| In 1.x | In 2.0 |
|---|---|
| `ask.*` | `executives.*`, with the same names below it |
| `ask.captainAutoApprove` | Nothing. When it was on, `permissions.turnDefaultPolicy` becomes `Bypass` |
| `permissions.askDefaultPolicy`, `permissions.promptTimeoutSeconds` | `permissions.turnDefaultPolicy`, `permissions.promptParkSeconds` |
| `maxEscalations`, `escalateOnOpenEndpointBreaker` | `maxTierUps`, `tierUpOnOpenEndpointBreaker` |
| `stageOverrunAction` with the value `RerouteThenEscalate` | `RerouteThenTierUp` |
| `retention.askThreadArchiveAfterDays`, `retention.askThreadDeleteAfterDays` | `retention.conversationArchiveAfterDays`, `retention.conversationDeleteAfterDays` |
| `AskProposal` and `MissionEscalated` in `push.categories` | `Proposal` and `MissionTieredUp` |
| `persona` and `escalationsInARow` in `modelAlerts.thresholds` | `employee` and `tierUpsInARow` |
| `gitHubToken`, `push.expoAccessToken`, `remoteControl.password`, `remoteControl.enrollmentToken`, the keys of `blackBox.storage` | The same names with `Secret` added ([below](#secrets-leave-settingsjson)) |

These behave differently although nobody changed a setting:

| What | In 1.x | In 2.0 |
|---|---|---|
| MCP calls from the Admiral's machine without a credential | Served (`mcp.allowUnauthenticatedLoopback` was on) | Refused, with no setting that brings it back |
| A captain's own configuration | Read, unless `isolateCaptainLaunch` was on | Never read: every launch is isolated |
| A CLI permission prompt that nobody answers | Denied after 600 seconds (`permissions.timeoutDecision`) | The run is parked after 600 seconds, and goes on when somebody answers |
| A proposal that nobody answers | Expired after 60 minutes | Waits |
| `planningSessionInactivityTimeoutMinutes`, `planningSessionAbandonmentTimeoutMinutes`, `planningSessionRetentionDays` | Ended and deleted planning sessions | Ignored. A conversation holds no captain; `conversations.readingDockIdleMinutes` frees its checkout, and the retention of conversations deletes it |
| Limits on loops (`guards.*`) | None | On. See [GUARDS.md](GUARDS.md) |

#### Secrets leave settings.json

At its first start the Admiral writes each secret of `settings.json` into the vault, reads it back, and only then writes
the file again with a reference in its place: `"gitHubTokenSecret": "settings.github-token"` instead of `"gitHubToken"`. When
it stops in between, the value is still in the file, or in both places, and the next start goes on. Where the vault or the
file cannot be written, the value stays where it is, the Admiral works with it, and `armada doctor` says so.

- Change such a value with `armada secret replace settings.github-token`, or in the dashboard. No restart is needed. A value
  you write into the file by hand under its old key is moved at the next start.
- You can name the secret yourself, also one that a provider answers, for example a variable or a file that your platform
  mounts: create it in the default tenant and put its name in the setting.
- A `settings.json` that is written from a template at every start brings a plain value back each time, and the Admiral moves it
  each time. Put the `Secret` form in the template instead.
- Copies of the old file still hold the values: `settings.json.before-2.0-*`, `settings.json.bak-*`, `settings.json.v1` and your own backups. `armada doctor`
  lists the ones beside it. Delete them, and replace the values if others could read them.
- The password of the PostgreSQL connection stays in the settings, because the vault is in that database.

#### Command policies replace the auto-approve switches

Whether a run may use the shell is now the CLI tool permission policy of the employee, then of its captain, then the
server default. The upgrade moves every switch that was set, and the upgrade report has a line for each:

| In 1.x | After the upgrade |
|---|---|
| Captain with `autoApprove: true` | Captain policy `Bypass` (a warning in the report), unless it had a policy |
| Captain with `autoApprove: false` | Captain policy `Refuse`, which now holds for its turns in a conversation too |
| Vessel with `AutoApprove` on | A rule that allows every command on that vessel |
| Vessel with `AutoApprove` off | A rule that denies every command on that vessel and turns `Bypass` into `Refuse` there |
| `ask.captainAutoApprove: true` | `permissions.turnDefaultPolicy: Bypass` (a warning in the report) |

A command rule that names a removed Armada tool, such as `mcp__armada__delete_persona`, is handled by its action.
`armada doctor --upgrade-check` lists each one beforehand, and the upgrade report has the same lines:

- A **Deny** rule moves to the tool that does the same in 2.0, with its scope, tenant and creator, so nothing you forbade
  is allowed by the upgrade. Where several tools can do it, each gets a rule: `create_persona` becomes `create_employee`
  and `hire_employee`. Text in parentheses stays only if the arguments kept their names. Otherwise every call is denied.
  Some rules now deny more than before: a rule on `list_ask_threads` denies `enumerate`, which lists everything. Read the
  lines in the report and change the rules that go too far.
- An **Allow** rule is never rewritten. It matches nothing any more. Write it again for the
  new tool if you still want it, and delete the old one.
- A Deny rule on a tool with no successor, such as `restore`, stays as it is and matches nothing.

A vessel that was on no longer overrides a captain set to `Refuse`: the runtime refuses before a rule is asked. Set the
policy on the employee if that work needs the shell.

#### Conversations that approved by themselves

`AutoApprove` let a conversation run whatever its captain proposed. Now the authority of the executive decides, so the
upgrade does not convert the switch. The upgrade check lists the conversations that had it on. After the upgrade each of their
owners has a notice that names the grant with the same reach: Dispatch on any vessel. A narrower grant is safer. Until
somebody grants it, the executive asks. How to grant one is in [AUTHORITY.md](AUTHORITY.md#granting-and-taking-back).

- **Who answers an ask** is wider than before: the executive's owner, the approvers of its office and tenant admins. The
  person who asked may approve only what that person could do.
- **Open proposals** stay open. One that names a tool 2.0 no longer has is closed as `Stale` with the reason.
- **Held landings** are proposals with the diff. Approving one lands the work.

A prompt that nobody answers is no longer denied. After `permissions.promptParkSeconds` the run stops, the mission shows
`WaitingForApproval`, and the answer in Needs You starts it again. A script that waits for a mission to end has to allow
for that status. A run dispatched with **Approve** as its default answer is still approved by the clock.

#### Missions act as their employee

In 1.x the captain of a mission called Armada's MCP tools with the permissions of the mission's owner, tenant admin rights
included. In 2.0.0 it acts as the mission's employee. It may read its work, record what it learned and submit its result.
It can no longer dispatch, cancel or change anything else, whoever it works for. A mission prompt or custom template that
tells a captain to start work through Armada's tools has to put that work in the result instead.

A captain that was running during the upgrade holds a 1.x token, which is refused. Its mission still ends and reports
through its output.

A turn in a conversation (in Ask Armada, before) now takes a slot of its captain and waits for one like a mission does. A
captain with one slot that is busy on a mission answers when the mission is done. Give the captain that answers for your
executives more than one slot, or give them a captain of their own, if you want answers while missions run. A turn that was cut off by a restart is marked as interrupted
and is not run again.

#### The What Changed page

The first sign-in after the upgrade opens What Changed, once for each person in the dashboard, the TUI and the mobile app. It
says what moved, how to sign in, and which Harbors to update, and it shows the upgrade report: names that found no
employee, settings that moved, switches that let Armada act without asking, and what was removed. Where 1.x captains
preferred the work of a persona, Please check names them, and Keep as it was adds them to the end of that employee's
captain priorities (captains that no longer exist are named and left out). It stays under
Settings > What Changed. Someone who is no server administrator sees only what concerns their own tenant.

#### Sign-in, tokens and the API key

2.0.0 has no API key, no default password, no default token, and no call without a credential. A person signs in, and a
program has a token of its own. Do this after the first start:

1. **Sign in.** `armada login` opens a session for the CLI and the TUI and keeps it in the OS keychain (a file only you
   can read where there is none). If `admin@armada` still had the password `password`, that password no longer works:
   the Admiral printed a one-time code at its first start and keeps it in `first-sign-in.txt` in the data directory.
   Use `armada login --code`, then choose a password. Or set `ARMADA_INITIAL_ADMIN_PASSWORD` for the next start.
2. **Give each program a token.** `armada token create --name <name>`. Use the table below to find the programs.
3. **Give each Harbor its Harbor token**, on the Admiral's machine too: **Pair This Harbor...** in the Harbor's
   **Settings > General**, or `armada token create --kind harbor --harbor <id>` pasted in the **Harbor token** field
   there. The Harbor shows its id and this command. A 1.x access key was a
   person's token or the API key, and the link refuses both.
4. **Connect the MCP clients again:** `armada mcp install`, after `armada login`. It makes one harness token and replaces every
   entry of 1.x, none of which works any more. Do this on each machine and, for Cursor, in each project.
5. **Replace the old tokens.** Other 1.x tokens keep working, but 1.x stored them in the clear, so they are in your old
   backups. `armada token rotate --issued-before-upgrade` replaces them all, and the programs that use them need the new
   values. `armada token reveal <id> --reason <text>` shows each new value.
6. **Remove the leftovers.** `armada doctor` names an `apiKey` or session key that is still in `settings.json`. The Admiral
   ignores both. Everyone who was signed in signs in again.
7. **Give the tunnel to Armada.Proxy its password**, if you use it. A `remoteControl.password` of your own keeps working. The
   `armadaadmin` that 1.x shipped counts as none: the tunnel does not start and says so under Settings > Remote Control.

Every request that 1.x sent with `X-Api-Key` or without a credential:

| What sent it | In 1.x | In 2.0.0 |
|---|---|---|
| CLI (`armada ...`) on the Admiral's machine | `apiKey` from `settings.json` | The session of `armada login`. A script gives `--token` or `ARMADA_TOKEN` |
| `armada server stop`, `restart`, `reset` | The same | The same; a global administrator |
| TUI | `apiKey` from `settings.json`, filled in at sign-in | The session that it shares with `armada login` |
| Harbor, its link | The `AccessKey`, a person's token or the API key | A Harbor token that names this Harbor. A Harbor on the Admiral's machine may still connect without one while `harbor.requireAuth` is off |
| Harbor, the Status window | `apiKey` found in the `settings.json` beside it | The same Harbor token, which reads only what concerns this Harbor. For the Admiral's settings, its restart and its login records, sign in under Settings > Admiral |
| VS Code extension | `apiKey` from `settings.json` | Sign in with email and password or a one-time code, or enter a personal token. It no longer reads `settings.json`: an Admiral on another port than 7890 comes from a TUI profile or the URL you enter |
| MCP clients over HTTP on the same machine | Nothing | The harness token that `armada mcp install` writes. By hand, a personal or harness token as `Authorization: Bearer`; the guide of each harness shows where it goes |
| `armada mcp stdio` | Opened the database itself | A bridge to the running Admiral. It sends the harness token that `armada mcp install` stored, or `--token` or `ARMADA_TOKEN` |
| .NET, Python and TypeScript clients | `ApiKey`, `api_key`, or a token | A token, or a sign-in |
| `armada-gate` | The token `default` | `--token`, `ARMADA_TOKEN` or `--email` |
| `scripts/common/e2e-split-mode.sh` | A key written to `settings.json` | `ARMADA_INITIAL_ADMIN_PASSWORD`, a sign-in, and a token and a Harbor token made with it |
| `scripts/common/install-verify` | A sign-in | Unchanged |
| The test fixtures in `src/Test.Shared` | A generated API key | `TestAdmin`: a token, a session and its elevation |
| Your own scripts | `X-Api-Key` or `Authorization: Bearer default` | `Authorization: Bearer <token>` |

What else changes:

- **The API key acted as `system@armada` in the tenant `ten_system`.** The upgrade moves what it created there (fleets,
  vessels, captains, missions, voyages, employees, pipelines, templates, conversations, events and the rest) to the
  tenant `default`, so that a person signed in to `default` finds it by name. Records keep `system@armada` as their owner.
  What stays in `ten_system`: the tenant, `system@armada` with its tokens, the tenant's limits, and a person whose email
  `default` has already (sign in with the account in `default`). Where `default` has a record of the same name, both are
  kept and the one of the API key gets a new name: `Name (system)` for an employee, a pipeline or a runtime login,
  `name-system` for a fleet, a vessel, a captain or a playbook, `name.system` for a prompt template (its employees follow).
  The 1.x copies of the built-in employees are removed when nothing used them; a copy that work used is kept as
  `Worker (system)` and so on, as an ordinary employee. A row of another kind whose unique key `default` has already stays
  in `ten_system`. The upgrade report lists each case on the What Changed page. What the CLI creates from now on belongs
  to the person who is signed in.
- **Some acts ask for your password again**, such as creating, replacing or showing a token. The CLI asks on a terminal
  only, so a script cannot do them. See [REST_API.md](REST_API.md#elevation).
- **A new password ends the person's other sessions**, also when an administrator sets it. Tokens keep working.
- **The dashboard, the mobile app and VS Code ask for the password in the same cases** and repeat what you did. A sign-in
  with a personal token cannot do these acts: the message says to sign in.
- **A new user or tenant gets no token**, unless you ask for one with `CreateCredential` when you create a tenant with
  its owner. `POST /api/v1/users` used to create one.
- **Docker, Kubernetes:** set `ARMADA_INITIAL_ADMIN_PASSWORD` as before. Without it the password is in the log of the first
  start and in `first-sign-in.txt` in the volume.
- **Docker Compose mounts a master key file**, `docker/armada/secrets/master.key`, and keeps the Admiral's stored files in the
  volume `admiral-data`. `docker/update.sh` creates the key when it is missing. With a compose file of your own, mount both:
  otherwise a new container starts with a new key, and no stored secret opens. See [DOCKER.md](DOCKER.md#the-master-key).
- **Kubernetes needs the Secret `armada-admiral-master-key`** before the new manifests are applied. See
  [KUBERNETES.md](KUBERNETES.md#the-master-key).
- **A headless installation** can get its first token without a person: set `ARMADA_ENROLLMENT_CODE` for the Admiral and
  run `armada token enroll --redeem` once.
- **`retry-landing` can answer `200` with `Status` `pull_request_open` or `queued`.** Both were `409`. A script that treats
  `409` as "pull request opened" must change.
- **New enum values.** A mission's wait reason can be `NoCaptainInAllowedSet`, and a captain's selection source can be
  `Executive`.
- **A captain never sees your Armada entry.** Every launch is isolated, with no setting. A Claude Code captain no longer reads
  your `~/.claude/settings.json`: if it needs an `apiKeyHelper` or `env` from there, give it a
  [runtime login](RUNTIME_LOGINS.md). Captain chat can call no Armada tool; talk to an executive for that. Update a Harbor together
  with the Admiral, because an older Harbor does not isolate.
- **An Antigravity captain does not start while its profile holds an Armada entry**, because `agy` would load it with your token.
  `armada doctor` names the entry. Remove it with `armada mcp remove` or give the captain a runtime login of its own.
- **`armada mcp stdio` needs the Admiral.** It no longer starts without one, and the tools that answered `Unavailable` over
  stdio now work.
- **An existing data directory keeps its permissions.** `armada doctor` says when other accounts can read it. Then run
  `chmod -R go-rwx ~/.armada`.
- **Your own compose file** must mount `prometheus-rules.yml` beside `prometheus.yml` to get the alert rules.
- **Back up the master key, apart from the database.** The copies of tokens that can be shown again are encrypted with a
  key in the OS keychain, or in a file that only its owner can read. Without it the tokens still work, but none can be
  shown. Whoever holds both the key and the database can read every token. See
  [OPERATIONS.md](OPERATIONS.md#the-master-key-and-token-reveals).

| Removed | What to use | What an old caller sees |
|---|---|---|
| Setting `apiKey` and the header `X-Api-Key` | A session or a token | `401`, whose message says to send the token as `Authorization: Bearer <token>`. The key is ignored in `settings.json` |
| Setting `mcp.allowUnauthenticatedLoopback` | A token for each MCP client | `401`. The key is ignored |
| Setting `isolateCaptainLaunch` | Nothing: every launch is isolated | The key is ignored |
| `armada mcp install` with a personal token | `armada login` first, or `--token` with a harness token | An error that says so, before any file changes |
| Setting `allowDefaultCredentialsOnNetwork` | Nothing: there are no default credentials | The key is ignored |
| Field `DefaultCredentialsInUse` of `GET /api/v1/whoami` | Nothing: there are no default credentials | The field is absent |
| Security scheme `ApiKey` in the OpenAPI document | `Bearer` or `Session` | A generated client has no API key parameter |
| Setting `sessionTokenEncryptionKey` | Nothing: a session is a row in the database | The key is ignored, and old sessions end |

#### Scripts that sent X-Api-Key

A script that read `apiKey` from `settings.json`, or sent `X-Api-Key`, gets `401` from 2.0.0. Change each one like this:

1. Sign in as the person the script works for, and make a token with a name that says what uses it:

   ```bash
   armada login
   armada token create --name nightly-report
   ```

2. Keep the token where the script's other secrets are, and give it to the script as a variable. Do not write it into the script.
3. Replace the header. The rest of the request stays, unless [REMOVED_IN_2.0.md](REMOVED_IN_2.0.md) names its route:

   ```bash
   # 1.x
   curl -H "X-Api-Key: $ARMADA_API_KEY" http://localhost:7890/api/v1/status
   # 2.0
   curl -H "Authorization: Bearer $ARMADA_TOKEN" http://localhost:7890/api/v1/status
   ```

   A script that runs `armada` needs no header: the CLI reads `ARMADA_TOKEN`.
4. Run it once by hand. `403` with the code `PersonOnly` means that the script does something that a token may not do
   ([below](#some-acts-need-a-person)). A list that comes back empty or short means that the records belong to another tenant or
   person: the API key saw every tenant, and a token sees what its person sees.

#### Some acts need a person

Creating a user or a credential, changing another person's password, email or role, granting authority, restoring a
backup and approving work need a signed-in person in 2.0.0. In 1.x a token could do all of them, so whoever held a copy
of a script's token, or an agent that found it in its environment, could create an administrator or approve its own
work. A script that does one of these with a bearer token is refused with `403` and the code `PersonOnly`. So is changing an employee's `OwnerUserId` or an executive's manager.
Creating a user or a credential, revealing a token, granting authority and changing the remote access settings also need
an elevation, the password given again minutes before; from the CLI and the TUI every act of this kind needs one. The
full list is in [AUTHORITY.md](AUTHORITY.md#acts-that-stay-with-a-person). Two ways remain:

- Sign in with `POST /api/v1/authenticate` and use the session, with `POST /api/v1/account/elevate` where it is needed.
- For approvals over MCP, lend a harness token that kind of approval. An MCP client that called `approve_proposal`,
  `approve_deployment`, `approve_mission_review` or `decide_cli_permission_request` with a token in 1.x is refused until
  then:

```bash
armada token create --kind harness --name "claude on laptop" --approve Proposal,MissionReview
```

  Or change an existing harness token with `PUT /api/v1/credentials/{id}/approvals`. Denying needs no loan. See
  [AUTHORITY.md](AUTHORITY.md#lending-an-approval-to-a-harness-token).

#### Commands on hosts

Running a command you choose, and storing one, are now a person's act too. In 1.x the token of a tenant admin was enough. They
need a signed-in person with a fresh elevation:

- Running one: `POST /api/v1/workspace/vessels/{vesselId}/exec`, a check with `CommandOverride` and its retry, and a fleet action
  that runs a command. `POST /api/v1/harbors/{id}/probe` runs only for the Harbor's owner or a server admin, and only
  a fixed list of version and status commands.
- Storing one, or changing its text: the commands of a workflow profile, a vessel, a fleet action, a tool server, a registry
  package, a merge entry, a battery pack, and of a program that mints a secret.

A token gets `403` with `PersonOnly`, and a session without the elevation `403` with `ElevationRequired`. On an Admiral with
several tenants, a command that can run on the Admiral's own host is for server admins only (`AdmiralHostAdminOnly`).
A stored command then runs without a question, and a change that sets no new command stays as it was, so pipelines and most
scripts keep working. A script that creates profiles or vessels with commands has to be run by a person. See
[AUTHORITY.md](AUTHORITY.md#commands-on-hosts).

#### Stopping everything is a freeze

`stop_all` stopped captains, and the next dispatch started more. A freeze with cancel stops the running work and holds the
rest, also over a restart, until somebody releases it:

```bash
armada freeze tenant --cancel --reason "looking into a bad merge"
armada unfreeze frz_...
```

The loop guards place freezes too: 200 turns and missions under one request, or 2,000 a day in one organization. A
person's own direct dispatch does not count. Change a limit with `armada guard set`, or for the
whole server under `guards` in `settings.json`. See [GUARDS.md](GUARDS.md).

#### Text the server writes

A push or an inbox item arrives in the person's language. Code that looks for an English sentence in one has to use its
`Kind` or message key instead. Over MCP, logs and test output now stand between `[UNTRUSTED ...]` marks.

#### Page numbers are gone

Every list pages with `maxResults` (the size, 10 by default and 1,000 at most), then either `skip` or the
`continuationToken` of the last result. Change each script and program that reads a list:

| Removed | What to use | What an old caller sees |
|---|---|---|
| `pageNumber` in a query or a request body | `continuationToken`, or `skip`: page 3 of 25 is `skip=50` | `400` with the removal notice. Nothing is read or changed |
| `pageSize` in a query or a request body | `maxResults` | The same |
| `pageNumber` and `pageSize` on every MCP tool, and in the `query` of a WebSocket command | The same two names | An error with the removal notice |
| `--page` and `--page-size` on every `armada` command | `--skip` or `--continuation-token`, and `--max-results` | The CLI prints the notice |
| `PageNumber`, `PageSize` and `TotalPages` in a result | `Skip`, `MaxResults` and `ContinuationToken`, which is null on the last page | The fields are absent |
| `PageNumber`, `PageSize` and `TotalPages` in the .NET SDK | The same ([SDK_MIGRATION_2.0.md](SDK_MIGRATION_2.0.md#paging-in-armadaclient)) | The program does not compile |

`PageNumber` on `POST /api/v1/check-runs/sync/github-actions` stays, because it is GitHub's own page. The settings that
bound a read inside Armada, such as `blackBox.sweeper.pageSize`, keep their names. See [ENUMERATION.md](ENUMERATION.md).

#### Personas are employees

2.0.0 has no personas. The database upgrade above moves the stored ones. Change the scripts, programs and settings
templates that use an old name:

| Removed | What to use | What an old caller sees |
|---|---|---|
| `GET /api/v1/personas`, `POST /api/v1/personas/enumerate` | `POST /api/v1/employees/enumerate` | `410` with the removal notice |
| `POST /api/v1/personas` | `POST /api/v1/employees` | The same |
| `GET`, `PUT` and `DELETE /api/v1/personas/{name}` | `GET /api/v1/employees/by-name/{name}`, `PUT /api/v1/employees/{id}`, and `DELETE /api/v1/employees/{id}`, which retires the employee | The same |
| `POST /api/v1/captain-selection/persona-priorities/preview` | `POST /api/v1/captain-selection/employee-priorities/preview` | The same |
| `GET /api/v1/project-profiles/{id}/persona-preview/{persona}` | `GET /api/v1/project-profiles/{id}/employee-preview/{employee}` | The same |
| `persona` in a query or a request body | `employee` (an id or a name), or `duty`; in a pipeline stage `EmployeeName`. The list of missions filters by `employee`. The list of voyages has no such filter and refuses one with `UnknownFilter` | `400` with the removal notice, in a query and in the body of a mission, voyage, pipeline, captain or project profile |
| MCP tools `create_persona`, `get_persona`, `update_persona`, `delete_persona`, `preview_persona_priorities` | `create_employee`, `get_employee`, `update_employee`, `retire_employee`, `preview_employee_priorities` | The removal notice |
| MCP `enumerate` with `entityType` `personas` | `entityType` `employees` | An error |
| MCP argument `persona` on `create_mission`, `update_mission`, `create_fleet_action`, `update_fleet_action`, `get_model_scorecard`, `get_reliability_summary`, `list_model_alerts`, `list_stage_outcomes`, `preview_captain_selection` and `reclassify_stage_outcomes`, and `personas` on `evaluate_captain` | `employee`, and `employees` | The removal notice |
| WebSocket commands `create_persona`, `get_persona`, `update_persona`, `delete_persona` | `create_employee`, `get_employee`, `update_employee`, `retire_employee` | An error with the removal notice |
| `armada persona list`, `show`, `priorities`, `ladder` and `stage-time` | `armada employee` with the same subcommand | The CLI prints the notice |
| `--persona` on `armada mission create` and `armada voyage create` | `--employee` | The same |
| `Mission.Persona`, and `persona` in the events `mission.changed`, `mission.attempt_changed` and `mission.repaired` | `EmployeeId`, `EmployeeName` (the name at the time) and `Duty` | The field is absent |
| `PipelineStage.PersonaName` | `EmployeeId`, `EmployeeName` and `Duty` | The field is absent, and a pipeline sent with it is refused with `400` |
| `ProjectProfile.PersonaOverrides` | `ProjectProfile.EmployeeOverrides` | The same |
| `Captain.AllowedPersonas`, and `allowedPersonas` on `create_captain` and `update_captain` | `AllowedDuties`, a list of duties; an empty list allows every duty | The same over REST. MCP answers the removal notice |
| `Captain.PreferredPersona`, and `preferredPersona` on `create_captain` and `update_captain` | The captain priorities of the employee | The same |
| `PersonasClient` in the .NET SDK (`client.Personas`) | `EmployeesClient` (`client.Employees`) | The program does not compile |

A REST script changes like this. An employee is created with its duties, because without any it gets `General`, whose work
Armada does not check ([DUTIES.md](DUTIES.md#the-duties), and [EMPLOYEES.md](EMPLOYEES.md#built-in-employees) for the duty
that fits each template):

```text
1.x  POST /api/v1/personas                 {"Name":"Docs Reviewer","PromptTemplateName":"persona.judge"}
2.0  POST /api/v1/employees                {"Name":"Docs Reviewer","PromptTemplateName":"employee.judge","Duties":["Judge"]}

1.x  PUT /api/v1/personas/Docs%20Reviewer  the whole persona
2.0  GET /api/v1/employees/by-name/Docs%20Reviewer, then PUT /api/v1/employees/{Id}  {"StageBudgetMinutes":30}

1.x  POST /api/v1/missions                 {"Title":"Read the docs","Persona":"Docs Reviewer"}
2.0  POST /api/v1/missions                 {"Title":"Read the docs","Employee":"Docs Reviewer"}
```

`DELETE` retires the employee for good, and its name stays taken. A script that deletes a persona and creates it again gets
`409` with the code `DuplicateEntity`. Let it keep the employee and update it. The same conversion for the .NET SDK is in
[SDK_MIGRATION_2.0.md](SDK_MIGRATION_2.0.md#from-clientpersonas).

A captain that may not do a duty is now reported with the code `DutyNotAllowed` and the text "duty not allowed".

#### Escalation to a better captain is tier-up

A retry on a more capable captain is now called a tier-up. Escalation rules are removed: see
[below](#escalation-rules-are-event-triggers).

| Removed | What to use |
|---|---|
| `escalationLadder` on a persona | `ladder` on an employee |
| Settings `maxEscalations`, `escalateOnOpenEndpointBreaker` | `maxTierUps`, `tierUpOnOpenEndpointBreaker` |
| Settings `persona` and `escalationsInARow` below `modelAlerts.thresholds` | `employee` and `tierUpsInARow` |
| `Mission.EscalationCount`, `EscalatedFromCaptainId`, `EscalatedFromModel`, `EscalatedFromLoginId`, `ReworkEscalated`, and the same members of the mission events | `TierUpCount`, `TieredUpFromCaptainId`, `TieredUpFromModel`, `TieredUpFromLoginId`, `ReworkTieredUp` |
| Events `mission.escalated` and `mission.stage_escalated_for_time` | `mission.tiered_up` and `mission.stage_tiered_up_for_time`. A filter by a new name also finds the stored events with the old one |
| `armada model-profile update --escalate-after-resumes`, `EscalateAfterResumes` | `--tier-up-after-resumes`, `TierUpAfterResumes` |
| The values `RerouteThenEscalate`, `Escalated`, `EscalationsInARow`, `RemoveFromPersona` and the push category `MissionEscalated` | `RerouteThenTierUp`, `TieredUp`, `TierUpsInARow`, `RemoveFromEmployee` and `MissionTieredUp` |
| Scorecard metrics `escalations.*` | `tierUps.*` |
| Metric `armada_stage_escalations_total` | `armada_stage_tier_ups_total` |

On its first start the Admiral writes the new names into `settings.json` and keeps the old file beside it as
`settings.json.before-2.0-<UTC timestamp>`. Where `settings.json` comes from a template at every start, old keys are read in
the same way on each start; change the template. Migrations 164 and 165 rename the columns and the stored values.

#### Escalation rules are event triggers

The `escalationRules` setting, which logged or posted to a URL when a captain stalled, a mission ran over, failed or
exhausted its recovery, or the pool ran out, is removed. The Admiral writes an event for each of those, and an Event
trigger wakes an employee on it ([TRIGGERS.md](TRIGGERS.md)); a notification endpoint tells a person.

| Rule trigger | Event |
|---|---|
| `CaptainStalled` | `captain.stalled` |
| `MissionOverdue` | `mission.stage_over_budget` |
| `MissionFailed` | `mission.failed` |
| `RecoveryExhausted` | `mission.recovery_exhausted` (new) |
| `PoolExhausted` | `pool.exhausted` and `pool.recovered` (new), once per change, per tenant |

```bash
armada trigger create --name failures --kind Event --events mission.failed,mission.recovery_exhausted \
  --target Employee --employee "Site Reliability"
```

`armada config set escalationRules` prints the removal notice, and the key is ignored in `settings.json`. Migration 239
creates `triggers` and `trigger_fires`; migration 240 adds `max_standing_orders`, `max_wakes_per_day` and `max_triggers` to
`tenant_entitlements` (null means no limit).

#### Prompt templates are renamed

Migration 168 renames every stored `persona.*` template to `employee.*` in place, so `persona.judge` becomes
`employee.judge` and keeps your text. It rewrites the two old placeholders in every template, and the template names in
personas, employees and project-profile overrides. If you already had a template with the new name, yours moves to that
name with `.custom` at the end, and what used it follows.

Change scripts and files outside Armada that name a `persona.*` template or an old placeholder. `armada doctor` lists
each stored template that holds a placeholder Armada does not fill.

From 2.0.0 a revision of an employee holds the text of its prompt template. Editing or resetting a template writes one
revision for each employee that uses it. Rolling an employee back does not change the template, because other employees
may use it. To get an old text back, edit the template.

#### The `persona` metric label is now `duty`

Six metrics named the persona in a label. From 2.0.0 they name the duty instead, so the number of label values stays fixed
however many employees you have. One of the six also has a new name:

- `armada_stage_outcomes_total`
- `armada_stage_attempts_duration_seconds`
- `armada_stage_repairs_total`
- `armada_stage_tier_ups_total`, which was `armada_stage_escalations_total` in 1.x
- `armada_missions_slot_wait_seconds`
- `armada_missions_queue_seconds`

| `persona` in 1.x | `duty` in 2.0.0 |
|---|---|
| `Worker` | `Build` |
| `Architect` | `Plan` |
| `Product Manager` | `Specify` |
| `Test Engineer` | `Test` |
| `Linter` | `Lint` |
| `Usability Engineer` | `ReviewUsability` |
| `Judge` | `Judge` |
| `Recorder` | `Record` |
| A persona of your own | The duty of the built-in template it was built on, else `General` |
| `none` on the two mission metrics | `Build` |

The four stage metrics reported a name with a space in it as `Other`, so Product Manager, Test Engineer and Usability
Engineer have numbers of their own there for the first time.

Change your own dashboards, alerts and recording rules. For example, `sum by (persona) (...)` becomes `sum by (duty) (...)`,
`persona="Worker"` becomes `duty="Build"`, and a panel on `armada_stage_escalations_total` reads
`armada_stage_tier_ups_total`. The Grafana dashboards that come with Armada already read `duty`: take the new
files from `docker/armada/observability/grafana/dashboards/` if you copied them. Prometheus keeps what it stored before the
upgrade under `persona`, so a graph by duty begins at the upgrade.

No metric names an employee. See the reliability page of the dashboard for numbers per employee.

2.0.0 also adds metrics for the organization and for WebSocket commands. See [TELEMETRY.md](TELEMETRY.md#organization).

#### The built-in organization

On its first start 2.0.0 gives each tenant [the company structure](#the-company-structure): a CEO, which was Ask Armada, the
managers below it, and the built-in employees below them. A tenant created later gets it when it is created. If one of your
employees already has such a name, the built-in one keeps its old name, or is named `<name> (built-in)` when it is new. Your own
personas report to the CEO. Employees that you moved, or that you made a root, stay where they are.

The template `ask.system` is now `executive.system`, and every executive reads it at the start of a turn. Your text is kept,
and executives and project-profile overrides that name it follow. If you already had a template called `executive.system`,
yours moves to `executive.system.custom`.

#### The company structure

The built-in employees are organized as a company ([EMPLOYEES.md](EMPLOYEES.md#the-company-structure)):

| Before | Now | Reports to |
|---|---|---|
| Ask Armada | CEO | |
| (new) | VP Engineering | CEO |
| (new) | Engineering Manager | VP Engineering |
| Worker | Software Engineer | Engineering Manager |
| Architect | Principal Architect | Engineering Manager |
| Test Engineer | QA Engineer | Engineering Manager |
| Linter | Code Quality Engineer | Engineering Manager |
| Judge | Code Reviewer | Engineering Manager |
| (new) | Release Engineer | VP Engineering |
| (new) | VP Product | CEO |
| Product Manager | Product Manager | VP Product |
| Usability Engineer | UX Designer | VP Product |
| Recorder | Technical Writer | VP Product |

- **From 1.x** you do nothing: the first start of 2.0.0 makes it.
- **A tenant that already runs 2.0.0** with the built-in employees directly below Ask Armada is asked once. On the next start of the
  Admiral, Needs You shows "Reorganize into the company structure" with every change it would make. Approve it to make them, or deny
  it to keep the organization as it is. A denial is remembered and Armada does not ask again.
- **At any time** a tenant admin can do it in the dashboard, at the top of **Organization**, or from the CLI:

  ```bash
  armada org adopt-company --server https://armada.example.com --dry-run   # lists the changes and makes none
  armada org adopt-company --server https://armada.example.com
  ```

The reorganization changes employees in place. They keep their ids, prompts, captain priorities, ladders, limits, history and
conversations, and a title or description that you wrote stays. A built-in employee whose name is not one that Armada gave, or
whose new name another employee has, keeps its name and still moves to its manager. Your own employees stay where they are. A
retired built-in employee is not added again. It is a signed-in person's act and needs a tenant admin; the CLI and the TUI ask for
the password. While a [freeze](FREEZES.md) holds the tenant or the server it is refused and the item keeps waiting. An employee
under a freeze of its own keeps its name and place, and the answer says so: release the freeze and run it again.

Old names keep working: `armada executive say "Ask Armada" ...`, `Worker` on a pipeline stage and `@judge` in a chat find the same
employee as before. A script that compares the name in an answer needs the new one. Compare the `duty` of a mission or the id of
the employee instead.

#### Ask threads are conversations

In 2.0.0 people talk to executives ([EXECUTIVES.md](EXECUTIVES.md)). A thread of Ask Armada is a conversation with the built-in executive, the CEO, and its id, messages,
proposals and tracked work are kept. Links to `/ask/{id}` still open it.

| 1.x | 2.0.0 |
|---|---|
| `/api/v1/ask/threads/...` | `/api/v1/conversations/...`, with the same paths below it except for the three rows that follow |
| `.../messages/{messageId}/tool-calls/enumerate` and `.../turn/tool-calls/enumerate` | `.../tool-calls/enumerate` with `MessageId` or `TurnId` |
| `PUT .../cli-permission-policy` with `Policy` | `PUT /api/v1/conversations/{id}` with `CliPermissionPolicy` |
| `GET /api/v1/ask/quick-actions` | `GET /api/v1/conversations/actions` |
| `ThreadId` in bodies and events | `ConversationId`. A request that still sends `threadId` answers `400` with the removal notice |
| Events `ask.chunk`, `ask.message`, `ask.thinking`, `ask.tool`, `ask.work`, `ask.thread` | `conversation.chunk`, `.message`, `.thinking`, `.tool`, `.work`, `conversation.changed` |
| Events `ask.turn`, `ask.proposal` | `turn.changed`, `proposal.changed` |
| MCP tools named `*_ask_*` | `create_conversation`, `get_conversation`, `update_conversation`, `delete_conversation`, `send_conversation_message`, `cancel_turn`, `summarize_conversation`, `mark_conversation_read`, `run_conversation_action`, `approve_proposal`, `deny_proposal`, and `enumerate` for every list |
| Settings `ask.*` | `executives.*` |
| Settings `retention.askThreadArchiveAfterDays`, `retention.askThreadDeleteAfterDays` | `retention.conversationArchiveAfterDays`, `retention.conversationDeleteAfterDays` |
| Inbox kind `ask_proposal`, push category `AskProposal` | `proposal`, `Proposal` |

The upgrade renames the tables and moves the values in `settings.json` and in registered devices. Where `settings.json` is
written from a template at every start, change the template. A removed route answers `410`, and a removed tool or command the
same notice, each with its replacement. If you allowed Armada's tools by name in a captain's own configuration, allow the new
names.

Everyone in the tenant may talk to the built-in executive until an administrator names its owner (`OwnerUserId`). From then on
only the owner, the members of its office and the tenant admins may.

Sending a message while a turn runs answers `202` with `TurnId` null and a `QueuePosition`, where 1.x answered `409`. At most
50 messages wait in a conversation. A conversation without a captain starts its turn on the executive's own routing. A freeze
holds turns until it is lifted; they are not refused.

#### Planning sessions are conversations

Planning sessions and backlog refinement sessions are gone. Planning is a conversation on a vessel with any employee you
can see: **Plan** on a vessel's Workspace, **Plan This** on a backlog item and **Plan Hotfix** on an incident open one with
the planning prompt as a draft. A conversation on a vessel reads the code in a reading dock, a checkout made at its first
turn on the Admiral or on a Harbor, reclaimed when the conversation is archived, deleted, or idle for
`conversations.readingDockIdleMinutes` (default 120). Nothing lands from it.

Migration 221 carries every stored session over as an archived conversation of the built-in executive with the same id
(`psn_` or `ors_`), private to the person who held it (a session whose person was deleted goes to the tenant's first
administrator), with its messages. A captain a session still held is idle again. A session with no tenant, or whose tenant
has no user left, is not carried over; the upgrade report counts it and the backup holds it. The tables
`planning_sessions`, `planning_session_messages`, `objective_refinement_sessions` and `objective_refinement_messages`,
and the columns `voyages.source_planning_session_id`, `voyages.source_planning_message_id`,
`objectives.planning_session_ids_json` and `objectives.refinement_session_ids_json` are dropped at the end.

| 1.x | 2.0.0 |
|---|---|
| `/api/v1/planning-sessions/...`, `/api/v1/objective-refinement-sessions/...`, `/api/v1/objectives/{id}/refinement-sessions...` | `/api/v1/conversations/...` (`VesselId`, `ObjectiveId`); the old routes answer `410` |
| `/api/v1/backlog/...` | `/api/v1/objectives/...`; the old routes answer `410` |
| MCP `list_backlog`, `get_backlog_item`, `create_backlog_item`, `update_backlog_item`, `reorder_backlog_items`, `delete_backlog_item` | `list_objectives`, `get_objective`, `create_objective`, `update_objective`, `reorder_objectives`, `delete_objective` |
| MCP refinement and planning handoff tools (`*_backlog_refinement_*`, `*_backlog_planning_session*`) | `create_conversation` and `send_conversation_message`; `enumerate` with `conversations` or `conversation_messages` |
| Voyage `SourcePlanningSessionId`, `SourcePlanningMessageId` | `SourceConversationId`, `SourceMessageId` (the values are kept) |
| Objective `PlanningSessionIds`, `RefinementSessionIds` | `ConversationIds` (both lists, joined) |
| Captain states `Planning`, `Refining`; captain fields `SupportsPlanningSessions`, `PlanningSessionSupportReason` | Nothing |
| Settings `planningSessionInactivityTimeoutMinutes`, `planningSessionAbandonmentTimeoutMinutes`, `planningSessionRetentionDays` | Nothing; the keys are ignored |
| Events `planning-session.*`, `objective-refinement-session.*` | The conversation events |
| Harbor job kinds `Planning`, `Refinement` | `AskTurn` (a turn in a reading dock). Stored rows read as `Unknown` |
| `/planning`, `/dispatch?tab=planning` | `/executives` |
| `/planning/{id}`, `/dispatch?tab=planning&session={id}` | `/conversations/{id}` |

The `armada backlog` commands keep their names and call the objective routes. The SDK methods that went are listed in
[SDK_MIGRATION_2.0.md](SDK_MIGRATION_2.0.md).

#### Signals are events and findings

Signals are gone. What Armada itself wrote as a signal is an event, and a defect that one employee finds in another's work is a
finding ([REST_API.md](REST_API.md#findings)) that must be answered.

Migration 255 carries the stored signals over as events with the id `evt_` followed by the signal's id, with their time, tenant,
owner and captain: assignments, progress lines, recovery attempts, launches and recoveries that failed, escalations, and what
somebody sent. The read mark and the sender of a message between two captains are not kept. Signals that report the outcome of a
mission or the failure of a job repeated an event that is already there, and `Heartbeat` said nothing, so they are not copied; the
backup holds them. The table `signals` is dropped at the end.

| 1.x | 2.0.0 |
|---|---|
| `GET` and `POST /api/v1/signals/...` | `/api/v1/events/...` to read; `POST /api/v1/messages` to tell an employee something. The old routes answer `410` |
| MCP `send_signal`, `delete_signals`; `enumerate` with `signals`, `signalType`, `toCaptainId`, `unreadOnly`, `includeMessage` | `send_message`; `delete_events`; `enumerate` with `events` and `eventType` |
| WebSocket `list_signals`, `send_signal` | `list_events`, `send_message` |
| `RecentSignals` in the status answer | `RecentEvents` |
| Signals of type `Assignment`, `Progress` | Events `mission.assigned`, `captain.recovery_attempted`, `captain.progress` |
| Signals of type `Completion`, `Error` | The events of the mission or job, with the reason in the message; `mission.launch_failed`, `captain.recovery_abandoned` and `escalation.fired` |
| `/signals`, `/signals/{id}`, `/activity?source=signals` | `/activity?source=events` |
| `signals.json` in a tenant export | Nothing; the events of the tenant are in `events.json` |

A review that asks for changes now files its findings as records, and the rework must answer each one. A handoff artifact
written before the upgrade still reads (`SchemaVersion` 1, no `FindingId`).

#### Unknown list filters are refused

A list request that sends a filter its list does not take now answers `400` with `UnknownFilter` where 1.x ignored it, for
example `TenantId` on `POST /api/v1/users/enumerate` or `userId` on `GET /api/v1/objectives`. The message names the filters the
list takes. A value the filter cannot have, such as `status=Runing` or `createdAfter=yesterday`, answers `400` with
`FilterValueInvalid` and names the values; 1.x answered an empty list, or ignored it.

#### A mission on its own refuses the fields of a voyage

`POST /api/v1/missions` with `key`, `parentKey`, `ownedPaths`, `estimate` or `verifier` answers `400`; it ignored them before.
They are read for the missions of a voyage (`POST /api/v1/voyages`). A mission with neither a title nor a description is refused too.

#### A voyage needs a vessel and a mission

`POST /api/v1/voyages` and MCP `dispatch` without a vessel or without missions answer `400`. 1.x created an empty voyage, and dropped
the missions of a request that named no vessel. Send `Draft: true` (`draft` over MCP) to create a voyage empty and add its missions later.

A "not found" message names the id that was asked for (`Vessel not found: vsl_abc`) where the request names one. The same text
answers for a record of another tenant. Branch on the code `NotFound`, not on the message.

#### Smaller things that are refused now

- **A stage or mission for an employee that does not exist.** Starting work with it is refused, where 1.x ran the stage without a
  check. One for a duty that nobody holds answers `400` with `NoEmployeeForDuty`.
- **`POST /api/v1/blackbox/storage/migrate` without `To`** answers `400`.
- **A vessel's `RepoUrl`** may not start with `-` or hold spaces or control characters.
- **A short password that an administrator sets for somebody.** It needs at least eight characters. Passwords that exist keep
  working.
- **A local merge or a push to a protected branch.** With `RequirePullRequestForProtectedBranches` on, set the landing mode to
  `PullRequest` or `MergeQueue`. With `RequireMergeQueueForReleaseBranches` on, a release branch lands through the merge
  queue only. See [MERGING.md](MERGING.md#protected-branches).
- **A factory reset** (`POST /api/v1/server/reset`) on PostgreSQL (`400` `FactoryResetSqliteOnly`) or while a captain works (`409`
  `FactoryResetWorkRunning`).
- **A client of another contract version.** A request whose `X-Armada-Contract` names another major version answers `422` with
  `ContractMismatch`. A request without the header is served.

#### The CLI does not replace a server that you named

If the server from `--server`, `ARMADA_SERVER_URL`, `ARMADA_URL` or a profile does not answer, a command fails and says so. 1.x
started an Admiral in its place when the address was one of your own computer. Only a command with no server named may do that now.

#### CLI commands that print no list refuse the paging options

`--max-results`, `--skip` and `--continuation-token` were accepted by many commands that do not page, and did nothing there.

#### CLI commands that delete or stop something ask first

`armada fleet remove`, `voyage cancel`, `vessel remove`, `token revoke`, `server stop`, `server restart`, `freeze --cancel` and
every other command of this kind say what goes with the act and ask. A script passes `--yes` (`-y`). Without a terminal, or
with `--json`, a command without `--yes` changes nothing and exits 1.

#### The dashboard, mobile app and VS Code

- `/ask` and `/ask/{id}` open `/executives` and `/conversations/{id}`, in the dashboard, the mobile app and VS Code.
- Settings > Credentials is now Settings > Access; `?tab=credentials` still opens it.
- Settings has five tabs, each holding sections: Server, Access (tokens, Users, Tenants), Security (Vault, CLI Tool
  Permissions, Auto-approve, Guards), Integrations (Chat, Notifications, Outside Agents) and Diagnostics (the checks,
  Storage). A bookmark to an old tab, such as `/server?tab=vault`, opens its section; the table is in
  [DASHBOARD_NAVIGATION.md](DASHBOARD_NAVIGATION.md#settings-moved).
- "Ask an Executive About This Failure" in VS Code, and the other prompts that open a conversation, fill in the message
  and wait for you to press Send.
- The mobile app never shows a token. Create, show and replace tokens in the dashboard, the CLI or the TUI.

#### The TUI

`/ask` opens Executives, and `/approvals` and `Ctrl+A` open Needs You filtered to decisions. The Credentials tab is called
Access. A remembered screen that no longer exists opens Home.

#### Harbors and the Proxy

A Harbor that links with a personal token is refused. Pair it again: in the Harbor app, open Settings > General and choose
**Pair This Harbor...**.

A password cannot be changed through the Proxy, the first password of a new account included. Open the Admiral directly.

#### What a 1.x client shows

Update every client with the Admiral. A 1.x client still signs in to a 2.0.0 Admiral, because health, sign-in and
`whoami` keep their paths. It then fails on the first call whose route 2.0.0 removed, and on every list it asks for by
page number. A list it asks for without a page number returns the first 10 records. The table says what its user sees.

| 1.x client | First calls | What its user sees | What to do |
|---|---|---|---|
| VS Code extension | Health | It does not connect: "This extension is too old for the Armada Admiral 2.0.0 ... Update the Armada extension." | Install the 2.0.0 extension |
| CLI | Health, then the command's route | `armada status`, `armada go` and other commands whose request did not change work. `armada persona`, `armada mission create` and `armada voyage create` (with or without `--persona`), the missions in `armada voyage show`, and `--page` or `--page-size` on any command print the removal notice, which names the replacement and says to update. **A list without those options shows only the first 10 records and says "Page 1 of 1"**; the total beside it is right | Install the 2.0.0 CLI |
| TUI | Health and `whoami` | It signs in, and Dashboard opens. A screen with a list, or whose route is gone, shows the removal notice, cut to one line in a table. **Settings** says "Failed to load server settings" and gives no reason | Install the 2.0.0 CLI, which holds the TUI |
| Mobile app | Tenant lookup, sign-in, `whoami`, then Home's reads | The tenant lookup answers the removal notice, so a person who signs in with an email address cannot. One who is already signed in opens Home. A screen with a list, or whose route is gone, shows the notice. A Home card whose read fails is left out, with no message | Update the app from the store |
| .NET SDK | Whatever the program calls | `ArmadaApiException` with code `Removed` and the removal notice as its message: status 410 for a removed route, 400 for a removed field or a page number. Three things fail without the notice. A list read without a page returns the first 10 records. `Server.GetSettingsAsync` and `StageOutcomes.ListAsync` can throw `ArmadaApiException` with code `invalid_response`, because some values have new names. A removed field reads as its default, so every `PipelineStage.PersonaName` reads `Worker` | Move to the 2.0.0 package |
| .NET SDK socket | The WebSocket handshake | It connects. A removed command answers `command.error` with the notice. An event type that 2.0.0 renamed never arrives, and nothing says so | Move to the 2.0.0 package |
| Harbor | The link handshake | A 2.0.0 Admiral refuses it. The tray icon says "Disconnected from ... (retrying)". The window says "Disconnected" and "The connection to the Admiral closed. Trying again in 3 seconds." The reason, which says to install Harbor 2.0.0, is in the **Activity** list below that and in its log | Install the 2.0.0 Harbor on each machine |

The dashboard is served by the Admiral, so it always matches. Reload a tab that was open during the upgrade.
Bookmarks to a persona open the employee it became. The addresses that 1.2.0 had replaced, such as `/fleets` or `/checks`,
no longer redirect and open Not Found; [DASHBOARD_NAVIGATION.md](DASHBOARD_NAVIGATION.md) lists where each one went.

Two behaviors are new for everyone:

- `POST /api/v1/tenants` with an `Owner` creates that user as the tenant admin instead of seeding `admin@armada`. A
  request without `Owner` is unchanged.
- A pending mission of a tenant you set to `Suspended` or `PendingDeletion` waits (`TenantSuspended`) instead of
  starting, and the tenant's users and credentials stop authenticating until it is `Active` again.

If you are going to run a hosted Admiral shared by unrelated tenants, read [HOSTED_MODE.md](HOSTED_MODE.md) before you
turn on `hostedMode`: it requires a Harbor for every captain launch.

#### Every removed name

A removal notice links to this document. Find the name it gave you here. The list comes from the product, so it holds
every name that answers with a notice and what replaced it.

<!-- BEGIN GENERATED: removed names (scripts/common/generate-api-surface.sh) -->

**REST routes**

| Removed | What to use | Removed in |
|---|---|---|
| `DELETE /api/v1/ask/threads/{id}` | DELETE /api/v1/conversations/{id} | 2.0.0 |
| `DELETE /api/v1/backlog/{id}` | DELETE /api/v1/objectives/{id} | 2.0.0 |
| `DELETE /api/v1/objective-refinement-sessions/{id}` | DELETE /api/v1/conversations/{id} | 2.0.0 |
| `DELETE /api/v1/personas/{name}` | DELETE /api/v1/employees/{id}, which retires the employee | 2.0.0 |
| `DELETE /api/v1/planning-sessions/{id}` | DELETE /api/v1/conversations/{id} | 2.0.0 |
| `DELETE /api/v1/signals/{id}` | DELETE /api/v1/events/{id} | 2.0.0 |
| `GET /api/v1/ask/quick-actions` | GET /api/v1/conversations/actions | 2.0.0 |
| `GET /api/v1/ask/threads/{id}` | GET /api/v1/conversations/{id} | 2.0.0 |
| `GET /api/v1/ask/threads/{id}/work/{workId}` | GET /api/v1/conversations/{id}/work/{workId} | 2.0.0 |
| `GET /api/v1/backlog` | POST /api/v1/objectives/enumerate | 2.0.0 |
| `GET /api/v1/backlog/{id}` | GET /api/v1/objectives/{id} | 2.0.0 |
| `GET /api/v1/objective-refinement-sessions/{id}` | GET /api/v1/conversations/{id} | 2.0.0 |
| `GET /api/v1/personas` | POST /api/v1/employees/enumerate | 2.0.0 |
| `GET /api/v1/personas/{name}` | GET /api/v1/employees/by-name/{name} | 2.0.0 |
| `GET /api/v1/planning-sessions/{id}` | GET /api/v1/conversations/{id} | 2.0.0 |
| `GET /api/v1/project-profiles/{id}/persona-preview/{persona}` | GET /api/v1/project-profiles/{id}/employee-preview/{employee} | 2.0.0 |
| `GET /api/v1/signals` | POST /api/v1/events/enumerate | 2.0.0 |
| `GET /api/v1/signals/{id}` | GET /api/v1/events/{id} | 2.0.0 |
| `POST /api/v1/ask/threads` | POST /api/v1/conversations | 2.0.0 |
| `POST /api/v1/ask/threads/delete/multiple` | POST /api/v1/conversations/delete/multiple | 2.0.0 |
| `POST /api/v1/ask/threads/enumerate` | POST /api/v1/conversations/enumerate | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/actions` | POST /api/v1/conversations/{id}/actions | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/cancel` | POST /api/v1/conversations/{id}/cancel | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/messages` | POST /api/v1/conversations/{id}/messages | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/messages/enumerate` | POST /api/v1/conversations/{id}/messages/enumerate | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/messages/{messageId}/tool-calls/enumerate` | POST /api/v1/conversations/{id}/tool-calls/enumerate with messageId | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/proposals/enumerate` | POST /api/v1/conversations/{id}/proposals/enumerate | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/proposals/{pid}/approve` | POST /api/v1/conversations/{id}/proposals/{pid}/approve | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/proposals/{pid}/reject` | POST /api/v1/conversations/{id}/proposals/{pid}/deny | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/read` | POST /api/v1/conversations/{id}/read | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/summarize` | POST /api/v1/conversations/{id}/summarize | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/turn/tool-calls/enumerate` | POST /api/v1/conversations/{id}/tool-calls/enumerate with the running turnId | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/unread` | POST /api/v1/conversations/{id}/unread | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/work/enumerate` | POST /api/v1/conversations/{id}/work/enumerate | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/work/{workId}/missions/enumerate` | POST /api/v1/conversations/{id}/work/{workId}/missions/enumerate | 2.0.0 |
| `POST /api/v1/ask/threads/{id}/work/{workId}/targets/enumerate` | POST /api/v1/conversations/{id}/work/{workId}/targets/enumerate | 2.0.0 |
| `POST /api/v1/backlog` | POST /api/v1/objectives | 2.0.0 |
| `POST /api/v1/backlog/enumerate` | POST /api/v1/objectives/enumerate | 2.0.0 |
| `POST /api/v1/backlog/reorder` | POST /api/v1/objectives/reorder | 2.0.0 |
| `POST /api/v1/backlog/{id}/refinement-sessions` | POST /api/v1/conversations with objectiveId | 2.0.0 |
| `POST /api/v1/backlog/{id}/refinement-sessions/enumerate` | POST /api/v1/conversations/enumerate with objectiveId | 2.0.0 |
| `POST /api/v1/captain-selection/persona-priorities/preview` | POST /api/v1/captain-selection/employee-priorities/preview | 2.0.0 |
| `POST /api/v1/captains/stop-all` | POST /api/v1/freezes with Scope Tenant and Cancel | 2.0.0 |
| `POST /api/v1/objective-refinement-sessions/{id}/apply` | PUT /api/v1/objectives/{id} | 2.0.0 |
| `POST /api/v1/objective-refinement-sessions/{id}/messages` | POST /api/v1/conversations/{id}/messages | 2.0.0 |
| `POST /api/v1/objective-refinement-sessions/{id}/messages/enumerate` | POST /api/v1/conversations/{id}/messages/enumerate | 2.0.0 |
| `POST /api/v1/objective-refinement-sessions/{id}/stop` | PUT /api/v1/conversations/{id} with Archived | 2.0.0 |
| `POST /api/v1/objective-refinement-sessions/{id}/summarize` | POST /api/v1/conversations/{id}/summarize | 2.0.0 |
| `POST /api/v1/objectives/{id}/refinement-sessions` | POST /api/v1/conversations with objectiveId | 2.0.0 |
| `POST /api/v1/objectives/{id}/refinement-sessions/enumerate` | POST /api/v1/conversations/enumerate with objectiveId | 2.0.0 |
| `POST /api/v1/personas` | POST /api/v1/employees | 2.0.0 |
| `POST /api/v1/personas/enumerate` | POST /api/v1/employees/enumerate | 2.0.0 |
| `POST /api/v1/planning-sessions` | POST /api/v1/conversations with vesselId | 2.0.0 |
| `POST /api/v1/planning-sessions/enumerate` | POST /api/v1/conversations/enumerate with vesselId | 2.0.0 |
| `POST /api/v1/planning-sessions/{id}/dispatch` | plan review, for a plan submitted in the conversation | 2.0.0 |
| `POST /api/v1/planning-sessions/{id}/messages` | POST /api/v1/conversations/{id}/messages | 2.0.0 |
| `POST /api/v1/planning-sessions/{id}/messages/enumerate` | POST /api/v1/conversations/{id}/messages/enumerate | 2.0.0 |
| `POST /api/v1/planning-sessions/{id}/stop` | PUT /api/v1/conversations/{id} with Archived | 2.0.0 |
| `POST /api/v1/planning-sessions/{id}/stop-turn` | POST /api/v1/conversations/{id}/cancel | 2.0.0 |
| `POST /api/v1/planning-sessions/{id}/summarize` | POST /api/v1/conversations/{id}/summarize | 2.0.0 |
| `POST /api/v1/signals` | POST /api/v1/messages | 2.0.0 |
| `POST /api/v1/signals/delete/multiple` | POST /api/v1/events/delete/multiple | 2.0.0 |
| `POST /api/v1/signals/enumerate` | POST /api/v1/events/enumerate | 2.0.0 |
| `PUT /api/v1/ask/threads/{id}` | PUT /api/v1/conversations/{id} | 2.0.0 |
| `PUT /api/v1/ask/threads/{id}/cli-permission-policy` | PUT /api/v1/conversations/{id} with CliPermissionPolicy | 2.0.0 |
| `PUT /api/v1/backlog/{id}` | PUT /api/v1/objectives/{id} | 2.0.0 |
| `PUT /api/v1/personas/{name}` | PUT /api/v1/employees/{id} | 2.0.0 |
| `PUT /api/v1/signals/{id}/read` | nothing: an event has no read state | 2.0.0 |

**MCP tools**

| Removed | What to use | Removed in |
|---|---|---|
| `apply_backlog_refinement_summary` | update_objective | 2.0.0 |
| `approve_ask_proposal` | approve_proposal, with a token that was lent approval | 2.0.0 |
| `cancel_ask_turn` | cancel_turn | 2.0.0 |
| `create_ask_thread` | create_conversation | 2.0.0 |
| `create_backlog_item` | create_objective | 2.0.0 |
| `create_backlog_planning_session` | create_conversation with vesselId | 2.0.0 |
| `create_backlog_refinement_session` | create_conversation with objectiveId | 2.0.0 |
| `create_persona` | create_employee | 2.0.0 |
| `delete_ask_thread` | delete_conversation | 2.0.0 |
| `delete_ask_threads` | delete_conversation, once for each | 2.0.0 |
| `delete_backlog_item` | delete_objective | 2.0.0 |
| `delete_persona` | retire_employee | 2.0.0 |
| `delete_signals` | delete_events | 2.0.0 |
| `dispatch_backlog_planning_session` | dispatch | 2.0.0 |
| `get_ask_thread` | get_conversation | 2.0.0 |
| `get_ask_work` | get_lineage, or GET /api/v1/conversations/{id}/work/{workId} | 2.0.0 |
| `get_backlog_item` | get_objective | 2.0.0 |
| `get_backlog_planning_session` | get_conversation | 2.0.0 |
| `get_backlog_refinement_session` | get_conversation | 2.0.0 |
| `get_persona` | get_employee | 2.0.0 |
| `inbox` | enumerate with entityType inbox | 1.3.0 |
| `list_ask_messages` | enumerate with entityType conversation_messages | 2.0.0 |
| `list_ask_proposals` | enumerate with entityType proposals | 2.0.0 |
| `list_ask_quick_actions` | the actions named in the description of run_conversation_action | 2.0.0 |
| `list_ask_threads` | enumerate with entityType conversations | 2.0.0 |
| `list_ask_tool_calls` | enumerate with entityType conversation_tool_calls | 2.0.0 |
| `list_ask_work` | enumerate with entityType lineages | 2.0.0 |
| `list_ask_work_missions` | get_lineage | 2.0.0 |
| `list_ask_work_targets` | get_lineage | 2.0.0 |
| `list_backlog` | list_objectives | 2.0.0 |
| `list_backlog_planning_session_messages` | enumerate with entityType conversation_messages | 2.0.0 |
| `list_backlog_refinement_session_messages` | enumerate with entityType conversation_messages | 2.0.0 |
| `list_backlog_refinement_sessions` | enumerate with entityType conversations | 2.0.0 |
| `list_cli_permission_requests` | enumerate with entityType cli_permission_requests | 1.3.0 |
| `list_cli_permission_rules` | enumerate with entityType cli_permission_rules | 1.3.0 |
| `mark_ask_thread_read` | mark_conversation_read | 2.0.0 |
| `preview_persona_priorities` | preview_employee_priorities | 2.0.0 |
| `reject_ask_proposal` | deny_proposal | 2.0.0 |
| `reorder_backlog_items` | reorder_objectives | 2.0.0 |
| `restore` | POST /api/v1/restore from a signed-in session | 2.0.0 |
| `run_ask_quick_action` | run_conversation_action | 2.0.0 |
| `send_ask_message` | send_conversation_message | 2.0.0 |
| `send_backlog_refinement_message` | send_conversation_message | 2.0.0 |
| `send_signal` | send_message | 2.0.0 |
| `stop_all` | freeze with cancel | 2.0.0 |
| `stop_backlog_refinement_session` | update_conversation | 2.0.0 |
| `summarize_ask_thread` | summarize_conversation | 2.0.0 |
| `summarize_backlog_refinement_session` | summarize_conversation | 2.0.0 |
| `update_ask_thread` | update_conversation | 2.0.0 |
| `update_backlog_item` | update_objective | 2.0.0 |
| `update_persona` | update_employee | 2.0.0 |

**WebSocket commands**

| Removed | What to use | Removed in |
|---|---|---|
| `create_persona` | create_employee | 2.0.0 |
| `delete_persona` | retire_employee | 2.0.0 |
| `get_persona` | get_employee | 2.0.0 |
| `list_signals` | enumerate with entityType events | 2.0.0 |
| `send_signal` | send_message | 2.0.0 |
| `stop_all` | freeze with Cancel | 2.0.0 |
| `update_persona` | update_employee | 2.0.0 |

**CLI commands and options**

| Removed | What to use | Removed in |
|---|---|---|
| `--page` | --skip or --continuation-token | 2.0.0 |
| `--page-size` | --max-results | 2.0.0 |
| `captain add --mux-config-dir` | armada captain add --login | 2.0.0 |
| `captain stop-all` | armada freeze tenant --cancel | 2.0.0 |
| `captain update --mux-config-dir` | armada captain update --login | 2.0.0 |
| `mission create --persona` | armada mission create --employee | 2.0.0 |
| `model-profile update --escalate-after-resumes` | armada model-profile update --tier-up-after-resumes | 2.0.0 |
| `persona` | armada employee | 2.0.0 |
| `persona ladder` | armada employee ladder | 2.0.0 |
| `persona list` | armada employee list | 2.0.0 |
| `persona priorities` | armada employee priorities | 2.0.0 |
| `persona show` | armada employee show | 2.0.0 |
| `persona stage-time` | armada employee stage-time | 2.0.0 |
| `voyage create --persona` | armada voyage create --employee | 2.0.0 |

**WebSocket events**

| Removed | What to use | Removed in |
|---|---|---|
| `ask.chunk` | conversation.chunk | 2.0.0 |
| `ask.message` | conversation.message | 2.0.0 |
| `ask.proposal` | proposal.changed | 2.0.0 |
| `ask.thinking` | conversation.thinking | 2.0.0 |
| `ask.thread` | conversation.changed | 2.0.0 |
| `ask.tool` | conversation.tool | 2.0.0 |
| `ask.turn` | turn.changed | 2.0.0 |
| `ask.work` | conversation.work | 2.0.0 |
| `mission.escalated` | mission.tiered_up | 2.0.0 |
| `mission.stage_escalated_for_time` | mission.stage_tiered_up_for_time | 2.0.0 |
| `objective-refinement-session.applied` | objective.changed | 2.0.0 |
| `objective-refinement-session.changed` | conversation.changed | 2.0.0 |
| `objective-refinement-session.created` | conversation.changed | 2.0.0 |
| `objective-refinement-session.deleted` | conversation.changed | 2.0.0 |
| `objective-refinement-session.message.created` | conversation.message | 2.0.0 |
| `objective-refinement-session.message.updated` | conversation.message | 2.0.0 |
| `objective-refinement-session.stopped` | conversation.changed | 2.0.0 |
| `objective-refinement-session.summary.created` | conversation.changed | 2.0.0 |
| `planning-session.changed` | conversation.changed | 2.0.0 |
| `planning-session.created` | conversation.changed | 2.0.0 |
| `planning-session.deleted` | conversation.changed | 2.0.0 |
| `planning-session.dispatch.created` | voyage.changed | 2.0.0 |
| `planning-session.message.created` | conversation.message | 2.0.0 |
| `planning-session.message.updated` | conversation.message | 2.0.0 |
| `planning-session.stopped` | conversation.changed | 2.0.0 |
| `planning-session.summary.created` | conversation.changed | 2.0.0 |
| `planning-session.thinking` | conversation.thinking | 2.0.0 |
| `planning-session.tool` | conversation.tool | 2.0.0 |
| `signal.batch_deleted` | event.batch_deleted | 2.0.0 |

**Fields, arguments and values**

| Removed | What to use | Removed in |
|---|---|---|
| `ArmadaStatus.RecentSignals` | ArmadaStatus.RecentEvents | 2.0.0 |
| `AskThread.AutoApprove` | an authority grant to the executive: POST /api/v1/employees/{id}/authority | 2.0.0 |
| `Captain.AllowedPersonas` | Captain.AllowedDuties | 2.0.0 |
| `Captain.PlanningSessionSupportReason` | any captain can take a conversation turn | 2.0.0 |
| `Captain.PreferredPersona` | the captain priorities of the employee | 2.0.0 |
| `Captain.RuntimeOptionsJson.autoApprove` | the command policy of the captain or the employee | 2.0.0 |
| `Captain.RuntimeOptionsJson.configDirectory` | a Mux runtime login (LoginId) | 2.0.0 |
| `Captain.SupportsPlanningSessions` | any captain can take a conversation turn | 2.0.0 |
| `CaptainState Planning` | a conversation turn holds no captain | 2.0.0 |
| `CaptainState Refining` | a conversation turn holds no captain | 2.0.0 |
| `EnumerationResult.TotalPages` | TotalRecords and MaxResults, or ContinuationToken, which is null on the last page | 2.0.0 |
| `HandoffFinding.Resolved` | the disposition and verification of the finding | 2.0.0 |
| `Mission.EscalatedFromCaptainId` | Mission.TieredUpFromCaptainId | 2.0.0 |
| `Mission.EscalatedFromLoginId` | Mission.TieredUpFromLoginId | 2.0.0 |
| `Mission.EscalatedFromModel` | Mission.TieredUpFromModel | 2.0.0 |
| `Mission.EscalationCount` | Mission.TierUpCount | 2.0.0 |
| `Mission.Persona` | Mission.EmployeeId and Mission.EmployeeName | 2.0.0 |
| `Mission.ReworkEscalated` | Mission.ReworkTieredUp | 2.0.0 |
| `PipelineStage.PersonaName` | PipelineStage.EmployeeId, EmployeeName and Duty | 2.0.0 |
| `ProjectProfile.PersonaOverrides` | ProjectProfile.EmployeeOverrides | 2.0.0 |
| `PromptTemplate agent.launch_prompt` | nothing: no launch read it | 2.0.0 |
| `PromptTemplate ask.system` | executive.system | 2.0.0 |
| `PromptTemplate persona.*` | employee.*, with the same rest of the name | 2.0.0 |
| `PromptTemplate {MissionPersona}` | {MissionEmployee} | 2.0.0 |
| `PromptTemplate {PersonaPrompt}` | {EmployeePrompt} | 2.0.0 |
| `Vessel.AutoApprove` | the command policy of the employee, or a command rule of the vessel | 2.0.0 |
| `Voyage.AutoCreatePullRequests` | Voyage.LandingMode | 2.0.0 |
| `Voyage.AutoPush` | Voyage.LandingMode | 2.0.0 |
| `Voyage.CaptainOverridesJson` | Voyage.CaptainAssignments | 2.0.0 |
| `Voyage.SourcePlanningMessageId` | Voyage.SourceMessageId | 2.0.0 |
| `Voyage.SourcePlanningSessionId` | Voyage.SourceConversationId | 2.0.0 |
| `WorkflowProfile.RequiredSecrets` | WorkflowProfile.RequiredInputs | 2.0.0 |
| `add_vessel.allowConcurrentMissions` | maxParallelVoyages and maxParallelMissionsPerVoyage | 2.0.0 |
| `add_vessel.autoApprove` | set_employee_cli_permission_policy, or create_cli_permission_rule with scope Vessel | 2.0.0 |
| `create_ask_thread.autoApprove` | an authority grant to the executive | 2.0.0 |
| `create_captain.allowedPersonas` | create_captain.allowedDuties | 2.0.0 |
| `create_captain.autoApprove` | set_captain_cli_permission_policy | 2.0.0 |
| `create_captain.muxConfigDirectory` | create_captain.loginId | 2.0.0 |
| `create_captain.preferredPersona` | the captain priorities of the employee | 2.0.0 |
| `create_fleet_action.persona` | create_fleet_action.employee | 2.0.0 |
| `create_mission.persona` | create_mission.employee | 2.0.0 |
| `create_objective.planningSessionIds` | create_objective.conversationIds | 2.0.0 |
| `create_objective.refinementSessionIds` | create_objective.conversationIds | 2.0.0 |
| `enumerate entityType backlog` | entityType objectives | 2.0.0 |
| `enumerate entityType personas` | entityType employees | 2.0.0 |
| `enumerate entityType signals` | entityType events | 2.0.0 |
| `enumerate.includeMessage` | nothing: an event always carries its message | 2.0.0 |
| `enumerate.signalType` | enumerate.eventType | 2.0.0 |
| `enumerate.toCaptainId` | enumerate.captainId | 2.0.0 |
| `enumerate.unreadOnly` | nothing: an event has no read state | 2.0.0 |
| `escalationLadder` | ladder | 2.0.0 |
| `evaluate_captain.personas` | evaluate_captain.employees | 2.0.0 |
| `get_model_scorecard.persona` | get_model_scorecard.employee | 2.0.0 |
| `get_reliability_summary.persona` | get_reliability_summary.employee | 2.0.0 |
| `list_model_alerts.persona` | list_model_alerts.employee | 2.0.0 |
| `list_stage_outcomes.persona` | list_stage_outcomes.employee | 2.0.0 |
| `mission.attempt_changed:escalatedFromCaptainId` | tieredUpFromCaptainId | 2.0.0 |
| `mission.attempt_changed:escalatedFromModel` | tieredUpFromModel | 2.0.0 |
| `mission.attempt_changed:escalationCount` | tierUpCount | 2.0.0 |
| `mission.attempt_changed:persona` | employeeId and employeeName | 2.0.0 |
| `mission.changed:escalationCount` | tierUpCount | 2.0.0 |
| `mission.changed:persona` | employeeId and employeeName | 2.0.0 |
| `mission.repaired:escalatedFromCaptainId` | tieredUpFromCaptainId | 2.0.0 |
| `mission.repaired:escalatedFromModel` | tieredUpFromModel | 2.0.0 |
| `mission.repaired:escalationCount` | tierUpCount | 2.0.0 |
| `mission.repaired:persona` | employeeId and employeeName | 2.0.0 |
| `objectives query planningSessionId` | conversationId | 2.0.0 |
| `pageNumber` | skip, or continuationToken | 2.0.0 |
| `pageSize` | maxResults | 2.0.0 |
| `persona (query and body field)` | employee, or duty | 2.0.0 |
| `planningSessionIds` | conversationIds | 2.0.0 |
| `preview_captain_selection.persona` | preview_captain_selection.employee | 2.0.0 |
| `reclassify_stage_outcomes.persona` | reclassify_stage_outcomes.employee | 2.0.0 |
| `refinementSessionIds` | conversationIds | 2.0.0 |
| `threadId` | conversationId | 2.0.0 |
| `update_ask_thread.autoApprove` | an authority grant to the executive | 2.0.0 |
| `update_captain.allowedPersonas` | update_captain.allowedDuties | 2.0.0 |
| `update_captain.autoApprove` | set_captain_cli_permission_policy | 2.0.0 |
| `update_captain.muxConfigDirectory` | update_captain.loginId | 2.0.0 |
| `update_captain.preferredPersona` | the captain priorities of the employee | 2.0.0 |
| `update_fleet_action.persona` | update_fleet_action.employee | 2.0.0 |
| `update_mission.persona` | update_mission.employee | 2.0.0 |
| `update_objective.planningSessionIds` | update_objective.conversationIds | 2.0.0 |
| `update_objective.refinementSessionIds` | update_objective.conversationIds | 2.0.0 |
| `update_vessel.allowConcurrentMissions` | maxParallelVoyages and maxParallelMissionsPerVoyage | 2.0.0 |
| `update_vessel.autoApprove` | set_employee_cli_permission_policy, or create_cli_permission_rule with scope Vessel | 2.0.0 |
| `update_vessel.clearAutoApprove` | set_employee_cli_permission_policy, or create_cli_permission_rule with scope Vessel | 2.0.0 |

**Settings**

| Removed | What to use | Removed in |
|---|---|---|
| `allowDefaultCredentialsOnNetwork` | nothing: no default credential exists | 2.0.0 |
| `apiKey` | a credential from armada login or armada token create | 2.0.0 |
| `ask` | executives | 2.0.0 |
| `ask.captainAutoApprove` | permissions.turnDefaultPolicy, or the command policy of the employee | 2.0.0 |
| `ask.historyTurns` | executives.historyTurns | 2.0.0 |
| `ask.narrateMilestones` | executives.narrateMilestones | 2.0.0 |
| `ask.narrationTimeoutSeconds` | executives.narrationTimeoutSeconds | 2.0.0 |
| `ask.proposalExpiryMinutes` | nothing: a proposal waits until a person answers it | 2.0.0 |
| `ask.reportResultsOnCompletion` | executives.reportResultsOnCompletion | 2.0.0 |
| `ask.trackerIntervalSeconds` | executives.trackerIntervalSeconds | 2.0.0 |
| `ask.turnTimeoutMinutes` | executives.turnTimeoutMinutes | 2.0.0 |
| `blackBox.storage.azureBlob.accessKey` | the secret settings.black-box-azure-access-key in the vault, named by blackBox.storage.azureBlob.accessKeySecret | 2.0.0 |
| `blackBox.storage.azureBlob.connectionString` | the secret settings.black-box-azure-connection-string in the vault, named by blackBox.storage.azureBlob.connectionStringSecret | 2.0.0 |
| `blackBox.storage.cifs.password` | the secret settings.black-box-cifs-password in the vault, named by blackBox.storage.cifs.passwordSecret | 2.0.0 |
| `blackBox.storage.s3.accessKey` | the secret settings.black-box-s3-access-key in the vault, named by blackBox.storage.s3.accessKeySecret | 2.0.0 |
| `blackBox.storage.s3.secretKey` | the secret settings.black-box-s3-secret-key in the vault, named by blackBox.storage.s3.secretKeySecret | 2.0.0 |
| `escalateOnOpenEndpointBreaker` | tierUpOnOpenEndpointBreaker | 2.0.0 |
| `escalationRules` | a notification endpoint (POST /api/v1/notification-endpoints) | 2.0.0 |
| `escalationRules[].action` | a notification endpoint (POST /api/v1/notification-endpoints) | 2.0.0 |
| `escalationRules[].cooldownMinutes` | a notification endpoint (POST /api/v1/notification-endpoints) | 2.0.0 |
| `escalationRules[].enabled` | a notification endpoint (POST /api/v1/notification-endpoints) | 2.0.0 |
| `escalationRules[].thresholdMinutes` | a notification endpoint (POST /api/v1/notification-endpoints) | 2.0.0 |
| `escalationRules[].trigger` | a notification endpoint (POST /api/v1/notification-endpoints) | 2.0.0 |
| `escalationRules[].webhookUrl` | a notification endpoint (POST /api/v1/notification-endpoints) | 2.0.0 |
| `gitHubToken` | the secret settings.github-token in the vault, named by gitHubTokenSecret | 2.0.0 |
| `idleCaptainTimeoutSeconds` | nothing: it had no effect | 2.0.0 |
| `isolateCaptainLaunch` | nothing: every captain launch is isolated | 2.0.0 |
| `maxEscalations` | maxTierUps | 2.0.0 |
| `mcp.allowUnauthenticatedLoopback` | the harness token armada mcp install writes | 2.0.0 |
| `mcp.missionScopedTokens` | nothing: every employee run has its own token | 2.0.0 |
| `modelAlerts.thresholds.defaults.escalationsInARow` | modelAlerts.thresholds.defaults.tierUpsInARow | 2.0.0 |
| `modelAlerts.thresholds.defaults.persona` | modelAlerts.thresholds.defaults.employee | 2.0.0 |
| `modelAlerts.thresholds.overrides[].escalationsInARow` | modelAlerts.thresholds.overrides[].tierUpsInARow | 2.0.0 |
| `modelAlerts.thresholds.overrides[].persona` | modelAlerts.thresholds.overrides[].employee | 2.0.0 |
| `permissions.askDefaultPolicy` | permissions.turnDefaultPolicy | 2.0.0 |
| `permissions.promptTimeoutSeconds` | permissions.promptParkSeconds | 2.0.0 |
| `permissions.timeoutDecision` | nothing: an unanswered prompt is parked | 2.0.0 |
| `planningSessionAbandonmentTimeoutMinutes` | conversations.readingDockIdleMinutes | 2.0.0 |
| `planningSessionInactivityTimeoutMinutes` | conversations.readingDockIdleMinutes | 2.0.0 |
| `planningSessionRetentionDays` | the retention of conversations | 2.0.0 |
| `push.expoAccessToken` | the secret settings.expo-access-token in the vault, named by push.expoAccessTokenSecret | 2.0.0 |
| `remoteControl.enrollmentToken` | the secret settings.remote-control-enrollment-token in the vault, named by remoteControl.enrollmentTokenSecret | 2.0.0 |
| `remoteControl.password` | the secret settings.remote-control-password in the vault, named by remoteControl.passwordSecret | 2.0.0 |
| `requireAuthForShutdown` | nothing: shutting down always needs a global admin | 2.0.0 |
| `retention.askThreadArchiveAfterDays` | retention.conversationArchiveAfterDays | 2.0.0 |
| `retention.askThreadDeleteAfterDays` | retention.conversationDeleteAfterDays | 2.0.0 |
| `sessionTokenEncryptionKey` | nothing: sessions are stored rows | 2.0.0 |

**.NET SDK**

| Removed | What to use | Removed in |
|---|---|---|
| `ArmadaPaging.StreamAsync and ReadAllAsync over page numbers` | the overloads that take a query and follow ContinuationToken | 2.0.0 |
| `AskClient` | ConversationsClient and ExecutivesClient, and CaptainsClient.ChatAsync for captain chat | 2.0.0 |
| `CaptainsClient.StopAllAsync` | FreezesClient.CreateAsync | 2.0.0 |
| `ObjectivesClient.ApplyRefinementSummaryAsync` | ObjectivesClient.UpdateAsync | 2.0.0 |
| `ObjectivesClient.CreateBacklogItemAsync` | ObjectivesClient.CreateAsync | 2.0.0 |
| `ObjectivesClient.CreateBacklogRefinementSessionAsync` | ConversationsClient.CreateAsync | 2.0.0 |
| `ObjectivesClient.CreateRefinementSessionAsync` | ConversationsClient.CreateAsync | 2.0.0 |
| `ObjectivesClient.DeleteBacklogItemAsync` | ObjectivesClient.DeleteAsync | 2.0.0 |
| `ObjectivesClient.DeleteRefinementSessionAsync` | ConversationsClient.DeleteAsync | 2.0.0 |
| `ObjectivesClient.EnumerateBacklogAsync` | ObjectivesClient.EnumerateAsync | 2.0.0 |
| `ObjectivesClient.GetBacklogItemAsync` | ObjectivesClient.GetAsync | 2.0.0 |
| `ObjectivesClient.GetRefinementSessionAsync` | ConversationsClient.GetAsync | 2.0.0 |
| `ObjectivesClient.ListBacklogAsync` | ObjectivesClient.ListAsync | 2.0.0 |
| `ObjectivesClient.ListBacklogRefinementSessionsAsync` | ConversationsClient.EnumerateAsync | 2.0.0 |
| `ObjectivesClient.ListRefinementMessagesAsync` | ConversationsClient.EnumerateMessagesAsync | 2.0.0 |
| `ObjectivesClient.ListRefinementSessionsAsync` | ConversationsClient.EnumerateAsync | 2.0.0 |
| `ObjectivesClient.ReorderBacklogAsync` | ObjectivesClient.ReorderAsync | 2.0.0 |
| `ObjectivesClient.SendRefinementMessageAsync` | ConversationsClient.SendMessageAsync | 2.0.0 |
| `ObjectivesClient.StopRefinementSessionAsync` | ConversationsClient.UpdateAsync | 2.0.0 |
| `ObjectivesClient.SummarizeRefinementSessionAsync` | ConversationsClient.SummarizeAsync | 2.0.0 |
| `ObjectivesClient.UpdateBacklogItemAsync` | ObjectivesClient.UpdateAsync | 2.0.0 |
| `PersonasClient` | EmployeesClient | 2.0.0 |
| `PlanningSessionsClient` | ConversationsClient | 2.0.0 |
| `SignalsClient` | EventsClient and MessagesClient | 2.0.0 |

<!-- END GENERATED: removed names -->

### Changes to act on when coming to 1.7.0

1.7.0 removes MySQL and SQL Server support. The supported database providers are SQLite (the default) and
PostgreSQL, and a `database.type` of `Mysql` or `SqlServer` no longer loads. If your Admiral runs on MySQL or SQL
Server, move it to SQLite or PostgreSQL before you upgrade: export the data from your 1.6.x Admiral and import it into
a SQLite or PostgreSQL database, then point `database` at the new one and start 1.7.0. If you cannot move yet, stay on
1.6.x. SQLite and PostgreSQL installs need no action for this change.

Four schema migrations run on the first start, on SQLite and PostgreSQL. Every new column is nullable or starts at 0,
so nothing has to be filled in:

| Migration | Adds |
|---|---|
| 151 | One recovery counter per cause on missions: model timeout, process exit, Admiral restart, host lost |
| 152 | First-response timeout, stage budget and overrun action on pipeline stages, personas and captains; the stage's copied settings and budget clock on missions; `mission_captain_exclusions`; `stage_outcomes.first_response_ms` |
| 153 | `max_architect_slices` on pipelines and voyages, `mission_size_probes`, and the prompt size on missions |
| 154 | `max_parallel_slices` on pipelines and voyages |

Most of 1.7.0 changes nothing until you set it. A stage with no budget and no first-response timeout anywhere waits
exactly as it did in 1.6.0. Three defaults are different, though, and a pipeline you have not touched will feel them on
its next voyage:

| Default | What changes | To keep the old behavior |
|---|---|---|
| Plan size | Before an Architect plans, a size probe classes the request and caps the plan at 1, 2 or 4 slices (Small, Medium, Large). A plan over the cap is sent back once, then accepted. | Set the pipeline's `MaxArchitectSlices` to 0 (`armada pipeline slice-cap <pipeline> unlimited`). |
| Parallel slices | At most 2 slices of one plan run at once, and only slices that name disjoint `ownedPaths`; slices that name none run one at a time. 1.6.0 started sibling slices together whenever a captain was free, without looking at which files they touched. | `MaxParallelSlices` 0 removes the limit but keeps the disjointness check; 1 runs every slice one at a time. |
| Stage instructions | Worker, Test Engineer and Judge stages whose captain can read files get the prior stage, its diff and the repository context as files under `.armada/` in the dock instead of pasted into the prompt. `.armada/` is never committed or landed. | Set `StageInstructionsByReference` to false. |

Recovery is now budgeted per cause, and every counter starts at 0 on upgrade. The allowances (`MaxModelTimeoutRecoveries`,
`MaxProcessExitRecoveries`, `MaxHostLostRecoveries` 3 each, `MaxAdmiralRestartRecoveries` 5) replace the single shared
limit of 3, so a stage that used its stall recoveries can no longer be failed by one Admiral restart; see
[RECOVERY.md](RECOVERY.md). Update each Harbor along with the Admiral.

### Changes to act on when coming to 1.6.0

The release adds runtime logins: several vendor accounts per harness on one host, each captain bound to the account
it runs as, and dispatch targets such as "any Claude Code" or "the Codex login with the most headroom". Nothing has to
be set up to keep working. A captain with no login runs as the host user's default sign-in exactly as in 1.5.0, a
dispatch with no target routes as before, and the server-wide usage strategy still applies when nothing overrides it.
[RUNTIME_LOGINS.md](RUNTIME_LOGINS.md) covers the new setup when you want it.

.NET 8 is no longer supported. The Admiral, Helm CLI tool, Harbor, TUI and the `Armada.Client` SDK target `net10.0`
only, so install the .NET 10 SDK (or runtime) before upgrading, and move any application that consumes
`Armada.Client` on `net8.0` to `net10.0`. The source scripts reject `net8.0` with an error; drop any `net8.0` or
`--framework net8.0` argument from your own install or update commands.

Seven schema migrations run on the first start, on every provider:

| Migration | Adds |
|---|---|
| 144 | The `runtime_logins` table and `captains.login_id`. No backfill; existing captains keep a null login |
| 145 | Folds the Mux captain option `configDirectory` into runtime logins (see below) |
| 146 | The mission's captain target as typed columns, the escalated-from login, and the explained target, strategy and chosen login on captain selection decisions and candidates |
| 147 | Captain and login matchers on persona priorities and escalation rungs, and `personas.selection_strategy` |
| 148 | `pipeline_stage_captain_targets`, one optional target per pipeline stage |
| 149 | `voyage_captain_assignments`, the voyage's per-persona assignments as rows, backfilled from `voyages.captain_overrides_json` |
| 150 | `usage_snapshots.login_id`, the runtime login each usage snapshot was captured under. Not backfilled: earlier snapshots count as host default usage, and a bound captain's next capture (within `RuntimeLogins.UsageRefreshMinutes`) records its login |

Migrations 145 and 149 are the two that read existing rows. Migration 145 looks at every Mux captain without a login,
groups them by tenant, launch host and config directory, creates one `ConfigDirectory` login per group (named "Mux",
the end of the directory and a short suffix, so rename it if you like), and binds the captains to it. The new logins
start `Unverified` and are checked by the first verification pass. The `configDirectory` option stays in the captain's
runtime options and is still read for one release when it names the bound login's directory; it is deprecated as
D-028 in [DEPRECATION.md](../archive/DEPRECATION.md#removed). Migration 149 copies each voyage's JSON
assignments into rows. Routing reads the rows and falls back to the JSON for a voyage that has none, and new voyages
write only the rows. The JSON column is deprecated as D-029 and is removed in 2.0, so scripts that read
`captain_overrides_json` directly should move to `captainAssignments` on the voyage.

Some behavior changes without a setting to flip:

- **Usage quota holds are applied.** `CaptainService.ApplyUsageQuotaAsync` had no live caller in 1.5.0. In 1.6.0 each
  usage capture evaluates the captured account's captains, and an account observed at 100% of a window holds its idle
  captains until the window resets. Working captains are never interrupted. Captures are per login, so an exhausted
  login holds only its own captains, and a usage limit hit by one bound captain cools down the idle captains on the
  same login and leaves the other logins alone. Captains on the host default login share one account, as before.
- **Launch isolation no longer moves credential locations.** With `IsolateCaptainLaunch` on, 1.5.0 pointed
  `CODEX_HOME`, and `HOME` for Gemini and Cursor, at an empty temporary directory, which also hid the CLI's sign-in.
  1.6.0 isolates only the MCP configuration: Codex gets `-c` overrides, Gemini a scoped system settings file through
  `GEMINI_CLI_SYSTEM_SETTINGS_PATH`, and the credential location stays the login's or the host default's. No symbolic
  links are used. (Since 2.0.0 every launch is isolated and the `IsolateCaptainLaunch` key is ignored.)
- **Cursor writes `.cursor/mcp.json` into the dock.** Isolated Cursor launches keep the login's `HOME` and put the
  Armada MCP entry in a project `.cursor/mcp.json` in the working directory. The file is added to the repository's git
  exclude list, so it never shows up as a change, and it is removed (or the original restored) when the captain exits.
- **Windows npm shims run as `node` plus the entry script.** A harness installed through npm (`claude.cmd`,
  `codex.cmd`, `gemini.cmd`, `agy.cmd`) is resolved to its JavaScript entry point and started with `node`, so captain
  arguments never pass through `cmd.exe`. Other batch files are refused. The lookup also searches the persisted user
  and machine `PATH` and the npm global folder, so a CLI installed after the service started is found.
- **Bound captains get a clean environment.** A captain with a login has the inherited credential and selector
  variables (`ANTHROPIC_API_KEY`, `CODEX_HOME`, `GEMINI_API_KEY` and the rest of
  `RuntimeLogins.Launch.InheritedCredentialVariables`) removed before its login's are set. Host default captains keep
  the inherited environment.
- **Explicit usage capture choices survive a settings file without a revision.** A `settings.json` with no
  `UsageCapture.DefaultsRevision` used to have `Enabled` and `AllowPtyFallback` reset to inherit (on) at load. 1.6.0
  only stamps `defaultsRevision: 2` and keeps any value the file states, so a hand-written `"enabled": false` stays off.

Update every Harbor along with the Admiral. A 1.5.0 Harbor still connects and runs its captains on its default
sign-in, but it does not advertise the `runtime-logins` capability, so it cannot host logins: the Admiral refuses to
launch a bound captain there (`RuntimeLoginUnavailable`, "update the Harbor") and its logins cannot be verified,
signed in or imported. A 1.6.0 Harbor behind a 1.5.0 Admiral is fine too; it runs every launch on its default sign-in.
The new settings and their ranges are in [OPERATIONS.md](OPERATIONS.md#runtime-logins).

### Changes to act on when coming to 1.5.0

Migration 133 moves mission state that earlier releases kept in description text into typed columns, and fills
them from the old markers on the first start: escalations (`EscalationCount`), Architect fan-outs
(`FanOutCompletedUtc`) and Architect slices (`ArchitectSourceMissionId`, `ArchitectPlanIndex`). Old descriptions are
not rewritten. From 1.5.0 a mission's description never changes after it is created: handoffs, review feedback,
repair, resume and escalation notes are kept in the mission's `Notes` and rendered after the description at launch.
Scripts that read those sections from `Description` should read `Notes` instead. A pipeline voyage that is running
across the upgrade can show an earlier handoff in its description and the next one as a note; the captain receives
both.

`mission.status_changed` is now emitted for every mission status change (assignment, launch, verification, completion,
landing, recovery and review included), not only for failures and operator transitions, and never twice for one
change. A client that counted these events, or treated each one as a failure, should read `status` and
`previousStatus` instead.

`Armada.Client` (the .NET SDK) groups its calls into sub-clients and removes the 1.4 flat methods:
`client.GetMissionAsync(id)` is now `client.Missions.GetAsync(id)`, `client.ListFleetsAsync()` is now
`client.Fleets.ListAsync()`, and so on. Arguments and return types are unchanged. Recompile code that uses the SDK;
[SDK_MIGRATION_1.5.md](SDK_MIGRATION_1.5.md) lists every old method with its new call. The REST API itself is
unchanged.

Eleven schema migrations run on the first start of 1.5.0, on every provider. None needs a step from you, but
knowing what they add helps when you read a 1.5.0 database by hand or plan a backup window on a large install:

| Migration | Adds |
|---|---|
| 133 | Typed mission state columns and `Notes`, filled from the old description markers |
| 134 | `recovery_state`: circuit breakers, launch backoff, outage starts and escalation cooldowns kept across restarts |
| 135 | Per-model recovery policy columns on model profiles |
| 136 | The persona escalation ladder table and the profile's `EscalateAfterResumes` |
| 137 | `attempt_id` on handoffs, so each stage attempt keeps its own handoff |
| 138 | `stage_submissions`, the typed results captains send with the submit tools |
| 139 | Discovered context length, source and time on model endpoints |
| 140 | The model profile tier and tier suggestion columns |
| 141 | Model profile timeout overrides and measured speed |
| 142 | Probed tool and MCP capabilities on model profiles |
| 143 | A (status, last update) index on missions for the recovery coordinator |

Migration 133 is the only one that reads existing rows; the others add tables, columns or an index.

A few behaviors change without a setting you have to flip. Each one is a default chosen for mixed open and frontier
pipelines, and each can be put back:

- **New pipelines get the Judge strength rule `Wait`.** A Judge must be at least as strong as the work it reviews, and
  waits with a `judge_strength` blocker until such a captain is free. Pipelines stored before 1.5.0 read as `Off` and
  are unchanged; set `JudgeStrength` on a pipeline to opt in or out.
- **Unexplained exits are `Unclassified`, not `Crash`.** Escalation rules and dashboards that matched `Crash` for a
  non-zero exit should also match `Unclassified`.
- **`RecoveryExhausted` fires once per recovery incident** when every rescue has failed. Every terminal mission
  failure fires `MissionFailed` instead. Move escalation rules that relied on the old `RecoveryExhausted` to
  `MissionFailed`.
- **Streaming defaults to `Automatic`.** OpenAI-compatible and Ollama endpoints stream. A stored 1.4.0
  `streaming: false` reads as `Automatic`, so choose `Off` in the endpoint's `streamingMode` to turn streaming off.
- **Azure OpenAI ignores `ApiVersion`.** PolyPrompt 5 uses the v1 route; the field is still accepted and stored.
- **Black box records name the owning service.** `MissionService` was split into services, so a record's `Component`
  is now, for example, `MissionLauncher` or `StageCompletionHandler`. Filters on `Component` `MissionService` need the
  new names.
- **Instructions file names changed for three runtimes.** Codex captains get `AGENTS.override.md`, OpenCode
  `AGENTS.md`, and API endpoint and custom runtimes `ARMADA.md`. The repository's own `AGENTS.md` or `CLAUDE.md` is
  carried into the generated file.

Update every Harbor along with the Admiral. A 1.4.0 Harbor still connects and runs jobs, but each 1.5.0 behavior that
runs on the Harbor (text tool-call recovery, the submit tool, context discovery, model warm-up and the rest) has a
capability flag, and a Harbor without the flag keeps its 1.4.0 behavior. The Admiral marks such a Harbor
`updateRecommended`, and the dashboard, TUI, mobile app and the Harbor app itself say so. The flag table is in
[HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md#api-captain-capability-flags).

The legacy `[ARMADA:MISSION]` plan format was deprecated in 1.5.0 and has since been removed (D-027 in
[DEPRECATION.md](../archive/DEPRECATION.md#removed)); custom Architect templates must emit an `armada-plan` block. The new settings are listed with their ranges in
[OPERATIONS.md](OPERATIONS.md#reliability-settings-added-in-150).

Outcome ranking (`RoutingData.RankByOutcomes`) is new in 1.5.0 and off, so captains are ordered as in 1.4.0. Turning
it on orders the captains of a tier by their model's recorded results, at a dispatch cost: in the 100-captain admission
benchmark p95 went from 1.76 s to 3.07 s ([PERFORMANCE.md](PERFORMANCE.md#changes-in-150)).

### Changes to act on when coming from 1.0.0

1.0.1 fixes the landing modes. `LocalMerge` now merges into the working directory without pushing; the new
`MergeAndPush` mode merges and pushes (what `LocalMerge` did in 1.0.0) and is the global default. Nothing is
migrated: switch every vessel, voyage, and global `landingMode` that should keep pushing from `LocalMerge` to
`MergeAndPush`. See [Upgrading from 1.0.0](MERGING.md#upgrading-from-100-landing-modes-fixed-in-101) for the steps.

The new `Pi` runtime ([pi](https://pi.dev), command `pi`) adds a value to `AgentRuntimeEnum`. Nothing is migrated and
existing captains are unchanged; code or scripts that switch on the runtime string should accept `Pi`. See
[INSTRUCTIONS_FOR_PI.md](INSTRUCTIONS_FOR_PI.md).

### Changes to act on when coming from 0.9.x

1.0.0 tightened several defaults. Check these before you start the new version (the CHANGELOG has the full list):

- **Default credentials.** The first sign-in as `admin@armada` with the default password must set a new password,
  which also disables the `default` bearer token. The Admiral refuses to start on a non-loopback `rest.hostname`
  while default credentials are in use unless `allowDefaultCredentialsOnNetwork` is `true`; set
  `ARMADA_INITIAL_ADMIN_PASSWORD` (8+ characters) on the first start of a headless or Docker install. Docker compose
  requires it.
- **MCP and WebSocket authentication.** MCP calls need a credential unless the listener is bound to loopback and
  `mcp.allowUnauthenticatedLoopback` is `true` (the default). `/ws` requires authentication; custom clients pass
  `?token=<token>`.
- **Server control.** `POST /api/v1/server/stop`, `restart`, `rebuild`, and `rollback` always require an admin;
  the old `requireAuthForShutdown` setting has no effect.
- **Docker.** The images run as non-root (Admiral and proxy UID 1654, dashboard UID 101 on port 8080); make the
  bind-mounted directories writable with `sudo chown -R 1654:1654 docker/armada/db docker/armada/logs`.
- **Armada.Proxy.** The proxy refuses to start with a blank or default password; set `ARMADA_PROXY_PASSWORD` (or
  `password` in `proxysettings.json`) and the same value as `remoteControl.password` on each instance.
- **Passwords.** Stored hashes are upgraded automatically (see [Password hashes](#password-hashes)); an upgraded
  database cannot be used for password login by an older Admiral.
- **Removed.** The keyword `POST /api/v1/ask` responder and the `armada ask` command are gone; use Ask Armada threads.

## How an upgrade runs

The schema version lives in the `schema_migrations` table: one row per applied migration. At startup the Admiral compares the highest recorded version with the newest migration it ships. Before it applies anything, it protects the existing data:

| Provider | What happens before migrating |
|----------|-------------------------------|
| SQLite, upgrade to 2.0 | One backup is taken with SQLite's online backup while no other process can open the database, and `PRAGMA integrity_check` runs on the copy. It goes to `{DataDirectory}/backups/upgrade-2.0-<UTC timestamp>-v<from>-to-v<to>/`. |
| PostgreSQL, upgrade to 2.0 | The Admiral refuses to start until a backup is confirmed for exactly the target version. |
| SQLite, any other upgrade | The database file and its `-wal` and `-shm` files are copied to `{DataDirectory}/backups/pre-migration-<UTC timestamp>-v<from>-to-v<to>/`. The log line names the folder and the rollback steps. |
| PostgreSQL, any other upgrade | Armada cannot copy a server database itself. It logs a prominent `DATABASE UPGRADE` warning with the dump command for your provider and, if you asked it to, refuses to migrate until you confirm a backup exists. |

Nothing happens on a brand-new database (there is nothing to protect) or on one that is already current.

Each migration then runs in a transaction and records its version in the same transaction. SQLite and PostgreSQL roll back DDL with the transaction, so a crash in the middle of a migration leaves none of it applied. Every migration is also re-runnable (see [Migration guarantees](#migration-guarantees)): the next start applies it again and finishes it.

After the last migration, one more transaction drops the tables and columns that a release removed. It first compares the
moved rows with the old ones, and a difference stops the start before anything is dropped. Once there is nothing left to
drop, this step does nothing.

After migrating, startup seeds anything the new version ships that your database lacks: built-in prompt templates, employees, pipelines, fleet actions. Built-in records you never changed pick up the new defaults (for example the Recorder stage on the built-in `FullPipeline`, and the memory-recall section on the templates of working employees). Records you edited keep your version. The one exception is the built-in `FullPipeline`: its stage list is reset to the shipped definition whenever it differs, so copy it to a custom pipeline if you want different stages.

### SQLite pre-migration backups

The SQLite copy is a plain file copy taken while nothing has the database open, so the folder is a complete, consistent database you can put back by copying the files. By default the newest 5 pre-migration backups are kept and older `pre-migration-*` folders are deleted after each new one. Nothing else in `backups/` is touched.

The backup of the upgrade to 2.0 (`upgrade-2.0-*`) is different. It is not counted and never deleted, also not by an older
Armada. A start that resumes an interrupted upgrade uses it again and takes no second one. If the old version was used in
between, before the first 2.0 migration was recorded, the next try takes a fresh backup and keeps both. The file
`upgrade-backup.json` beside the copy says which database it came from and whether the upgrade finished.

| Setting (`settings.json`) | Default | Range | Meaning |
|---------------------------|---------|-------|---------|
| `database.migrationBackupRetentionCount` | 5 | 1 to 100 | Pre-migration backup folders to keep. |

If the copy fails (a full disk, for example), startup stops with the error instead of migrating without a backup.

### PostgreSQL: dump first

For PostgreSQL, take a backup with `pg_dump` before you start the new version. The startup warning prints a command filled in with your host, port, user, and database; the general form is:

```bash
# PostgreSQL (custom format, restore with pg_restore)
pg_dump -h <host> -p <port> -U <user> -Fc -f armada-before-schema-v<N>.dump <database>
```

By default the Admiral warns and migrates, except on the upgrade to 2.0, which always needs the confirmation. Operators who want a hard stop can make startup wait for an explicit confirmation:

| Setting (`settings.json`) | Default | Meaning |
|---------------------------|---------|---------|
| `database.requireBackupConfirmationForMigrations` | `false` | When `true`, refuse to migrate a server database until a backup is confirmed for the target schema version. |
| `database.confirmedBackupForSchemaVersion` | `0` | The schema version you confirmed a backup for. Startup proceeds when this is at least the target version. The upgrade to 2.0 needs exactly the target version. |

With the requirement on and no confirmation, the Admiral logs the dump command, prints `Startup refused: ...` with the same instructions, and exits with code 3. Take the dump, then either set `database.confirmedBackupForSchemaVersion` to the target version shown in the message, or set the `ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION` environment variable to it (handy for Docker and one-off runs), and start again. The confirmation names a version on purpose: confirming the backup for one upgrade never approves the next one.

## Backups during normal operation

For SQLite, `GET /api/v1/backup` (the Backup button on the dashboard Server page, or the `backup` MCP tool) writes a ZIP to `{DataDirectory}/backups/armada-backup-<timestamp>.zip` and streams it back. The ZIP holds a consistent snapshot of the database taken with SQLite's online backup API (so it includes writes still in the WAL), the `settings.json` the server loaded, and a `manifest.json` with the schema version, Armada version, and record counts. Taking one is safe while Armada is running.

The built-in backup does not apply to server providers; the endpoint returns 400 and points here. Use the dump commands above on whatever schedule your database team already runs.

## Restoring

Restore whichever copy matches the version you are going to run. A backup taken before an upgrade has the old schema: either start the old version on it, or start the new version and let it migrate again (it will take a fresh copy first).

### SQLite: from a backup ZIP

Use `POST /api/v1/restore` with the ZIP as the request body (or the Restore button on the Server page). The Admiral first writes a safety backup of the current state to `{DataDirectory}/backups/pre-restore-<timestamp>.zip`, then copies the backup into the live database with the SQLite online backup API and replaces `settings.json` if the ZIP has one. When the backup is from 1.x, the restore renames the settings to their 2.0 names at once ([the same renames](#settings-that-moved-or-changed) as the first start after an upgrade) and keeps the file of the backup beside it as `settings.json.before-2.0-<time>`. To run 1.x on the restored data, put that file back first. Restart the Admiral afterward so every component reloads from the restored data. An upload that is not an Armada backup (no `armada.db` with a `schema_migrations` table) is rejected and nothing changes.

The restore is covered by an automated drill (`E2E.BackupRestoreDrill`): back up through the API, add, rename, and delete records, restore through the API, restart, and check the data matches the backup exactly.

### SQLite: from a pre-migration backup folder

1. Stop the Admiral.
2. Copy the files from `{DataDirectory}/backups/pre-migration-.../` (or `upgrade-2.0-.../`, which holds the database file alone) over the live database: `armada.db`, plus `armada.db-wal` and `armada.db-shm` if the folder has them. If the folder has no `-wal` file, delete any `armada.db-wal` and `armada.db-shm` next to the live database so a stale write-ahead log is not replayed onto the restored file.
3. Start the version you want to run.

The same steps work for any copy of the database files you took yourself while the Admiral was stopped.

### PostgreSQL

Stop the Admiral, then restore into an empty database (drop and recreate it, or restore into a new one and point `database.databaseName` at it):

```bash
dropdb -h <host> -p <port> -U <user> <database>
createdb -h <host> -p <port> -U <user> <database>
pg_restore -h <host> -p <port> -U <user> -d <database> --no-owner armada-before-schema-v<N>.dump
```

Start the Admiral once the restore finishes. If the restored schema is older than the build you start, it migrates again (with the warning, and the confirmation if you require one).

## Password hashes

Starting with the 1.0 security release, user passwords are stored as salted PBKDF2-HMAC-SHA256 instead of unsalted
SHA-256. No migration or user action is needed: every 1.x release rewrote the legacy hashes when it started (it
stretched the stored SHA-256 value, so every password kept working), and any hash it could not rewrite is upgraded on that
user's next successful login. Once upgraded, the database cannot be used for password login by an older Admiral; restore the
pre-upgrade backup if you need to roll back.

## Migration guarantees

Every migration on every provider is held to two rules, and `Database.MigrationHygiene` checks both on each test run (the database parity script runs it on SQLite and PostgreSQL):

- **Re-runnable.** Applying the full migration list a second time on a migrated, populated database succeeds and changes neither the schema nor the data. Statements use `IF NOT EXISTS`-style guards, and the few that cannot (such as the SQLite v15 table rebuild) declare a check that skips them once the schema already contains their change.
- **Declared removals.** Migrations add tables, columns, and indexes and backfill values that are still empty. From 2.0 on they can also rename a table or a column, which keeps its rows. They never drop or delete: a table or column that goes is on one declared list, with the reason and how its rows were verified, and the last step of the upgrade works that list off. The check fails on any drop that is not declared.

These are all the removals that migrations made before that list existed:

| Migration | Provider | Removed | What happened to the data |
|---|---|---|---|
| 8 | SQLite | `captains.max_parallelism` | Nothing read it |
| 15 | SQLite | The old copies of nine tables rebuilt with tenant keys: `fleets_old`, `vessels_old`, `captains_old`, `voyages_old`, `missions_old`, `docks_old`, `signals_old`, `events_old`, `merge_entries_old` | Every row was copied first, in the same transaction |
| 113 | SQLite | `captains.usage_capture_enabled_legacy`, the old form of `usage_capture_enabled` | Discarded on purpose: its false values were defaults, not choices |
| 121 | Both | `vessels.allow_concurrent_missions` | Migration 117 turned it into the numeric limits |
| 121 | Both | `captains.current_mission_id`, `captains.current_dock_id` | Missions and docks name their captain |

Migration version numbers increase but are not contiguous, and they differ per provider; each provider's `schema_migrations` table is the source of truth for that database.

Startup applies only the migrations above the highest recorded version. If a migration this build declares below that maximum has no row (for example a row was deleted by hand, or a development database ran a branch with different numbering), it is never run. The Admiral does not refuse to start: it logs a warning that names the provider and every missing version, and the "Migration Ledger" check in `GET /api/v1/doctor` warns with the same list. Compare the schema with a freshly created database, or restore a backup taken before the gap. A version number the build does not declare (a retired number, or a row above every declared migration) is not a gap.

## Data retention

Long-running installs accumulate conversations, job records, and import history. Retention runs in the background on the health-check loop's slow cadence (every 100 health-check cycles, about every 17 minutes with the default 10-second `heartbeatIntervalSeconds`), works on every provider, and applies setting changes immediately. Set any value to 0 to keep that data forever.

| Setting (`retention` in `settings.json`, the Server page, or `PUT /api/v1/settings`) | Default | Range | Effect |
|---|---|---|---|
| `conversationArchiveAfterDays` | 90 | 0 to 3650 | Archive conversations with no activity (last message, or creation when empty) for this many days. Pinned conversations are never archived. |
| `conversationDeleteAfterDays` | 0 (never) | 0 to 3650 | Delete conversations idle this long, archived or not, with their messages, tool calls, proposals, and tracked work. Pinned conversations are never deleted. |
| `jobRetentionDays` | 30 | 0 to 3650 | Delete finished background jobs (Succeeded, Failed, Cancelled) older than this. The newest finished job of each kind and name per tenant is kept, because schedules such as vessel health measure from it. Harbor metrics (Harbor job records, link samples, and link events) follow the same retention. |
| `importBatchRetentionDays` | 90 | 0 to 3650 | Delete finished vessel import batches (Completed, CompletedWithFailures, Failed) with their items and fleet recommendations. Imported vessels are not affected; batches still categorizing are kept. |

Other data has its own controls. Fleet action runs (and their captured output) follow `fleetActions.runRetentionDays` (default 30). Request history follows `requestHistoryRetentionDays` (default 30). Completed voyages and missions, ended turns, and old events follow `dataRetentionDays` (default 30) on every database provider; expiry keeps anything a remaining record points at (see [Retention](OPERATIONS.md#retention)). Vessel health findings need no retention: each evaluation replaces the previous findings for a vessel instead of adding history. Black box entries are not touched by any of these; they follow `blackBox.retention` and their own garbage collector (see [Black box retention and storage](OPERATIONS.md#black-box-retention-and-storage)).

## Testing an upgrade

`scripts/common/run-upgrade-test.sh` (or `scripts\windows\run-upgrade-test.bat`, which runs the same script through Git Bash) reproduces a real upgrade. It extracts the baseline source with `git archive`, builds a small host for it, starts the old Admiral against a throwaway database with a private home directory, seeds data through its REST API (fleets, vessels, a captain, a mission in every status, voyages, merge queue entries, edited personas and pipelines, prompt template overrides, signals, a backlog objective, and a second tenant with its own credential), stops it, and hands the database to the current build. The `Upgrade.FromBaseline` suite then checks the pre-migration backup, the migration, every seeded record, the tenant credential, that edits survived, and that built-in upgrades were applied.

The `Upgrade.AtScale` suite runs after it. It fills an old database with 20,000 missions and what belongs to them (about 250,000 rows; `ARMADA_UPGRADE_SCALE` gives the number of missions in thousands), and checks that what `armada doctor --upgrade-check` says beforehand is what the upgrade then does. It also stops an upgrade at each migration and at each drop, kills the Admiral in the middle, applies the migrations in steps, and restores an old backup ZIP, and compares each end with an upgrade in one run. It prints how long the check, the backup and the upgrade took.

```bash
scripts/common/run-upgrade-test.sh                          # SQLite, baseline v1.7.0
scripts/common/run-upgrade-test.sh --providers all          # plus PostgreSQL in Docker
scripts/common/run-upgrade-test.sh --from-ref <tag>         # any other baseline from 1.7.0 on
```

The baseline defaults to the `v1.7.0` tag when the repository has one, and to its commit `74dddc30` otherwise. An older baseline is refused, as an Admiral refuses it. Run it before every release candidate.

## Version-by-version upgrade notes

What changed in `settings.json`, the database schema, and behavior at each release step, oldest first. Schema migrations run automatically at startup; the steps below are the ones that may need you.

### v0.1.0 to v0.2.0

**Breaking change:** The `settings.json` format changed. Armada v0.2.0 will fail to start with a v0.1.0 `settings.json`.

The `databasePath` string property was replaced with a `database` object supporting multiple backends. SQLite and PostgreSQL are supported today; MySQL and SQL Server were removed in 1.7.0.

#### Before (v0.1.0)

```json
{
  "databasePath": "armada.db",
  "admiralPort": 7890,
  "maxCaptains": 5
}
```

#### After (v0.2.0)

```json
{
  "database": {
    "type": "Sqlite",
    "filename": "armada.db"
  },
  "admiralPort": 7890,
  "maxCaptains": 5
}
```

#### Minimal change for SQLite users

Replace:

```json
"databasePath": "path/to/armada.db"
```

With:

```json
"database": {
  "type": "Sqlite",
  "filename": "path/to/armada.db"
}
```

No other changes are required. All other settings remain the same.

#### Switching to PostgreSQL

```json
"database": {
  "type": "Postgresql",
  "hostname": "localhost",
  "port": 5432,
  "username": "armada",
  "password": "your-password",
  "databaseName": "armada",
  "schema": "public",
  "minPoolSize": 1,
  "maxPoolSize": 25,
  "connectionLifetimeSeconds": 300,
  "connectionIdleTimeoutSeconds": 60
}
```

#### Additional notes

- **Port auto-detection:** Setting `port` to `0` (or omitting it) auto-detects the default PostgreSQL port (5432).
- **Connection pooling:** PostgreSQL supports connection pooling via `minPoolSize` (0-100), `maxPoolSize` (1-200), `connectionLifetimeSeconds` (minimum 30), and `connectionIdleTimeoutSeconds` (minimum 10).
- **Encryption:** Set `requireEncryption` to `true` to require encrypted connections for PostgreSQL.
- **Backup/restore:** The `backup` MCP tool is only available when using SQLite. If you switch to PostgreSQL, use its native backup tools (`pg_dump`) instead.

#### Automated migration script

For existing v0.1.0 deployments, run the migration script to automatically convert your `settings.json`:

**Windows:**
```
migrations\migrate_v0.1.0_to_v0.2.0.bat
# or with a custom path:
migrations\migrate_v0.1.0_to_v0.2.0.bat C:\path\to\settings.json
```

**Linux/macOS:**
```
./migrations/migrate_v0.1.0_to_v0.2.0.sh
# or with a custom path:
./migrations/migrate_v0.1.0_to_v0.2.0.sh /path/to/settings.json
```

The script backs up your original file to `settings.json.v0.1.0.bak` before making changes.

**Requires:** jq (Linux/macOS). Install it with `apt install jq`, `brew install jq`, etc.

### v0.2.0 to v0.3.0

v0.3.0 introduces multi-tenant support. The database schema is automatically migrated on first startup. Key changes:

- **New tables:** `TenantMetadata`, `UserMaster`, `Credential` are created automatically
- **Default data seeded:** A default tenant (`default`), user (`admin@armada` / `password`), and credential (bearer token `default`) are created if no tenants exist
- **All operational tables gain `TenantId`:** Existing rows are assigned to the `default` tenant during migration
- **All operational tables gain `UserId`:** Existing rows are assigned to the earliest user in their tenant during migration
- **Ownership integrity:** Operational `TenantId` and `UserId` columns are indexed and protected by database foreign keys across all supported backends
- **Protected auth resources:** The default tenant, its default user/credential, and the synthetic system records are seeded as protected and cannot be deleted directly
- **Role model:** `IsAdmin` now means global system admin. `IsTenantAdmin` means tenant-scoped admin. Regular users are limited to their own tenant, own account, and own credentials
- **Password management:** User create/update APIs accept plaintext `Password`; the server hashes it before persistence. Leaving `Password` blank on update preserves the existing password. The dashboard exposes this through the Users edit modal for both admin-managed and self-service password changes
- **Protected resources:** `IsProtected` is server-controlled on tenants, users, and credentials. Protected objects cannot be deleted directly, and immutable identifiers/timestamps/ownership fields are preserved on update
- **Tenant-created seed admin:** Creating a tenant also creates `admin@armada` with password `password` plus a default credential inside that tenant; that seeded user is tenant admin only (`IsAdmin = false`, `IsTenantAdmin = true`) and those child resources are protected from direct delete
- **Authentication required:** All REST API endpoints now require authentication. Use `Authorization: Bearer default` for backward-compatible access
- **`X-Api-Key` deprecated:** The `X-Api-Key` header still works but is deprecated. If configured, it maps to a synthetic admin identity. Migrate to bearer tokens
- **New settings:** `AllowSelfRegistration` (default then: `true`; 1.0 defaults to `false`), `RequireAuthForShutdown` (default: `false`), `SessionTokenEncryptionKey` (auto-generated)

No manual changes to `settings.json` are required. Existing `ApiKey` settings continue to work.

### v0.3.0 to v0.4.0

v0.4.0 adds personas, pipelines, and prompt templates. The database schema is automatically migrated on first startup (migrations 19-23). Key changes:

- New tables: `prompt_templates`, `personas`, `pipelines`, `pipeline_stages`
- New columns: `captains.allowed_personas`, `captains.preferred_persona`, `missions.persona`, `missions.depends_on_mission_id`, `fleets.default_pipeline_id`, `vessels.default_pipeline_id`
- Built-in personas (Worker, Architect, Judge, TestEngineer) and pipelines (WorkerOnly, Reviewed, Tested, FullPipeline) are seeded automatically
- 18 built-in prompt templates are seeded automatically
- Standalone migration scripts available in `migrations/` for manual execution

### v0.4.0 to v0.5.0

v0.5.0 is focused on dispatch and pipeline stability. It adds captain model selection, startup model validation, mission runtime tracking, and a broad set of handoff, landing, cleanup, and workflow reliability improvements. The database schema is automatically migrated on first startup (migrations 24-27). Key changes:

- New columns: `captains.model`, `missions.total_runtime_ms`
- Captain model overrides are persisted across every database provider
- REST and MCP captain create/update operations validate configured models before saving
- React dashboard captain detail now exposes the captain model field and shows validation errors in a modal
- Mission detail now shows total runtime, and dispatch cleanup removes the redundant parsed-task UI
- Docker image tags, release metadata, and API documentation are updated for `v0.5.0`

### v0.6.0 to v0.7.0

v0.7.0 is focused on remote access. This release adds the local outbound tunnel client, the first shipped `Armada.Proxy` service, tunnel telemetry, server/dashboard configuration surfaces, and a bounded remote management shell for day-one operator workflows. No database schema migration is required for this release.

Key changes:

- New `RemoteControl` settings in `settings.json`, exposed through `GET /api/v1/settings` and `PUT /api/v1/settings`
- New `RemoteTunnel` health/status telemetry, exposed through `/api/v1/status`, `/api/v1/status/health`, the React dashboard, the legacy dashboard, and `armada status`
- Experimental outbound websocket tunnel client with URL normalization, handshake, heartbeat, reconnect, request/response handling, and event forwarding
- New `Armada.Proxy` service with websocket tunnel termination, a mobile-first remote operations shell, focused instance inspection APIs, live forwarded status/health/detail requests, and the initial bounded remote-management slice for fleets, vessels, voyages, missions, and captain stop
- The embedded server host now runs on Watson Webserver 7 for both HTTP and WebSocket traffic, replacing the standalone `WatsonWebsocket` dependency and fixing foreground startup handoff
- The dashboard setup wizard was rebuilt into a contained first-run workflow with direct dispatch, richer guidance, and improved server/settings ergonomics
- Dashboard internationalization now includes login language selection, persistent locale preference, route-level React coverage, legacy embedded dashboard coverage, and locale-aware date/time/number formatting
- New operator docs: `docs/REMOTE_MGMT.md`, `docs/TUNNEL_PROTOCOL.md`, `docs/PROXY_API.md`, and `docs/TUNNEL_OPERATIONS.md`
- Release metadata, Docker image tags, Postman examples, and API documentation are updated for `v0.7.0`
- Standalone no-op release scripts are available in `migrations/` for `v0.6.0 -> v0.7.0`

### v0.7.0 to v0.8.0

v0.8.0 is focused on backlog-first delivery management. This release adds normalized objective storage, explicit backlog refinement sessions with captain selection, ranked backlog management, and end-to-end linkage from backlog items into release, deployment, and incident records. The Armada server applies the required schema migration (startup migration 43) automatically on first startup across every database provider.

Key changes:

- New normalized `objectives`, `objective_refinement_sessions`, and `objective_refinement_messages` persistence across every database provider
- Objective/backlog CRUD, filtering, ranking, reorder, and backlog alias routes under `/api/v1/backlog`
- Backlog refinement sessions with explicit captain selection, transcript persistence, summary generation, and objective apply-back support
- MCP backlog CRUD and reorder coverage, plus backlog-named aliases for first-class backlog operations
- Release, deployment, and incident flows now preserve linkage back to the same objective record
- Shared version metadata, Postman examples, and current-version API docs are updated for `v0.8.0`
- Versioned migration handoff scripts are available in `migrations/` for `v0.7.0 -> v0.8.0`

### v0.8.0 to v0.9.0

v0.9.0 is focused on reliability: it eliminates the stuck-dock and dangling-handoff failure modes and hardens the orchestrator for multi-instance operation. The Armada server applies startup migration 44 automatically on first startup across every database provider.

Key changes:

- Fixed stall detection (process liveness is tracked separately from the output heartbeat, so a live-but-silent agent is still caught) plus a configurable max-mission-runtime backstop for runaways
- Cross-platform process supervision with PID-identity verification, and automatic re-drive of dangling pipeline handoffs each health cycle
- Review-timeout watchdog, an enforced global `MaxConcurrentMissions` ceiling, and non-destructive dock repair/unstick operator tools (REST + MCP)
- Merge queue background driver with hard subprocess timeouts and multi-instance-safe processing via a durable coordination lease
- Centralized, tested mission state machine (single authoritative transition table and classifiers)
- Startup migration 44 adds dock state/lease, captain process-liveness, mission review deadline, merge-entry retry/lease, and a durable coordination-lease table
- Opt-in OpenTelemetry export (OTLP collector, in-process Prometheus scrape, and/or Loki); the Docker stack ships Prometheus, Loki, and Grafana with an "Armada Reliability" dashboard
- Shared version metadata, Postman examples, and current-version API docs are updated for `v0.9.0`
- Versioned migration handoff scripts are available in `migrations/` for `v0.8.0 -> v0.9.0`

### v0.9.0 to v1.0.0

v1.0.0 is the first stable release: security hardening, a frozen and documented API surface, upgrade safety, Ask Armada as the home base, the terminal UI, Harbors, and install packages for every platform. Upgrade any 0.9.x release directly; on 0.8.x or earlier, move to 0.9.x first. Downgrades are not supported. The full procedure, backups, and restores are described above; every change is in [CHANGELOG.md](../CHANGELOG.md).

**Database**

- The Admiral applies every pending migration on first start, through migration 77, on every provider (Harbors, agent memory, vessel import, fleet actions, vessel health, Ask threads, per-vessel auto-approve, and mission failure kinds, among others). Every migration is safe to re-run.
- SQLite is backed up automatically before migrating, to `{DataDirectory}/backups/pre-migration-*` (newest 5 kept, `database.migrationBackupRetentionCount`). On a server provider take a dump first: the Admiral logs the command, and `database.requireBackupConfirmationForMigrations` makes it refuse to migrate until you confirm a backup.
- Passwords are re-hashed as salted PBKDF2-SHA256 on first start; an upgraded database cannot be used for password login by an older Admiral.

**Security and access**

- **Default credentials:** the default admin password is flagged, not blocked (the dashboard prompts for a new one; the API and TUI keep working with a warning). Changing it disables `Authorization: Bearer default`. The Admiral refuses to listen on a non-loopback hostname while default credentials are in use unless `AllowDefaultCredentialsOnNetwork` is true; Docker compose requires `ARMADA_INITIAL_ADMIN_PASSWORD`.
- **MCP:** unauthenticated calls are accepted only when the Admiral listens on localhost (`Mcp.AllowUnauthenticatedLoopback`, default true); remote MCP clients must send a credential. `backup`, `restore`, and `stop_server` need an admin credential even locally. Tool calls are rate limited per client (`mcp.toolCallsPerSecond`, default 100). Custom MCP clients must perform the `initialize` / `Mcp-Session-Id` handshake.
- **Server control:** `POST /api/v1/server/stop`, `restart`, `rebuild`, and `rollback` always require an admin; `RequireAuthForShutdown` is ignored. The `armada` CLI sends the local API key.
- **WebSocket:** `/ws` requires authentication (non-browser clients pass `?token=<token>`), events are scoped to the tenant (and `ask.*` events to the owning user), and WebSocket commands are global-admin only.
- **Self-registration** defaults to `false` for new settings files. **Credentials:** bearer tokens are shown once at creation and masked on reads. **Logins** are rate limited (`loginRateLimit`, 429 with `Retry-After`).
- **Permissions:** every route and tool declares its authorization; check-run writes and Harbor probes need a tenant admin; `POST .../enumerate` routes need only authentication. See [SECURITY_REVIEW.md](SECURITY_REVIEW.md#permission-changes-before-10).
- **Harbor:** a Harbor connecting from another host must send an Armada credential as its access key.
- **Proxy:** Armada.Proxy refuses to start with a blank or default password (compose requires `ARMADA_PROXY_PASSWORD`).
- **Docker:** containers run as non-root (UID 1654 for the Admiral and proxy, 101 for the dashboard, which now listens on 8080). Make bind-mounted `db` and `logs` directories writable by UID 1654.

**API behavior (scripts and integrations)**

- REST errors always use `ApiErrorResponse` with an `Error` code matching the HTTP status. A missing entity referenced in a create or update body is now 404 (was 400); planning and refinement routes answer 404 for a missing captain, vessel, or dock (was 409) and 400 for invalid input (was 500); deletes answer 409 for a blocking state (was 404); cross-tenant reads of users, prompt templates, memories, model endpoints, and harbors answer 404 (was 403); several validation errors that returned 200 now return 400 or 404.
- MCP tool errors carry a typed `ErrorCode` (`NotFound`, `InvalidArgument`, `Conflict`, `Forbidden`, `Unavailable`, `Failed`). Missing entities that used to return an untyped error now return `NotFound`.
- The 1.0 surface is frozen in [API_SURFACE_1.0.md](API_SURFACE_1.0.md) and covered by [COMPATIBILITY.md](COMPATIBILITY.md). Harbor split mode and self-rebuild are experimental and excluded.
- **Removed:** `POST /api/v1/ask` and `armada ask`. Use Ask Armada conversations (`/api/v1/ask/threads`).

**CLI**

- `armada go` takes a repeatable `--task` (`-t`) for multiple missions and never splits a prompt on `;` or `1.`; without `--task` the whole prompt is one mission.
- `--runtime` (`captain add`, `captain update`, `config set DefaultRuntime`) is validated: `opencode` and `api` now work, and an unknown value is an error instead of silently creating a Claude Code captain.
- New: `armada tui`, `armada health`, `armada action ...`, `armada vessel import`.

**Missions, agents, and prompt templates**

- Judges must end with a standalone `[ARMADA:VERDICT] PASS`, `FAIL`, or `NEEDS_REVISION` line (outside a code block). "Verdict: PASS" prose and bare PASS/FAIL lines no longer count. If you edited the Judge persona template, make sure it still asks for that line.
- Architects emit their plan as a fenced `armada-plan` JSON block (`[ARMADA:MISSION]` blocks were still accepted then; they were removed after 1.5.0). `[ARMADA:STATUS]` can only move a mission between InProgress and Testing.
- Missions carry a typed `FailureKind` (`MissionFailureKindEnum`), and auto-rescue decides on it. `FailureReason` is plain text without the old prefixes. Failures recorded before the upgrade have no kind and are not auto-rescued.
- Runtime failures are classified from exit codes and structured provider errors, not by searching output text, so a build error mentioning "403" no longer quarantines a captain.
- A vessel with Landing Mode `None` stops at WorkProduced and `MergeQueue` enqueues; neither merges into the vessel's working directory any more.
- Codex captains run with `--sandbox workspace-write` (codex 0.159 removed `--full-auto`).

**New settings worth reviewing:** `mcp.toolCallsPerSecond`, `mcp.allowUnauthenticatedLoopback` (default true), `ask.*` (including `captainAutoApprove`, default false; 2.0.0 replaced it with `permissions.turnDefaultPolicy`), `retention.*` (Ask threads archive after 90 idle days, finished jobs deleted after 30), `loginRateLimit`, `database.migrationBackupRetentionCount`, `database.requireBackupConfirmationForMigrations`, and the per-vessel `AutoApprove` override.

### v1.0.0 to v1.0.1

**Landing modes changed; check yours.** `LocalMerge` no longer pushes: it merges finished work into the vessel's working directory and stops there. The new `MergeAndPush` mode merges and then pushes (what `LocalMerge` did in 1.0.0), and it is the global default. Nothing is migrated, so switch any vessel, voyage, or global `landingMode` that should keep pushing from `LocalMerge` to `MergeAndPush`. The `autoPush`/`autoCreatePullRequests` settings, the "Auto-Create Pull Requests" toggle, and `armada go --push/--pr/--merge` are replaced by landing modes (`armada go --landing-mode`, `armada config set landingMode`). Step-by-step instructions: [MERGING.md](MERGING.md#upgrading-from-100-landing-modes-fixed-in-101).

### v1.0.1 to v1.1.0

**Nothing to migrate by hand.** The new schema migrations (through 91) run automatically at startup, with SQLite backed up first, and every new column has a default. Update each Harbor along with the Admiral; split mode is still experimental and the two are released together.

**Behavior changes worth knowing:**
- Dispatch is claim-first: a mission is assigned only after its captain is claimed, and captain lifecycle writes are compare-and-swap. A mission can no longer run twice.
- Every work stage is built and tested before it hands off, whatever runtime ran it, and the next stage starts from the exact commit that passed. Vessels with slow test commands take longer per stage.
- A cancelled mission stays cancelled: a late status write from a captain no longer revives it.
- API endpoint captains can stream (opt in per endpoint) and compact their context before it overflows; a transient endpoint outage is ridden through for `TransientOutageGraceMinutes` (10) before the mission fails as `Infra`.
- An integration slice merges its sibling slices and leaves the planning stages (Architect, Product Manager) out of its merge list.

**New settings worth reviewing:** `TransientOutageGraceMinutes` (default 10) and `BlockDependentsOfFailedStages` (default false; when true, the stages waiting on a failed stage show Blocked until it is restarted instead of being cancelled). Personas gain ordered captain priorities; an empty list keeps the 1.0 default-captain behavior. See [PIPELINES.md](PIPELINES.md) and [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md).

### v1.1.0 to v1.2.0

**Schema migrations run automatically; review usage capture settings after upgrading.** The new schema migrations (96 to 116, including 103 to 106 for the black box) run automatically at startup, with SQLite backed up first, and every new column has a default. Docker installs pull the `v1.2.0` images (`jchristn77/armada-server:v1.2.0`, `jchristn77/armada-dashboard:v1.2.0`, `jchristn77/armada-proxy:v1.2.0`): `git pull`, then `docker/update.sh` (or `docker\update.bat`). Update each Harbor along with the Admiral.

**Captain usage capture settings:** v1.2.0 includes on-demand usage checks and scheduled monitoring. Capture and the Claude/Gemini PTY fallback default on; review the `UsageCapture` settings and each captain's capture settings. Migration 113 resets existing captain capture flags to unset. Settings files without `UsageCapture.DefaultsRevision: 2` reset `Enabled` and `AllowPtyFallback` once, including opt-outs saved by earlier v1.2.0 builds. Turn capture or the PTY fallback off again after upgrading if you previously opted out. Migration 116 makes usage observations and captain/account links durable across restarts.

**Behavior changes worth knowing:**
- Every stage attempt is recorded as a stage outcome with its provenance and a suspected cause; failure-cause rules are data you can edit, and the built-in rules are restored at startup if deleted.
- A Judge may now review work its own captain authored when no other eligible captain is idle. Set `ExcludeReviewAuthorsFromJudge` to true to keep the old exclusion.
- Whole-list GET routes and `list_*` MCP tools are deprecated in favor of paged `enumerate` replacements; they keep working until 2.0.

**New settings worth reviewing:** `ExcludeReviewAuthorsFromJudge` (default false), `StageCheckTimeoutMinutes` (default 15), and the `Evaluation` group (budget and concurrency for Quick probes and the fixture battery, overall and per inference host, plus `BatteryDirectory`). The black box adds the `blackBox` group (`enabled`, `captureTimeoutMs`, `storage`, `retention`, `sweeper`, `summaryEndpointId`; defaults keep entries in the database for 180 days); see [the black box notes](#the-mission-and-voyage-black-box-migrations-103-to-106) below.

#### The mission and voyage black box (migrations 103 to 106)

v1.2.0 adds the mission and voyage black box: when a mission or voyage fails, the Admiral writes an entry with
where, how and why it failed, the FIX THIS brief, and ranked recovery paths. It needs no action to turn on, and there
are no breaking changes: every new table, column, field and setting is additive. What it is and how to use it are in
[BLACKBOX.md](BLACKBOX.md).

**Database.** Four schema migrations run at startup on every provider, through the normal
[upgrade procedure](#how-an-upgrade-runs). SQLite is copied to `backups/pre-migration-*` first. On a server provider,
take a dump first ([PostgreSQL: dump first](#postgresql-dump-first)); with
`database.requireBackupConfirmationForMigrations` on, the Admiral refuses to migrate until
`database.confirmedBackupForSchemaVersion` (or `ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION`) is at least the target
version it prints (116 for the complete v1.2.0 release).

| Migration | Adds |
|---|---|
| 103 | Tables `blackbox_entries`, `blackbox_objects` (object bytes in a BLOB column for the Database storage target; unique on `entry_id, name`), `blackbox_files`, `blackbox_links` and `blackbox_notes`, with their indexes. Nullable columns `missions.last_blackbox_entry_id`, `missions.start_commit`, `voyages.last_blackbox_entry_id` and `vessels.blackbox_retention_days`. |
| 104 | Table `blackbox_migrations`: one row per storage migration job, so a job resumes after a restart. |
| 105 | Column `vessels.serialize_overlapping_missions` (default false): chain a dispatched mission after an overlapping active mission. |
| 106 | Tables `blackbox_successes` (a minimal record of each successful landing, kept `blackBox.successRetentionDays`, default 7) and `blackbox_recovery_outcomes` (which recovery path ran and whether the mission later succeeded). |

No migration rewrites existing rows. The new nullable columns start empty, so missions and voyages that failed before
the upgrade have no entry until they are captured (see backfill below).

**API fields.** `Mission.LastBlackBoxEntryId`, `Mission.StartCommit`, `Voyage.LastBlackBoxEntryId` and
`Vessel.BlackBoxRetentionDays` appear on mission, voyage and vessel reads. All are null until set. Clients that
reject unknown fields need an update; tolerant readers need nothing. `Vessel.BlackBoxRetentionDays` is a per-vessel
retention override in days (0 keeps that vessel's entries forever, at most 3650, null uses
`blackBox.retention.retentionDays`); set it with `PUT /api/v1/vessels/{id}`.

**Settings.** A new `blackBox` block. On the first start the Admiral writes it into the settings file with every
property and its default (nulls included), as it does for every settings object, so expect the file to grow. Values
outside a range are clamped when the file is read, not rejected. `PUT /api/v1/settings` validates `blackBox.storage`
before applying anything (400 with the setting named) and applies black box changes without a restart. Storage
secrets are masked as `********` on reads and kept when written back masked.

| Setting | Default | Range or values |
|---|---|---|
| `blackBox.enabled` | `true` | `false` stops capture, the sweeper and garbage collection; existing entries stay readable |
| `blackBox.captureTimeoutMs` | `2000` | 100 to 30000 |
| `blackBox.summaryEndpointId` | `null` | A model endpoint id (`mep_...`) that writes a labeled summary; the rules summary is kept on any failure |
| `blackBox.storage.target` | `Database` | `Database`, `Disk`, `S3`, `AzureBlob`, `GoogleCloud`, `Cifs`, `Nfs` |
| `blackBox.storage.keyPrefix` | `armada/blackbox` | External targets only; empty restores the default |
| `blackBox.storage.compress` | `true` | gzip objects when stored |
| `blackBox.storage.maxEvidenceObjectBytes` | `1048576` (1 MB) | 65536 to 16777216 |
| `blackBox.storage.maxEntryBytes` | `8388608` (8 MB) | 1048576 to 67108864 |
| `blackBox.storage.fallbackToDatabase` | `true` | Write the entry to the database when the external store fails |
| `blackBox.storage.disk.directory` | `null` | `null` is `{DataDirectory}/blackbox`; a relative path resolves against the data directory |
| `blackBox.storage.s3.*` | `region` `us-east-1`, `usePathStyle` `true`, `useSsl` `true`, the rest `null` | `endpoint`, `region`, `bucket`, `accessKey`, `secretKey` |
| `blackBox.storage.azureBlob.*` | all `null` | `accountName`, `container`, `accessKey`, `connectionString`, `endpoint` |
| `blackBox.storage.googleCloud.*` | all `null` | `projectId`, `bucket`, `credentialsPath`, `endpoint` |
| `blackBox.storage.cifs.*` | `port` `445`, `preferEncryption` `true`, the rest `null` | `hostname`, `port` (1 to 65535), `share`, `domain`, `username`, `password` |
| `blackBox.storage.nfs.*` | `version` `3`, `userId` `0`, `groupId` `0`, the rest `null` | `hostname`, `exportPath`, `version` (2 to 4), `port` and `mountPort` (1 to 65535, `null` asks the portmapper) |
| `blackBox.retention.retentionDays` | `180` | 0 to 3650 (0 keeps entries forever) |
| `blackBox.retention.resolvedRetentionDays` | `30` | 0 to 3650 (0: resolving does not shorten retention) |
| `blackBox.retention.keepLatestPerMission` | `true` | Keep the current entry of a mission or voyage that still exists, even past expiry |
| `blackBox.retention.maxEntriesPerVessel` | `1000` | 10 to 100000 |
| `blackBox.retention.maxTotalBytes` | `1073741824` (1 GB) | 16777216 (16 MB) to 1099511627776 (1 TB) |
| `blackBox.retention.deleteWithMission` | `false` | Delete a mission's entries when the mission is purged |
| `blackBox.retention.deleteWithVessel` | `true` | Delete a vessel's entries when the vessel is deleted |
| `blackBox.retention.gcIntervalMinutes` | `60` | 5 to 1440 |
| `blackBox.retention.gcBatchSize` | `200` | 10 to 1000 |
| `blackBox.retention.orphanGraceHours` | `24` | 1 to 720 |
| `blackBox.sweeper.intervalSeconds` | `60` | 10 to 86400 |
| `blackBox.sweeper.pageSize` | `100` | 1 to 1000 |
| `blackBox.sweeper.maxEnrichmentAttempts` | `5` | 1 to 20 |

**Storage.** Keep the default. With `Database`, entries live in `blackbox_objects` inside the Armada database, need no
configuration, and are inside every SQLite backup. Choose another target only if the database should not hold the
bytes; the target is recorded per entry, so a change applies to new entries and older ones stay readable where they
were written. To move existing entries, see
[Black box retention and storage](OPERATIONS.md#black-box-retention-and-storage).

**Failures from before the upgrade.** The sweeper starts with the Admiral and, every `blackBox.sweeper.intervalSeconds`,
captures up to `pageSize` missions and `pageSize` voyages that failed and have no current entry, oldest first
(missions in `Failed`, `LandingFailed` or `Blocked`, or `Cancelled` with a failure kind other than `OperatorAction`;
voyages in `Failed` or `Cancelled`). So old failures are captured by themselves over the first sweeps. To capture them
at once, run a backfill as a global admin:

```bash
curl -X POST -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  http://127.0.0.1:7890/api/v1/blackbox/backfill -d '{"Since": "2026-09-01T00:00:00Z", "MaxSubjects": 1000}'
```

```json
{"Mode":"Backfill","Scanned":42,"Captured":41,"Skipped":1,"Failed":0,"EnrichmentRequeued":0,"StartedUtc":"2026-10-29T21:11:40.016805Z","FinishedUtc":"2026-10-29T21:11:52.204113Z"}
```

`Since` is optional (subjects last updated at or after it); `MaxSubjects` defaults to 1000 and is clamped to 1 to
100000, applied to missions and to voyages separately. Backfill and sweep are idempotent: a subject with a current
entry is skipped. Entries made this way have `CaptureMode` `Backfill` or `Sweeper` and lower fidelity than an inline
capture: they are built from the stored rows, so the exception, command output and checkout state at the failure are
usually missing. Their retention counts from the capture time, not from the original failure.

**Doctor.** `GET /api/v1/doctor` returns 12 checks instead of 11 (`armada doctor` runs its own local checks and is
unchanged). The new one, "Black Box Storage", passes when the configured target validates and answers its health check, fails with the reason (and what
fallback will do) otherwise, and warns when `blackBox.enabled` is false. Scripts that assert the check count need the
new number.

**Harbors.** Black box capture and storage run on the Admiral only; a Harbor needs no change for it. Update each
Harbor along with the Admiral as usual. How evidence is read from Harbor docks is in
[HARBOR.md](HARBOR.md#black-box-evidence-on-harbor-hosted-missions).

### v1.2.0 to v1.3.0

v1.3.0 adds concurrency limits and the mission hierarchy, usage-based captain selection, and fleet action modes. Schema migrations 117 through 130 run automatically at startup on every provider through the normal [upgrade procedure](#how-an-upgrade-runs). Fresh installs and populated v1.2 upgrades run the same ordered migrations.

**Before you upgrade.** Back up the database (and, for captain selection, the protected settings and usage identity). Downgrading in place is not supported: migration 121 removes columns v1.2.0 reads. To return to v1.2.0, restore the pre-upgrade backup; do not point a v1.2.0 binary at an upgraded database.

#### Breaking changes

These are an owner-approved [compatibility exception](COMPATIBILITY.md#history) with no deprecation period.

| Removed | Replacement |
|---|---|
| `Vessel.AllowConcurrentMissions` | `MaxParallelVoyages` and `MaxParallelMissionsPerVoyage` (0 = unlimited). A 1.x Admiral answers a request that still sends the boolean with `400` and migration guidance. |
| `Captain.CurrentMissionId`, `Captain.CurrentDockId` | `Captain.ActiveMissionIds`; each mission carries its own `DockId` and `ProcessId`. |
| Helm `--allow-concurrent` | `--max-parallel-voyages` and `--max-parallel-missions-per-voyage`. |

Before and after:

```text
REST    PUT /api/v1/vessels/{id}   {"AllowConcurrentMissions": true}
     -> PUT /api/v1/vessels/{id}   {"MaxParallelVoyages": 0, "MaxParallelMissionsPerVoyage": 0}

MCP     update_vessel { "allowConcurrentMissions": false }
     -> update_vessel { "maxParallelVoyages": 1, "maxParallelMissionsPerVoyage": 1 }

SDK     captain.CurrentMissionId
     -> captain.ActiveMissionIds   (a list; recompile against the v1.3.0 Armada.Client)

Helm    armada vessel update vsl_... --allow-concurrent
     -> armada vessel update vsl_... --max-parallel-voyages 0 --max-parallel-missions-per-voyage 0
```

Helm also parses strictly now: an unknown option (`armada mission list --bogus`) or a stray extra argument fails with a non-zero exit before any request, where earlier versions ignored it.

#### Concurrency and the mission hierarchy (migrations 117 to 121)

| Migration | Change |
|---|---|
| 117 | Numeric vessel limits. `AllowConcurrentMissions=false` becomes 1/1 and `true` becomes 0/0, so existing vessels schedule as before. New vessels default to 1 voyage and 4 missions per voyage. |
| 118 | Captain slots (`MaxConcurrency`), per-mission heartbeat and recovery, and exclusive session ids. Existing ApiEndpoint and Mux captains become concurrency 4; every other runtime becomes 1. |
| 119 | Mission hierarchy and branch metadata (`ParentMissionId`, `BranchStrategy`, `OwnedPaths`, `Depth`) and `ReadyUtc`/`AssignedUtc`. Rescue links move from `ParentMissionId` to `RescueOfMissionId`. |
| 120 | Indexed mission wait intervals, deleted with their mission; closed intervals are kept `Concurrency.WaitIntervalRetentionDays`. |
| 121 | Normalizes live legacy Testing jobs to InProgress, moves process ids and session owners onto missions and sessions, and removes `captains.current_mission_id`, `captains.current_dock_id` and `vessels.allow_concurrent_missions` (SQLite uses native column removal, keeping constraints and indexes). |

**What changes in scheduling after the upgrade:**

- The only scheduling change on upgrade is that ApiEndpoint and Mux captains run up to 4 missions each. Set their `MaxConcurrency` back to 1 to keep serial operation.
- The endpoint, runtime and global caps (`InferenceOptions.MaxConcurrentMissions`, runtime `MaxConcurrent`, `MaxConcurrentMissions`) now count running missions instead of working captains. With every captain at 1 the numbers are the same, so this changes behavior only together with the endpoint captain change above.
- Lowering any limit stops new admissions and never stops running work.
- Verification, review and landing no longer hold a captain slot.

See [SCHEDULING.md](SCHEDULING.md#capacity) for how the limits combine and [CONCURRENCY_TESTING.md](CONCURRENCY_TESTING.md) to test the admission path.

**Settings.** The new `Concurrency` group (defaults for new vessels and captains, `MaxCaptainConcurrency` 256, `MaxHierarchyDepth` 4, `StarvationWarningMinutes` 60, `AdmissionLockTimeoutSeconds` 30, `WaitIntervalRetentionDays`) is written into the settings file on first start and is editable at `PUT /api/v1/settings` with its revision. Setters clamp out-of-range values and log the supplied and effective values; captain defaults are normalized against `MaxCaptainConcurrency` regardless of JSON property order. Negative vessel defaults clamp to 1; zero stays unlimited. The existing `MaxConcurrentMissions` now clamps negative values to 1 and values above 10000 to 10000 instead of rejecting the settings file.

**Architect plans.** Built-in Architect prompts now request `armada-plan` contract version 4 (`parent`, `ownedPaths`, `readsPaths`, `branchStrategy`); versions 2 and 3 are still accepted. (`dependsOn` was read as `parent` with a warning through 1.5.0 and has since been removed.) Untouched built-in persona briefs and prompt templates upgrade automatically; edited ones are kept. See [PIPELINES.md](PIPELINES.md#contract-version-4-hierarchy-and-owned-paths).

**Planning and refinement** persistence remains SQLite-only, as in v1.2.0; the other providers keep their existing unsupported-session behavior.

#### Captain selection (migrations 123 to 130)

Migrations 123 through 128 add immutable selection history, capture timing, current-attempt correlation and operational uncertainty for unreserved work. Migration 127 adds immutable execution attribution, mission recovery authorizations and retained reconsideration deadlines. Migration 128 adds each captain's last assignment time, backfilled from existing mission assignments, so selection tie-breaking no longer depends on unrelated captain updates. Migration 129 adds `captain_selection_omitted_candidates`. Migration 130 rewrites the SQLite default tenant's timestamps as zone-qualified UTC; they were stored without a zone and read as local time. Existing live executions are adopted before dispatch without reconstructing historical decisions.

- The `UsageSelection` mode stays `Observe` with strategy `FirstAvailable`, so routing does not change. Enforce is never enabled by the upgrade.
- Review the group in Server settings (Captain selection) or `GET /api/v1/settings`, especially `ReservePercent`, `PerAttemptReservationPercent`, `UnknownUsageBehavior` and `DecisionRetentionDays`.
- If you run the bundled telemetry stack, open the **Armada Captain Selection** Grafana dashboard (uid `armada-captain-selection`) and check Observe divergence and waits before considering Enforce. The **Armada Concurrency** dashboard sits beside it.
- Decision history retention runs on every provider, pruning decisions older than `DecisionRetentionDays` (default 90) in bounded batches.
- See the [usage selection operator guide](usage-selection/OPERATIONS.md) for moving to Enforce, and the [implementation and acceptance guide](usage-selection/ENFORCEMENT_AND_MISSION_INSPECTION.md) for inspecting captures and selection diagnostics.

Migration 122 adds fleet action applicability commands and the report-only Audit and Research mission modes.

#### Contract changes to act on

- `POST /api/v1/missions` always answers `201` with the Mission. A mission no captain can take yet stays `Pending` and
  carries an `X-Armada-Warning` header; earlier versions wrapped it as `{ "Mission": ..., "Warning": ... }`. Read `Id`
  from the body in both cases. The .NET clients, Helm, the TUI, the Dashboard and Mobile read both shapes. MCP
  `create_mission` is unchanged.
- Mission create (REST, MCP and WebSocket) now returns once the mission is admitted, usually `Assigned`, and
  provisions the dock and launches the agent in the background. Poll the mission, or watch `mission.status_changed`,
  for `InProgress` instead of expecting it in the create response. A failed launch returns the mission to `Pending`.
- The captain-selection REST routes now use the same PascalCase bodies and error envelope (`Error`, `Message`, `Data`)
  as every other route. A stale recovery revision returns `409` with `Data.Code` `RecoveryRevisionConflict`.
- Decision detail stores the candidates that explain a decision (the selected, proposed and requested captains, plus the
  25 nearest to eligibility for a wait) and counts the rest by reason in `OmittedCandidates`. Decisions recorded before
  the upgrade keep every candidate row. An automatic retry is recorded with `Trigger` `Redispatch`.
- A request-body value that does not bind returns `400` with a message naming the field and what it accepts, and
  `Data.Code` `InvalidJsonValue` (or `MalformedJson`) with `Data.Field`. Earlier messages named .NET types.
- Helm writes errors and diagnostics to stderr and shows the server's own message. Scripts that parsed error text from
  stdout must read stderr; exit codes are unchanged.

### v1.3.0 to v1.4.0

Schema migrations 131 and 132 run automatically at startup on every provider through the normal [upgrade procedure](#how-an-upgrade-runs); SQLite is backed up first. Migration 131 records the start time of each local agent process with its mission (`missions.process_started_pid`, `missions.process_started_utc`). Migration 132 adds `ask_threads.harbor_id` and `ask_threads.working_directory`, so an Ask Armada conversation can run on a Harbor in a chosen folder. Existing conversations keep running on the Admiral host in a scratch folder until you set either one.

Update each Harbor along with the Admiral: a Harbor older than 1.4.0 runs an Ask conversation's folder as given and does not expand a leading `~`. No settings change is required.
