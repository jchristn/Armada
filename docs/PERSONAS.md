# Personas and Prompt Templates -- Implementation Record

This is the original implementation plan for personas, pipelines, and prompt templates, kept as a record of how the
features were built. Every phase below shipped. For how the features behave today, read
[PERSONAS_GUIDE.md](PERSONAS_GUIDE.md), [PIPELINES.md](PIPELINES.md), and [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md);
where this record and the code disagree, the code wins. Notes marked "Current:" describe how the shipped code differs
from the original plan.

The plan covered two interrelated features:

1. **Personas** -- Named agent roles (Architect, Worker, Judge, Test Engineer, etc.) that define what a captain does during a mission, with user-extensible persona definitions and per-captain capability constraints.
2. **Prompt Templates** -- Extracting all hardcoded prompts from C# code into user-editable, database-stored templates with embedded resource defaults as fallbacks.

Design choices:
- **Option B**: Persona is a property of the task/mission, not the captain. Any captain can fill any role.
- **Option 3**: Ship embedded resource defaults, allow database-stored overrides.
- **Level 2**: Pipeline configured at fleet/vessel level, overridable per dispatch.

---

## Ordered captain priorities

Personas can define `captainPriorities`, an ordered list of runtime/model/endpoint/minimum-tier matchers. Every supplied field in an entry must match. `priorityAvailability` chooses `FallThrough` or `WaitForFirstPriority`; `priorityExhaustion` chooses `Wait` or `UseEligibleCaptain`. The first-priority wait policy never uses lower entries or general fallback. Empty lists retain legacy default-captain behavior.

A nonempty hierarchy replaces the persona default captain; explicit dispatch/voyage captain choices retain precedence. Routing is evaluated for every stage and Architect-generated mission, without binding a persona role to a provider. The hierarchy selects configured captains and does not change their model or endpoint. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) for matching, precedence, configuration, and examples.

Since 1.6.0 a priority entry (and an escalation rung) can also name a `captainId` or a `loginId`. Those AND with the
runtime, model, endpoint and tier fields like the others, so `{ "loginId": "rlg_work", "model": "claude-opus-5-5" }`
matches only Opus captains bound to that [runtime login](RUNTIME_LOGINS.md). Saving checks only the shape of an entry
(a blank or oversized id is rejected); an id that matches no captain in the tenant is stored and simply never
matches, so check the routing explanation after deleting a login. A persona also gained
`selectionStrategy`: `FirstAvailable`, `MostRemainingAllowance` (lowest usage, measured per login) or
`MostUsedAllowance` (drain one login before the next). Null keeps the server-wide usage selection strategy, and a
strategy on the mission, the voyage assignment or the pipeline stage wins over the persona's. Migration 147 added the
columns on all four database providers; existing personas keep empty matchers and a null strategy, so they route as
before. A priority list such as `[login personal, login foundation, runtime ClaudeCode]` is the usual way to say
"spend the personal subscription first"; the selection decision names the priority that won.

Current: since 1.5.0 a persona also has an `EscalationLadder`, an ordered list of captain classes with the same
matcher fields, stored as rows in `persona_escalation_rungs` (migration 136). It decides where a stage goes when its
captain cannot finish; with an empty ladder, escalation goes only to a strictly higher tier. Pipelines gained a
`judgeStrength` rule (`Off`, `Wait`, `ProceedAndFlag`) that holds the Judge to the strength of the work it reviews.
Routing and the mission prompt now live in separate services (`MissionCaptainRouter`, `MissionInstructionWriter`)
behind the `MissionService` facade, so method names in the phases below point at code that has since moved. See
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#escalation-ladder) and [PERSONAS_GUIDE.md](PERSONAS_GUIDE.md#escalation-ladders).


## Table of Contents

