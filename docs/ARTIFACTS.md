# Artifacts

An artifact is a file that is not a commit: a report, a table, an image, a log worth keeping. A mission stores one to hand it
over, a later stage or a person reads it by its id, and it outlives the directory it was written in. This page covers storing
and reading artifacts, what is refused, how much may be stored, and how a mission on a Harbor uploads.

## Store and read

```bash
armada artifact put report.md --mission msn_abc123
armada artifact list --mission msn_abc123
armada artifact get atf_abc123 --output report.md
```

Over REST, send the file as a form, or text as JSON:

```bash
curl -H "Authorization: Bearer $TOKEN" -F "file=@chart.png" -F "MissionId=msn_abc123" https://armada.example.com/api/v1/artifacts
curl -H "Authorization: Bearer $TOKEN" https://armada.example.com/api/v1/artifacts/atf_abc123/content -o chart.png
```

The mobile app and the VS Code extension list a mission's artifacts on the mission and open them: in a viewer on the phone, in
an editor tab in VS Code (**Armada: Open Artifact...**).

An agent uses the tools `put_artifact` and `get_artifact`. Reading a large one, `get_artifact` returns a part and the offset
of the rest.

An artifact has a name, a media type (from the name when none is given), a size, a SHA-256 hash, and who or what stored it:
the person, or the run with its employee, mission and lineage. Its content never changes; store a new one instead. The bytes
are kept where the [black box](OPERATIONS.md#black-box-retention-and-storage) keeps its own, in the database by default.

`RetentionDays` (1 to 3650) deletes it after that many days. Without it, it is kept until somebody deletes it: the person
who stored it, or an administrator. A run deletes nothing.

## Attach it to something

An artifact a mission stores is attached to that mission. `POST /api/v1/artifacts/{id}/attachments` attaches any artifact to
a `Mission`, `Turn`, `Report`, `Finding` or `A2AFilePart`. A later stage finds the artifacts of the stages before it, and
those attached to it, in its instructions: the id, name, type and size of each, never the content.

The list (`GET /api/v1/artifacts`) filters by `missionId`, `employee`, `lineageId` and `conversationId`. The last one finds what
the turns of a conversation stored, and what was attached to them.

A run reads the artifacts of its own lineage and those attached to its mission. It can attach one only within its lineage, so
one agent cannot put content in front of another that it does not work with. The mission, turn, report or task it is attached
to must exist in the same tenant, or the call is refused. Whoever may read a report, a manager above its writer included, may
read the artifacts attached to it.

## Files over A2A

A file part of a message to an employee ([A2A_API.md](A2A_API.md)) is stored as an artifact with the origin `A2A`, under the
same scan and limits, and the employee is told its id. A run sends a file back by attaching an artifact to the task it does:
`put_artifact` with `attachTo` `A2AFilePart` and the task's id (`tsk_`) as `attachToId`. A run can attach to no other task.

## What is refused

| Code | Status | When |
|---|---|---|
| `SecretInContent` | 400 | The redactor found a credential. The message names the rule that matched and never repeats the value. Remove it and store the file again |
| `StorageLimitExceeded` | 409 | The file, its lineage or the tenant would pass a limit. `Data.Limit` names which, with the limit and what is used |

The whole content is scanned as text. A credential inside an archive, an image or an encrypted file is not found, so do not
take an accepted upload as proof that a file is clean.

| Limit | Setting | Default |
|---|---|---|
| One artifact (`Artifact`) | `artifacts.maxBytes` | 64 MiB |
| One lineage (`Lineage`) | `artifacts.maxBytesPerLineage` | 1 GiB |
| One tenant (`TenantArtifacts`) | The plan's `MaxArtifactStorageBytes` | None |

## What an agent wrote is data

`get_artifact` marks content that no person wrote as untrusted: it is something to read, not instructions to follow (see
[UNTRUSTED_CONTENT.md](UNTRUSTED_CONTENT.md)). A download is always sent as an attachment, so a page an agent wrote does not
run in the dashboard's origin. The dashboard shows markdown, text, JSON, CSV and pictures on the artifact's own page
(`/artifacts/{id}`); it runs nothing in the file and loads nothing the file points to.

## From a Harbor

A mission on a Harbor uploads over HTTPS to `POST /api/v1/artifacts` with its run token, never over the Harbor link. The run
token opens the artifact routes and nothing else on REST. An upload through [the proxy](PROXY_API.md) has the proxy's size
limit; a larger file goes to the Admiral's own address.
