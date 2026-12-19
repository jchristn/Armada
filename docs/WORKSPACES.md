# Workspaces

A mission works somewhere: in a git worktree, in a plain directory, or nowhere. Its `WorkspaceKind` says which. This page
covers the three kinds, what a scratch workspace starts with, how long it is kept, who may look into it, and what changes
on a hosted Admiral.

## The three kinds

| Kind | Where the mission works | Needs a vessel | Lands |
|---|---|---|---|
| `Dock` (default) | A worktree of the vessel's repository | Yes | As the vessel's landing mode says |
| `Scratch` | A directory Armada makes for it, with no repository | No | Never |
| `None` | Nowhere it keeps: an empty directory that is removed when the mission ends | No | Never |

Use `Scratch` for work that reads and writes files but changes no code: a report from a table, a comparison of documents, a
drawing. Use `None` for a question whose answer is text.

A mission that names neither a vessel nor a kind gets one from its employee's [duty](DUTIES.md): `Scratch` for Research,
`None` for Triage. A Triage mission never works in a dock.

```bash
armada go "Summarize the quarter from the attached table" --workspace scratch
armada go "Which of these two names is clearer, and why?" --workspace none
```

Over REST, `POST /api/v1/missions` takes the kind, and for `Scratch` what the directory starts with:

```json
{
  "Title": "Summarize the quarter",
  "Description": "Write summary.md from sales.csv",
  "WorkspaceKind": "Scratch",
  "Workspace": { "SeedArtifactIds": ["atf_abc123"] }
}
```

The MCP tool `create_mission` takes the same fields as `workspaceKind` and `workspace`. The missions of a voyage may name a
kind too, but a voyage itself still belongs to a vessel.

A Scratch or None mission is admitted, given a captain, timed, retried and reported like any other. It has no dock, no
branch and no commit, its instructions say nothing about git, and it ends `Complete` when its work is accepted. Nothing
about it waits to land, and an empty diff is not held against it. The checks of a pipeline stage that need a repository do
not run for it. A scorecard can be filtered by kind (`workspaceKind`), because the two kinds of work are not comparable.

An employee's authority to dispatch can name the kinds it covers. An item that names only `Dock` does not let the employee
start Scratch work.

## What a scratch workspace starts with

| Field of `Workspace` | Effect |
|---|---|
| `Template` | Copies the folder of that name under `{data directory}/scratch-templates`. A name only: a path is refused |
| `SeedArtifactIds` | Copies these [artifacts](ARTIFACTS.md) in, each under its own file name |
| `Persistent` | Gives the mission the employee's own workspace, which is kept between its missions. Needs an employee |

Without any of them the directory is empty. A later stage that depends on an earlier one, and is also `Scratch`, continues in
the same directory. Files meant for anyone else are better stored as artifacts, because the directory goes away.

An employee has one persistent workspace. Two of its missions that run at the same time share it, so let one follow the
other when both write the same files.

On a Harbor, a template is not copied, and seed artifacts are named in the instructions for the agent to fetch rather than
copied. The workspace's `Note` says so.

## How long it is kept

| Kind of scratch workspace | Removed |
|---|---|
| `Ephemeral` (a None mission's) | When the mission ends |
| `Mission` | `scratch.retentionDays` (default 7) after its lineage closes |
| `Persistent` | Only when somebody cleans it |

`scratch.maxBytes` (default 1 GiB) is the size one workspace should stay under. It is measured when a mission ends: the
Admiral logs a warning over it, and `armada doctor` warns under **Scratch Storage** from 80 percent of a limit. A workspace
over its size takes no further mission: the next one is refused with `StorageLimitExceeded` until files are removed or the
workspace is cleaned.

```bash
armada scratch list
armada scratch show swk_abc123
armada scratch clean swk_abc123
```

Cleaning removes the directory at once. Only the person the workspace belongs to, or an administrator, may do it, and not
while its mission runs. Armada deletes only folders under its own scratch folder.

## Where it is, and who sees it

On a self-hosted Admiral the directory is `{data directory}/scratch/{id}`, or under the Harbor's docks folder when the
captain runs on a Harbor. Armada picks the path; no mission or agent does. The Harbor app shows the workspace of each running
job and opens its folder.

Anyone in the tenant can browse the files read-only, through `GET /api/v1/workspace/scratch/{id}/tree`, `file` and `search`.
The owner or an administrator can also save a file there.

The same word names two things. The Workspace page of the dashboard shows a vessel's checkout, under
`/api/v1/workspace/vessels`. A scratch workspace belongs to a mission and has no vessel. The same page lists scratch
workspaces below the vessels and opens one in the same file browser.

## On a hosted Admiral

The hosting operator's machine runs nobody's files, so a Scratch or None mission waits until one of the tenant's Harbors is
connected and can hold scratch workspaces. A Harbor that is too old to do so is named in the wait reason. The Harbor reports
how much space each workspace uses, and the tenant's plan may cap the total (`MaxScratchStorageBytes`): past it no new
workspace is made, with the code `StorageLimitExceeded`.

The Admiral also follows no link that a tenant's agent wrote. The output check `LinksResolve` ([DUTIES.md](DUTIES.md)) runs on
one of the tenant's Harbors, and fails with "the links could not be checked" when none is connected.