- [Phase 1: Prompt Template Infrastructure](#phase-1-prompt-template-infrastructure)
- [Phase 2: Persona Model and Storage](#phase-2-persona-model-and-storage)
- [Phase 3: Pipeline Configuration](#phase-3-pipeline-configuration)
- [Phase 4: Admiral Dispatch Integration](#phase-4-admiral-dispatch-integration)
- [Phase 5: Built-in Persona Prompt Templates](#phase-5-built-in-persona-prompt-templates)
- [Phase 6: Dashboard UI](#phase-6-dashboard-ui)
- [Phase 7: MCP and REST API](#phase-7-mcp-and-rest-api)
- [Phase 8: Tests](#phase-8-tests)
- [Phase 9: Documentation](#phase-9-documentation)
- [Appendix A: Migration Summary](#appendix-a-migration-summary)
- [Appendix B: Hardcoded Prompts Inventory](#appendix-b-hardcoded-prompts-inventory)
- [Appendix C: Template Placeholder Reference](#appendix-c-template-placeholder-reference)

---

## Phase 1: Prompt Template Infrastructure

Extract all hardcoded prompts into a template system with embedded defaults and database overrides.

### 1.1 Prompt Template Model

- [x] Create `src/Armada.Core/Models/PromptTemplate.cs`
  - `Id` (string, `ptpl_` prefix)
  - `TenantId` (string?)
  - `Name` (string, unique key, e.g. `"mission.rules"`, `"mission.context_conservation"`, `"persona.worker"`)
  - `Description` (string?, human-readable purpose)
  - `Category` (string, e.g. `"mission"`, `"persona"`, `"commit"`, `"landing"`)
  - `Content` (string, the template body with `{Placeholder}` parameters)
  - `IsBuiltIn` (bool, true for system defaults -- cannot be deleted, only overridden)
  - `Active` (bool)
  - `CreatedUtc`, `LastUpdateUtc`

### 1.2 Database Schema: `prompt_templates` Table

**DDL (SQLite reference -- adapt types per driver):**

```sql
CREATE TABLE IF NOT EXISTS prompt_templates (
    id              TEXT PRIMARY KEY,
    tenant_id       TEXT,
    name            TEXT NOT NULL,
    description     TEXT,
    category        TEXT NOT NULL DEFAULT 'mission',
    content         TEXT NOT NULL,            -- SQLite: TEXT, MySQL: LONGTEXT, PG: TEXT, MSSQL: NVARCHAR(MAX)
    is_built_in     INTEGER NOT NULL DEFAULT 0,
    active          INTEGER NOT NULL DEFAULT 1,
    created_utc     TEXT NOT NULL,
    last_update_utc TEXT NOT NULL,
    FOREIGN KEY (tenant_id) REFERENCES tenants(id)
);
```

**Indexes:**

```sql
CREATE UNIQUE INDEX idx_prompt_templates_tenant_name ON prompt_templates(tenant_id, name);
CREATE INDEX idx_prompt_templates_category ON prompt_templates(category);
CREATE INDEX idx_prompt_templates_active ON prompt_templates(active);
```

**Implementation checklist:**

- [x] Create `IPromptTemplateMethods` interface in `src/Armada.Core/Database/Interfaces/`
  - `CreateAsync`, `ReadAsync`, `ReadByNameAsync`, `UpdateAsync`, `DeleteAsync`, `ExistsAsync`, `AllAsync`
- [x] Implement for SQLite in `src/Armada.Core/Database/Sqlite/Implementations/PromptTemplateMethods.cs`
- [x] Implement for MySQL in `src/Armada.Core/Database/Mysql/Implementations/PromptTemplateMethods.cs`
  - Use `LONGTEXT` for `content` column
- [x] Implement for PostgreSQL in `src/Armada.Core/Database/Postgresql/Implementations/PromptTemplateMethods.cs`
  - Use `TEXT` for `content` column
- [x] Implement for SQL Server in `src/Armada.Core/Database/SqlServer/Implementations/PromptTemplateMethods.cs`
  - Use `NVARCHAR(MAX)` for `content` column
- [x] Add in-code `SchemaMigration` entry (next sequence number after current max) in each driver's `TableQueries.cs`:
  - SQLite: `src/Armada.Core/Database/Sqlite/Queries/TableQueries.cs` (migration 19)
  - MySQL: `src/Armada.Core/Database/Mysql/Queries/TableQueries.cs`
  - PostgreSQL: `src/Armada.Core/Database/Postgresql/Queries/TableQueries.cs`
  - SQL Server: `src/Armada.Core/Database/SqlServer/Queries/TableQueries.cs`
  - Each migration must include CREATE TABLE + all CREATE INDEX statements
- [x] Add the table to the initial schema DDL in each driver's `TableQueries.cs` (for fresh installs)
- [x] Schema changes are applied by the in-code `SchemaMigration` entries at startup. (Current: no standalone
  `migrations/migrate_add_*.sh` / `.bat` scripts were shipped for these tables; the planned script names below do not
  exist.)
- [x] Wire into `DatabaseDriver` as `PromptTemplates` property

### 1.3 Embedded Resource Defaults

Embedded defaults are stored inline in `PromptTemplateService.cs` constructor rather than as separate resource files.
This avoids the .csproj embedded resource complexity and keeps templates co-located with the service that uses them.

- [x] Define all built-in template content in `PromptTemplateService._EmbeddedDefaults` dictionary
  - `mission.rules` -- worktree rules, ASCII-only, exit codes
  - `mission.context_conservation` -- critical context window rules
  - `mission.merge_conflict_avoidance` -- multi-captain conflict rules
  - `mission.progress_signals` -- ARMADA:PROGRESS/STATUS/MESSAGE format
  - `mission.model_context_updates` -- instructions for updating vessel model context
  - `commit.instructions_preamble` -- commit message instructions, sent with every mission
  - `commit.trailers_preamble` -- introduces the Armada commit trailers; sent only when commit metadata is enabled
  - `agent.launch_prompt` -- short CLI prompt wrapper
  - `persona.worker` -- default worker persona (current captain behavior)
  - `persona.architect` -- architect persona
  - `persona.judge` -- judge/reviewer persona
  - `persona.test_engineer` -- test writing persona
  - `persona.linter` -- style/correctness linter persona (code and documentation)
  - Current: the shipped defaults also include `persona.product_manager`, `persona.usability_engineer`,
    `persona.recorder`, `mission.playbooks_wrapper`, `ask.system` (the Ask Armada system prompt), and
    `vessel.build_context`, plus the structure and landing templates from 1.8

### 1.4 Template Resolution Service

- [x] Create `src/Armada.Core/Services/PromptTemplateService.cs` implementing `IPromptTemplateService`
  - `ResolveAsync(string name)` -- check database first, fall back to embedded resource
  - `RenderAsync(string name, Dictionary<string, string> parameters)` -- resolve + substitute placeholders
  - `SeedDefaultsAsync()` -- on startup, ensure all built-in templates exist in database (insert if missing, do not overwrite user edits)
  - `ListAsync(string? category)` -- list all templates, merged view of DB + embedded
  - `ResetToDefaultAsync(string name)` -- restore a template to its embedded resource content
- [x] Create `IPromptTemplateService` interface in `src/Armada.Core/Services/Interfaces/`

### 1.5 Refactor MissionService.GenerateClaudeMdAsync

- [x] Replace inline string concatenation with calls to `IPromptTemplateService.RenderAsync()`
- [x] Each section becomes a named template resolved through the service (`ResolveSectionAsync`)
- [x] The method assembles sections: resolve each template, concatenate in order
- [x] Preserve all existing behavior via `GetHardcodedFallback` when template service is null
- [x] Persona-aware: `ResolvePersonaPromptAsync` resolves `persona.{name}` template for the mission preamble
- [x] Template params dictionary built from mission/vessel/captain context

### 1.6 Refactor AgentLifecycleHandler Launch Prompt

- [x] Replace hardcoded prompt at `AgentLifecycleHandler.cs:100` with template resolution
- [x] Template name: `agent.launch_prompt`
- [x] Hardcoded fallback preserved for backward compatibility
- [x] Wired `IPromptTemplateService` into AgentLifecycleHandler constructor

### 1.7 Refactor MessageTemplateService

- [x] `commit.instructions_preamble` template seeded via PromptTemplateService.SeedDefaultsAsync
- [x] Inject IPromptTemplateService into MessageTemplateService to resolve preamble at runtime

### 1.8 Full Template Coverage -- Zero Hardcoded Prompt Strings

Goal: every string that forms part of a prompt to an agent must be resolvable from a template, so it is editable in the dashboard. The following items are still hardcoded in `MissionService.GenerateClaudeMdAsync` and `MissionLandingHandler`:

- [x] Create template `mission.captain_instructions_wrapper` (category: "structure")
  - Default: `## Captain Instructions\n{CaptainInstructions}\n`
  - Rendered only when `{CaptainInstructions}` is non-empty
- [x] Create template `mission.project_context_wrapper` (category: "structure")
  - Default: `## Project Context\n{ProjectContext}\n`
  - Rendered only when `{ProjectContext}` is non-empty
- [x] Create template `mission.code_style_wrapper` (category: "structure")
  - Default: `## Code Style\n{StyleGuide}\n`
  - Rendered only when `{StyleGuide}` is non-empty
- [x] Create template `mission.model_context_wrapper` (category: "structure")
  - Default: `## Model Context\nThe following context was accumulated by AI agents during previous missions on this repository. Use this information to work more effectively.\n\n{ModelContext}\n`
  - Rendered only when model context is enabled and `{ModelContext}` is non-empty
- [x] Create template `mission.metadata` (category: "structure")
  - Default: `# Mission Instructions\n\n{PersonaPrompt}\n\n## Mission\n- **Title:** {MissionTitle}\n- **ID:** {MissionId}\n- **Voyage:** {VoyageId}\n\n## Description\n{MissionDescription}\n\n## Repository\n- **Name:** {VesselName}\n- **Branch:** {BranchName}\n- **Default Branch:** {DefaultBranch}\n`
  - This controls the entire mission metadata layout -- users can rearrange, add, or remove fields
- [x] Create template `mission.existing_instructions_wrapper` (category: "structure")
  - Default: `\n## Existing Project Instructions\n\n{ExistingClaudeMd}`
  - Rendered only when the repo already has a CLAUDE.md
- [x] Create template `landing.pr_body` (category: "landing")
  - Default: `## Mission\n**{MissionTitle}**\n\n{MissionDescription}`
  - Currently hardcoded in `MissionLandingHandler.cs:215-221`
- [x] Refactor `MissionService.GenerateClaudeMdAsync` to resolve all wrapper/metadata sections through `ResolveSectionAsync` instead of inline strings
- [x] Refactor `MissionLandingHandler` PR body generation to resolve through template service
- [x] Refactor `MessageTemplateService.RenderCommitInstructionsAsync` to resolve `commit.instructions_preamble` (and `commit.trailers_preamble`) through `ResolveAsync`, so operator edits apply
- [x] Seed all new templates in `PromptTemplateService._EmbeddedDefaults` (7 new: 6 structure + 1 landing)
- [x] Update dashboard Prompt Template editor with category tab bar for quick filtering by structure/mission/persona/commit/landing/agent

---

## Phase 2: Persona Model and Storage

### 2.1 Persona Model

- [x] Create `src/Armada.Core/Models/Persona.cs`
  - `Id` (string, `prs_` prefix)
  - `TenantId` (string?)
  - `Name` (string, unique, e.g. `"Worker"`, `"Architect"`, `"Judge"`, `"Test Engineer"`)
  - `Description` (string?, what this persona does)
  - `PromptTemplateName` (string, references a PromptTemplate by name, e.g. `"persona.worker"`)
  - `IsBuiltIn` (bool, true for system-shipped personas)
  - `Active` (bool)
  - `CreatedUtc`, `LastUpdateUtc`

### 2.2 Database Schema: `personas` Table

**DDL (SQLite reference -- adapt types per driver):**

```sql
CREATE TABLE IF NOT EXISTS personas (
    id                   TEXT PRIMARY KEY,
    tenant_id            TEXT,
    name                 TEXT NOT NULL,
    description          TEXT,
    prompt_template_name TEXT NOT NULL,       -- references prompt_templates.name
    is_built_in          INTEGER NOT NULL DEFAULT 0,
    active               INTEGER NOT NULL DEFAULT 1,
    created_utc          TEXT NOT NULL,
    last_update_utc      TEXT NOT NULL,
    FOREIGN KEY (tenant_id) REFERENCES tenants(id)
);
```

**Indexes:**

```sql
CREATE UNIQUE INDEX idx_personas_tenant_name ON personas(tenant_id, name);
CREATE INDEX idx_personas_active ON personas(active);
CREATE INDEX idx_personas_prompt_template ON personas(prompt_template_name);
```

**Implementation checklist:**

- [x] Create `IPersonaMethods` interface in `src/Armada.Core/Database/Interfaces/`
  - `CreateAsync`, `ReadAsync`, `ReadByNameAsync`, `UpdateAsync`, `DeleteAsync`, `ExistsAsync`, `AllAsync`
- [x] Implement for SQLite in `src/Armada.Core/Database/Sqlite/Implementations/PersonaMethods.cs`
- [x] Implement for MySQL in `src/Armada.Core/Database/Mysql/Implementations/PersonaMethods.cs`
- [x] Implement for PostgreSQL in `src/Armada.Core/Database/Postgresql/Implementations/PersonaMethods.cs`
- [x] Implement for SQL Server in `src/Armada.Core/Database/SqlServer/Implementations/PersonaMethods.cs`
- [x] Add in-code `SchemaMigration` entry in each driver's `TableQueries.cs` (CREATE TABLE + indexes)
- [x] Add the table to the initial schema DDL in each driver's `TableQueries.cs`
- [x] Startup `SchemaMigration` only (no standalone migration scripts).
- [x] Wire into `DatabaseDriver` as `Personas` property

### 2.3 Built-in Persona Seeding

- [x] On startup, seed default personas if they don't exist:
  - `Worker` -- standard mission executor (current behavior)
  - `Architect` -- plans voyages and decomposes work into missions
  - `Judge` -- reviews completed mission diffs through three lenses (correctness, blast radius, source fidelity); must exhibit a concrete affected case to block
  - `Test Engineer` -- writes/updates tests for mission changes
  - Current: eight built-in personas are seeded: `Worker`, `Architect`, `Product Manager`, `Usability Engineer`,
    `Judge`, `Test Engineer`, `Linter`, and `Recorder` (`PersonaSeedService`); the legacy name `TestEngineer` is
    still accepted as an alias for `Test Engineer`
- [x] Built-in personas reference built-in prompt templates (`persona.worker`, etc.)

### 2.4 Captain Persona Capabilities

**New columns on `captains` table:**

```sql
ALTER TABLE captains ADD COLUMN allowed_personas TEXT;       -- nullable JSON array, e.g. '["Worker","Judge"]'
ALTER TABLE captains ADD COLUMN preferred_persona TEXT;      -- nullable, e.g. 'Architect'
```

**Indexes:**

```sql
CREATE INDEX idx_captains_preferred_persona ON captains(preferred_persona);
```

**Implementation checklist:**

- [x] Add `AllowedPersonas` (string?, nullable JSON array) to `Captain` model
  - `null` means "can take on any persona" (default)
  - When set, contains a list of persona names the captain is allowed to fill, e.g. `["Worker", "Judge"]`
  - Current: this is a hard filter. A mission whose persona no idle captain is allowed to serve stays `Pending`;
    only a preferred captain (`RequestedCaptainId`, see [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md)) bypasses it
- [x] Add `PreferredPersona` (string?, nullable) to `Captain` model
  - Optional hint for dispatch priority
- [x] Add in-code `SchemaMigration` entry in each driver's `TableQueries.cs` (ALTER TABLE + index)
- [x] Startup `SchemaMigration` only (no standalone migration scripts).
- [x] Update `McpCaptainTools` to expose both fields on create/update
- [x] Update `CaptainCreateArgs` and `CaptainUpdateArgs`

### 2.5 Mission Persona Assignment

**New columns on `missions` table:**

```sql
ALTER TABLE missions ADD COLUMN persona TEXT;                -- nullable, e.g. 'Worker', 'Judge'
```

**Indexes:**

```sql
CREATE INDEX idx_missions_persona ON missions(persona);
```

**Implementation checklist:**

- [x] Add `Persona` (string?, nullable) to `Mission` model
  - When set, indicates which persona this mission requires
  - `null` defaults to `"Worker"` for backward compatibility
- [x] Add in-code `SchemaMigration` entry in each driver's `TableQueries.cs` (ALTER TABLE + index)
- [x] Startup `SchemaMigration` only (no standalone migration scripts).
- [x] Update `McpMissionTools` to expose `persona` on create/update

---

## Phase 3: Pipeline Configuration

### 3.1 Pipeline Model

A pipeline is an ordered list of persona stages that a dispatch goes through.

- [x] Create `src/Armada.Core/Models/Pipeline.cs`
  - `Id` (string, `ppl_` prefix)
  - `TenantId` (string?)
  - `Name` (string, e.g. `"Default"`, `"FullReview"`, `"WorkerOnly"`)
  - `Description` (string?)
  - `Stages` (List<PipelineStage>) -- ordered list
  - `IsBuiltIn` (bool)
  - `Active` (bool)
  - `CreatedUtc`, `LastUpdateUtc`

- [x] Create `src/Armada.Core/Models/PipelineStage.cs`
  - `Order` (int, 1-based)
  - `PersonaName` (string, references a Persona by name)
  - `IsOptional` (bool, if true the Admiral may skip this stage). Reserved: no skip policy was implemented, so
    dispatch runs every stage regardless (see [PIPELINES.md](PIPELINES.md))
  - `Description` (string?, e.g. "Plan the voyage", "Execute the mission", "Review the diff")
  - Current: stages also carry `RequiresReview` (bool) and `ReviewDenyAction` (`RetryStage` by default, or
    `FailPipeline`); see [PIPELINES.md](PIPELINES.md)

### 3.2 Database Schema: `pipelines` and `pipeline_stages` Tables

**DDL (SQLite reference -- adapt types per driver):**

```sql
CREATE TABLE IF NOT EXISTS pipelines (
    id              TEXT PRIMARY KEY,
    tenant_id       TEXT,
    name            TEXT NOT NULL,
    description     TEXT,
    is_built_in     INTEGER NOT NULL DEFAULT 0,
    active          INTEGER NOT NULL DEFAULT 1,
    created_utc     TEXT NOT NULL,
    last_update_utc TEXT NOT NULL,
    FOREIGN KEY (tenant_id) REFERENCES tenants(id)
);

CREATE TABLE IF NOT EXISTS pipeline_stages (
    id              TEXT PRIMARY KEY,
    pipeline_id     TEXT NOT NULL,
    stage_order     INTEGER NOT NULL,
    persona_name    TEXT NOT NULL,
    is_optional     INTEGER NOT NULL DEFAULT 0,
    description     TEXT,
    FOREIGN KEY (pipeline_id) REFERENCES pipelines(id) ON DELETE CASCADE
);
```

**Indexes:**

```sql
-- pipelines
CREATE UNIQUE INDEX idx_pipelines_tenant_name ON pipelines(tenant_id, name);
CREATE INDEX idx_pipelines_active ON pipelines(active);

-- pipeline_stages
CREATE INDEX idx_pipeline_stages_pipeline ON pipeline_stages(pipeline_id);
CREATE UNIQUE INDEX idx_pipeline_stages_order ON pipeline_stages(pipeline_id, stage_order);
CREATE INDEX idx_pipeline_stages_persona ON pipeline_stages(persona_name);
```

**Implementation checklist:**

- [x] Create `IPipelineMethods` interface in `src/Armada.Core/Database/Interfaces/`
  - `CreateAsync`, `ReadAsync`, `ReadByNameAsync`, `UpdateAsync`, `DeleteAsync`, `ExistsAsync`, `AllAsync`
  - Must handle loading/saving stages as part of pipeline CRUD (join or separate queries)
- [x] Implement for SQLite in `src/Armada.Core/Database/Sqlite/Implementations/PipelineMethods.cs`
- [x] Implement for MySQL in `src/Armada.Core/Database/Mysql/Implementations/PipelineMethods.cs`
- [x] Implement for PostgreSQL in `src/Armada.Core/Database/Postgresql/Implementations/PipelineMethods.cs`
- [x] Implement for SQL Server in `src/Armada.Core/Database/SqlServer/Implementations/PipelineMethods.cs`
- [x] Add in-code `SchemaMigration` entry in each driver's `TableQueries.cs` (both CREATE TABLEs + all indexes)
- [x] Add both tables to the initial schema DDL in each driver's `TableQueries.cs`
- [x] Startup `SchemaMigration` only (no standalone migration scripts).
- [x] Wire into `DatabaseDriver` as `Pipelines` property

### 3.3 Built-in Pipeline Seeding

- [x] Seed default pipelines on startup:
  - `WorkerOnly` -- `[Worker]` (backward compatible, current behavior)
  - `Reviewed` -- `[Worker, Judge]`
  - `FullPipeline` -- `[Architect, Worker, Test Engineer, Judge]`
  - `Tested` -- `[Worker, Test Engineer, Judge]`
  - Current: `FullPipeline` is `[Product Manager, Architect, Worker, Usability Engineer, Test Engineer, Linter,
    Judge, Recorder]`, and a fifth built-in, `Recorded`, is `[Worker, Recorder]`. Every stage except Recorder
    requires review in the built-ins, and the Judge stage's deny action is `FailPipeline`

### 3.4 Fleet/Vessel Pipeline Configuration

**New columns on `fleets` and `vessels` tables:**

```sql
ALTER TABLE fleets ADD COLUMN default_pipeline_id TEXT;
ALTER TABLE vessels ADD COLUMN default_pipeline_id TEXT;
```

**Indexes:**

```sql
CREATE INDEX idx_fleets_default_pipeline ON fleets(default_pipeline_id);
CREATE INDEX idx_vessels_default_pipeline ON vessels(default_pipeline_id);
```

**Implementation checklist:**

- [x] Add `DefaultPipelineId` (string?, nullable, `ppl_` prefix) to `Fleet` model
- [x] Add `DefaultPipelineId` (string?, nullable, `ppl_` prefix) to `Vessel` model
  - Vessel setting overrides fleet setting
  - `null` means use `WorkerOnly` for backward compatibility
- [x] Add in-code `SchemaMigration` entry in each driver's `TableQueries.cs` (ALTER TABLEs + indexes)
  - Note: combined into migration 23 (pipelines) rather than a separate migration
- [x] Update `McpFleetTools` and `McpVesselTools` to expose `defaultPipelineId`

### 3.5 Dispatch Pipeline Override

- [x] Add `pipelineId` (string?, optional) parameter to `dispatch` MCP tool
  - When provided, overrides the fleet/vessel default for this dispatch only
- [x] Add `pipeline` (string?, optional) parameter as a convenience alias (resolves by name)

---

## Phase 4: Admiral Dispatch Integration

### 4.1 Pipeline-Aware Dispatch

- [x] When `dispatch` is called:
  1. Resolve pipeline: explicit param > vessel default > fleet default > `WorkerOnly`
  2. For a single-stage pipeline (e.g. `WorkerOnly`), behave exactly as today
  3. For multi-stage pipelines, create a voyage containing one mission per stage
  4. First stage mission is created immediately; subsequent stages are created with status `Pending` and a `DependsOnMissionId` field

### 4.2 Mission Dependency Chain

**New columns on `missions` table:**

```sql
ALTER TABLE missions ADD COLUMN depends_on_mission_id TEXT;
```

**Indexes:**

```sql
CREATE INDEX idx_missions_depends_on ON missions(depends_on_mission_id);
```

**Implementation checklist:**

- [x] Add `DependsOnMissionId` (string?, nullable) to `Mission` model
  - When set, this mission cannot be assigned until the dependency mission reaches a terminal success state
- [x] Add in-code `SchemaMigration` entry in each driver's `TableQueries.cs` (ALTER TABLE + index)
  - Note: combined into migration 22 (mission persona) rather than a separate migration
- [x] Admiral health check / assignment loop: skip missions whose dependency is not yet satisfied
  - Dependency check in `TryAssignAsync` -- skips if dependency not Complete/WorkProduced

Current (v1.3.0): `DependsOnMissionId` still orders the stages of one pipeline. A separate `ParentMissionId` links
logical missions into a tree (stored `Depth`, at most `Concurrency.MaxHierarchyDepth`, default 4). A child's first
stage waits with `ParentNotFinished` until its parent's terminal stage finishes; the first child continues the
parent's branch and later children fork from it (`BranchStrategy` `New`, `ContinueParent`, `ForkFromParent`), and the
merge queue holds a child until its parent lands. A failed, cancelled or unlanded parent cancels its Pending
descendants with `FailureKind` `ParentFailed`. See [PIPELINES.md](PIPELINES.md) and
[SCHEDULING.md](SCHEDULING.md#capacity).

### 4.3 Stage Handoff

- [x] When a mission completes successfully and another mission depends on it:
  1. `TryHandoffToNextStageAsync` finds dependent missions in the same voyage
  2. Injects prior stage context (persona, title, branch, diff snapshot) into next mission's description
  3. Sets the same branch name so the next stage works on the same branch
  4. Automatically attempts to assign the next stage mission
- [x] Architect stage special handling: parses [ARMADA:MISSION] markers from output, creates Worker missions, clones post-worker stages (Judge, Test Engineer) for each additional worker

### 4.4 Captain Dispatch Routing

- [x] Modify `FindAvailableCaptainAsync` to consider persona requirements:
  1. Mission has a `Persona` field (e.g. `"Architect"`)
  2. Filter available captains by `AllowedPersonas` (null = all allowed)
  3. Sort by `PreferredPersona` match (prefer captains whose preference matches)
  4. Fall back to any eligible captain if no preferred match (Current: a captain outside `AllowedPersonas` is never
     used, and a preferred captain and capability tiers are checked first; see [SCHEDULING.md](SCHEDULING.md))

---

## Phase 5: Built-in Persona Prompt Templates

### 5.1 Worker Persona Template (`persona.worker`)

- [x] Worker persona template embedded in PromptTemplateService and seeded on startup
- [x] This is the default -- missions without an explicit persona use this template
- [x] All placeholders available via template params dictionary in GenerateClaudeMdAsync

### 5.2 Architect Persona Template (`persona.architect`)

- [x] Architect persona template embedded in PromptTemplateService with [ARMADA:MISSION] output format
- [x] ParseArchitectOutput parses markers into structured mission definitions
- [x] TryHandoffToNextStageAsync creates Worker missions from architect output

Current (v1.3.0): the Architect emits an `armada-plan` block with `contractVersion` 4 (the `[ARMADA:MISSION]`
markers, deprecated in 1.5.0, were removed, D-027). Since 1.5.0 the prompt states the v4 contract once, generated by
`StageOutputContract` with a complete JSON example (see [PIPELINES.md](PIPELINES.md)). Each mission may set `parent` (the 1-based index of an
earlier mission), `ownedPaths`, `readsPaths` and `branchStrategy` (`continue` or `fork`, only with a parent). A v4
plan in which two missions that can run in parallel own overlapping paths is rejected and sent back for repair; a v3
plan only gets a warning. A plan that sets the removed `dependsOn` is rejected; it must use `parent`. A slice's `parent` becomes
`ParentMissionId` on the parent slice's first stage, and its owned and read paths are stored on every stage. The
built-in Architect templates receive `{MaxParallelMissionsPerVoyage}`; see
[PERSONAS_GUIDE.md](PERSONAS_GUIDE.md#available-placeholders).

### 5.3 Judge Persona Template (`persona.judge`)

- [x] Judge persona template embedded in PromptTemplateService with PASS/FAIL/NEEDS_REVISION verdicts

### 5.4 Test Engineer Persona Template (`persona.test_engineer`)

- [x] Test Engineer persona template embedded in PromptTemplateService
- [x] Unit-test scope: a line `[ARMADA:UNIT-TESTS] abbreviated` (or `full`) in a persona's prompt template chooses
  which workflow-profile unit-test command the post-stage check runs for that persona's stages
  (`AbbreviatedUnitTestCommand` or `UnitTestCommand`). The same line in a mission description overrides it; with
  neither, the full command runs. The built-in Test Engineer template has no directive, so it runs the full suite.

---

## Phase 6: Dashboard UI

### 6.1 Persona Management Page

- [x] Create `src/Armada.Dashboard/src/pages/Personas.tsx` -- list view with table, filters, sort, pagination, CRUD modals
- [x] Create `src/Armada.Dashboard/src/pages/PersonaDetail.tsx` -- detail view with edit, JSON viewer, delete (built-in guard)
- [x] Add navigation entry (Current: Personas, Pipelines, and Prompts are tabs of the Configuration page)

### 6.2 Prompt Template Management Page

- [x] Create `src/Armada.Dashboard/src/pages/PromptTemplates.tsx` -- list view with category filter dropdown, content length, reset to default
- [x] Create `src/Armada.Dashboard/src/pages/PromptTemplateDetail.tsx` -- two-column editor:
  - Left: full-height monospace textarea editor with save/reset buttons, unsaved indicator
  - Right: parameter reference panel grouped by context (Mission, Vessel, Captain, Pipeline, System) with click-to-insert
  - Built-in badge, ActionMenu with View JSON and Reset to Default
  - Detail grid with ID, Active, Created, Last Updated
- [x] Add navigation entry (Current: Personas, Pipelines, and Prompts are tabs of the Configuration page)

### 6.3 Pipeline Management Page

- [x] Create `src/Armada.Dashboard/src/pages/Pipelines.tsx` -- list view with stages display (arrow-joined), CRUD, dynamic stage editor
- [x] Create `src/Armada.Dashboard/src/pages/PipelineDetail.tsx` -- detail view with stages table, edit modal with dynamic stage list
- [x] Add navigation entry (Current: Personas, Pipelines, and Prompts are tabs of the Configuration page)

### 6.4 Vessel/Fleet Detail Updates

- [x] Add `DefaultPipelineId` field to `VesselDetail.tsx` (display + edit form)
- [x] Add `DefaultPipelineId` field to `FleetDetail.tsx` (display + edit form)

### 6.5 Captain Detail Updates

- [x] Add `AllowedPersonas` and `PreferredPersona` to `CaptainDetail.tsx` (display + edit form)

### 6.6 Mission Detail Updates

- [x] Show `Persona` field on MissionDetail.tsx (defaults to "Worker" when null)
- [x] Show `DependsOnMissionId` link on MissionDetail.tsx (conditional, links to dependency)

### 6.7 Dashboard Build

- [x] Rebuild dashboard dist assets after all UI changes

---

## Phase 7: MCP and REST API

### 7.1 Prompt Template MCP Tools

- [x] `list_prompt_templates` -- list templates (Current)
- [x] `create_prompt_template` -- create a template (Current)
- [x] `get_prompt_template` -- get a template by name
- [x] `update_prompt_template` -- update template content
- [x] `reset_prompt_template` -- reset to embedded default
- [x] Register in `McpToolRegistrar.cs` or create `McpPromptTemplateTools.cs`

### 7.2 Persona MCP Tools

- [x] `create_persona` -- create a custom persona
- [x] `get_persona` -- get persona by ID or name
- [x] `update_persona` -- update persona properties
- [x] `delete_persona` -- delete a custom persona (block deletion of built-in)
- [x] Register in `McpToolRegistrar.cs` or create `McpPersonaTools.cs`

### 7.3 Pipeline MCP Tools

- [x] `create_pipeline` -- create a custom pipeline
- [x] `get_pipeline` -- get pipeline by ID or name
- [x] `update_pipeline` -- update pipeline stages
- [x] `delete_pipeline` -- delete a custom pipeline (block deletion of built-in)
- [x] Register in `McpToolRegistrar.cs` or create `McpPipelineTools.cs`

### 7.4 Enumerate Support

- [x] Add `personas`, `prompt_templates`, and `pipelines` as entity types in `enumerate`

### 7.5 REST API Routes

- [x] Create `src/Armada.Server/Routes/PromptTemplateRoutes.cs` -- 6 endpoints (list, enumerate, create, get by name, update, reset)
- [x] Create `src/Armada.Server/Routes/PersonaRoutes.cs` -- 6 endpoints (list, enumerate, get, create, update, delete)
- [x] Create `src/Armada.Server/Routes/PipelineRoutes.cs` -- 6 endpoints (list, enumerate, get, create, update, delete)

### 7.6 WebSocket Commands

- [x] Add `get_persona`, `update_persona`, `create_persona`, `delete_persona`
- [x] Add `get_prompt_template`, `update_prompt_template`
- [x] Add `get_pipeline`, `update_pipeline`, `create_pipeline`, `delete_pipeline`

### 7.7 Updated Existing Tools

- [x] `dispatch` -- add `pipelineId` parameter and the `pipeline` name alias
- [x] `create_captain` / `update_captain` -- add `allowedPersonas`, `preferredPersona`
- [x] `update_vessel` -- add `defaultPipelineId`
- [x] `update_fleet` -- add `defaultPipelineId`

---

## Phase 8: Tests

### 8.1 Unit Tests

Current: the tests live as suites in `src/Test.Shared/Suites/Services` (`PromptTemplateServiceSuite`,
`PersonaPipelineDbSuite`, `PipelineDispatchSuite`, `MissionPromptSuite`, `PersonaSeedServiceSuite`) and run through
`src/Test.Automated`, `src/Test.Xunit`, and `src/Test.Nunit`; the file names below are the originally planned ones.

- [x] `PromptTemplateServiceTests.cs` -- 7 tests: seed, resolve DB/embedded, render, reset, list, list by category
- [x] `PersonaPipelineDbTests.cs` -- 9 tests: persona CRUD, pipeline CRUD with stages, cascade delete
- [x] `PipelineDispatchTests.cs` -- 5 tests: single/multi-stage dispatch, dependency blocking, persona routing, AllowedPersonas filtering
- [x] Update `MissionPromptTests.cs` -- 4 new tests: template-resolved rules, persona prompt, model context, placeholder substitution

### 8.2 Automated Tests

- [ ] Template round-trip: create, read, update, delete via MCP tools (future -- automated/integration tests)
- [ ] Persona round-trip: create, read, update, delete via MCP tools (future -- automated/integration tests)
- [ ] Pipeline round-trip: create, read, update, delete via MCP tools (future -- automated/integration tests)
- [ ] Dispatch with pipeline: verify missions created with correct personas and dependencies (future -- automated/integration tests)

---

## Phase 9: Documentation

### 9.1 MCP_API.md

- [x] Add sections for all new MCP tools (prompt templates, personas, pipelines)
- [x] Update `dispatch` documentation with pipeline parameters
- [x] Update `create_captain` / `update_captain` with new fields

### 9.2 REST_API.md

- [x] Add sections for prompt template, persona, and pipeline REST endpoints

### 9.3 README.md

- [x] Add Personas section explaining the concept and built-in personas
- [x] Add Pipeline section explaining how to configure dispatch workflows
- [x] Update architecture section to mention prompt template system

### 9.4 New Documentation

- [x] Create `docs/PERSONAS_GUIDE.md` (user-facing guide, plan remains as PERSONAS.md)
  - What personas are and how they work
  - Built-in personas and their behavior
  - Creating custom personas
  - Pipeline configuration
  - Prompt template customization

---

## Appendix A: Migration Summary

All schema changes made for this feature, as shipped. Each is an in-code `SchemaMigration` entry in each of the four
driver `TableQueries.cs` files (SQLite, MySQL, PostgreSQL, SQL Server), applied automatically at startup, and is part
of the initial schema DDL for fresh installs. No standalone migration scripts exist for them. Later migrations added
more columns (for example `default_captain_id` and `requested_captain_id` in migration 55, see
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md)).

| Migration # | Name | Tables/Columns Affected | Indexes Created |
|------------|------|------------------------|----------------|
| 19 | Add prompt_templates table | New table: `prompt_templates` (id, tenant_id, name, description, category, content, is_built_in, active, created_utc, last_update_utc) | `idx_prompt_templates_tenant_name` (UNIQUE), `idx_prompt_templates_category`, `idx_prompt_templates_active` |
| 20 | Add personas table | New table: `personas` (id, tenant_id, name, description, prompt_template_name, is_built_in, active, created_utc, last_update_utc) | `idx_personas_tenant_name` (UNIQUE), `idx_personas_active`, `idx_personas_prompt_template` |
| 21 | Add captain persona fields | `captains`: +`allowed_personas` (TEXT), +`preferred_persona` (TEXT) | `idx_captains_preferred_persona` |
| 22 | Add mission persona and dependency fields | `missions`: +`persona` (TEXT), +`depends_on_mission_id` (TEXT) | `idx_missions_persona`, `idx_missions_depends_on` |
| 23 | Add pipelines and pipeline_stages tables | New table: `pipelines` (id, tenant_id, name, description, is_built_in, active, created_utc, last_update_utc). New table: `pipeline_stages` (id, pipeline_id, stage_order, persona_name, is_optional, description). `fleets` and `vessels`: +`default_pipeline_id` (TEXT) | `idx_pipelines_tenant_name` (UNIQUE), `idx_pipelines_active`, `idx_pipeline_stages_pipeline`, `idx_pipeline_stages_order` (UNIQUE), `idx_pipeline_stages_persona`, `idx_fleets_default_pipeline`, `idx_vessels_default_pipeline` |

**Total: 5 migrations, 4 new tables, 7 new columns on existing tables, 16 new indexes**

**Driver-specific type mappings for `content`/large text columns:**

| Driver | Type |
|--------|------|
| SQLite | `TEXT` |
| MySQL | `LONGTEXT` |
| PostgreSQL | `TEXT` |
| SQL Server | `NVARCHAR(MAX)` |

---

## Appendix B: Hardcoded Prompts Inventory

All prompts that are or were hardcoded in C#. Status column indicates current state.

| # | Template Name | Category | Description | Status |
|---|--------------|----------|-------------|--------|
| 1 | `mission.captain_instructions_wrapper` | structure | Wrapper: `## Captain Instructions\n{CaptainInstructions}` | **DONE** -- template-resolved |
| 2 | `mission.project_context_wrapper` | structure | Wrapper: `## Project Context\n{ProjectContext}` | **DONE** -- template-resolved |
| 3 | `mission.code_style_wrapper` | structure | Wrapper: `## Code Style\n{StyleGuide}` | **DONE** -- template-resolved |
| 4 | `mission.model_context_wrapper` | structure | Wrapper: `## Model Context\n` + preamble + `{ModelContext}` | **DONE** -- template-resolved |
| 5 | `mission.metadata` | structure | Mission title, ID, voyage, description, repo info layout | **DONE** -- template-resolved |
| 6 | `mission.existing_instructions_wrapper` | structure | Wrapper: `## Existing Project Instructions\n{ExistingClaudeMd}` | **DONE** -- template-resolved |
| 7 | `mission.rules` | mission | Worktree rules, commit rules, ASCII-only | **DONE** -- template-resolved |
| 8 | `mission.context_conservation` | mission | Context window management rules | **DONE** -- template-resolved |
| 9 | `mission.merge_conflict_avoidance` | mission | Multi-captain conflict prevention | **DONE** -- template-resolved |
| 10 | `mission.progress_signals` | mission | ARMADA signal format documentation | **DONE** -- template-resolved |
| 11 | `mission.model_context_updates` | mission | Instructions for updating vessel model context | **DONE** -- template-resolved |
| 12 | `agent.launch_prompt` | agent | Short CLI prompt: `Mission: {MissionTitle}\n\n{MissionDescription}` | **DONE** -- template-resolved |
| 13 | `commit.instructions_preamble` | commit | "IMPORTANT: Every git commit MUST include a full manifest and description of what changed..." | **DONE** -- resolved at runtime via ResolveAsync (operator edits apply); always sent, trailers split into `commit.trailers_preamble` |
| 14 | `landing.pr_body` | landing | PR body: `## Mission\n**{MissionTitle}**\n\n{MissionDescription}` | **DONE** -- template-resolved |
| 15 | (setting) | commit | Commit trailer template | Not a prompt template: `MessageTemplates.CommitMessageTemplate` in settings, see [MESSAGE_TEMPLATES.md](MESSAGE_TEMPLATES.md) |
| 16 | (setting) | commit | PR description metadata | Not a prompt template: `MessageTemplates.PrDescriptionTemplate` |
| 17 | (setting) | commit | Merge commit message | Not a prompt template: `MessageTemplates.MergeCommitTemplate` |
| 18 | `persona.worker` | persona | Default worker persona preamble | **DONE** -- template-resolved |
| 19 | `persona.architect` | persona | Architect planning instructions | **DONE** -- template-resolved |
| 20 | `persona.judge` | persona | Judge review instructions | **DONE** -- template-resolved |
| 21 | `persona.test_engineer` | persona | Test engineer instructions | **DONE** -- template-resolved |
| 22 | `persona.product_manager` | persona | Product manager instructions | **DONE** -- template-resolved |
| 23 | `persona.usability_engineer` | persona | Usability engineer instructions | **DONE** -- template-resolved |
| 24 | `persona.linter` | persona | Linter instructions | **DONE** -- template-resolved |
| 25 | `persona.recorder` | persona | Recorder (memory distillation) instructions | **DONE** -- template-resolved |
| 26 | `commit.trailers_preamble` | commit | Introduces the Armada commit trailers (only when commit metadata is enabled) | **DONE** -- template-resolved |
| 27 | `mission.playbooks_wrapper` | structure | Wrapper for selected playbooks (`{SelectedPlaybooksMarkdown}`) | **DONE** -- template-resolved |
| 28 | `ask.system` | ask | Ask Armada system prompt | **DONE** -- template-resolved |
| 29 | `vessel.build_context` | vessel | Vessel "Build Context" action prompt | **DONE** -- template-resolved |
| 30 | `import.fleet_categorization` | import | Fleet recommendations for bulk-imported repositories | **DONE** -- template-resolved |

---

## Appendix C: Template Placeholder Reference

Placeholders available when mission prompt templates (the `mission.*`, `persona.*`, and structure templates) are
rendered. Rendering is plain text substitution of `{Name}`; a placeholder that is not in this list is left in the
output unchanged. Source: `MissionPromptBuilder.BuildTemplateParams` and `MissionService.GenerateClaudeMdAsync`.

### Mission Context
| Placeholder | Source | Description |
|-------------|--------|-------------|
| `{MissionId}` | `mission.Id` | Mission identifier |
| `{MissionTitle}` | `mission.Title` | Mission title |
| `{MissionDescription}` | `mission.Description` | Full mission description ("No additional description provided." when empty) |
| `{MissionPersona}` | `mission.Persona` | Persona assigned to this mission (`Worker` when unset) |
| `{VoyageId}` | `mission.VoyageId` | Parent voyage identifier |
| `{BranchName}` | dock or mission branch | Git branch for this mission |
| `{PersonaPrompt}` | rendered persona template (`persona.PromptTemplateName`, else `persona.*`) | Resolved persona prompt (used by `mission.metadata`) |
| `{Diff}` | prior stage `DiffSnapshot` | Diff of the prior pipeline stage (the mission this one depends on), capped at 20000 characters; a "not available" note without one |
| `{PreviousStageOutput}` | prior stage `AgentOutput` | Agent output of the prior pipeline stage, capped at 8000 characters; a "not available" note without one |
| `{SelectedPlaybooksMarkdown}` | selected playbooks | Rendered playbook content (used by `mission.playbooks_wrapper`) |

### Vessel Context
| Placeholder | Source | Description |
|-------------|--------|-------------|
| `{VesselId}` | `vessel.Id` | Vessel identifier |
| `{VesselName}` | `vessel.Name` | Vessel display name |
| `{DefaultBranch}` | `vessel.DefaultBranch` | Default branch (e.g. main) |
| `{ProjectContext}` | `vessel.ProjectContext` | User-supplied project description |
| `{StyleGuide}` | `vessel.StyleGuide` | User-supplied style guide |
| `{ModelContext}` | `vessel.ModelContext` | Agent-accumulated context (empty unless model context is enabled) |
| `{FleetId}` | `vessel.FleetId` | Parent fleet identifier |

### Captain Context
| Placeholder | Source | Description |
|-------------|--------|-------------|
| `{CaptainId}` | `captain.Id` | Captain identifier |
| `{CaptainName}` | `captain.Name` | Captain display name |
| `{CaptainInstructions}` | `captain.SystemInstructions` | User-supplied captain instructions |

### System
| Placeholder | Source | Description |
|-------------|--------|-------------|
| `{Timestamp}` | `DateTime.UtcNow` | Current UTC timestamp (ISO 8601) |
| `{ExistingClaudeMd}` | file read | Contents of the repository's existing CLAUDE.md (used by `mission.existing_instructions_wrapper`) |

The original plan also listed `{VoyageTitle}`, `{DockId}`, `{WorktreePath}`, `{PipelineName}`, `{StageNumber}`,
`{TotalStages}`, and `{PreviousStageDiff}`. None of these is filled for prompt templates (`{Diff}` covers the
prior-stage diff).
`{VoyageTitle}` and `{DockId}` exist only for the commit and PR message templates (see
[MESSAGE_TEMPLATES.md](MESSAGE_TEMPLATES.md)). Prior-stage context also reaches the next stage through the mission
description, which the stage handoff rewrites (with the full, uncapped diff).
