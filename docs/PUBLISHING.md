# Publishing

How a release leaves Armada, and what follows it. Publishing is off until a person gives an employee the `Publish`
authority and approves a version. Every act below is recorded, and no record holds a secret value.

## Who publishes: the agent or a workflow

Each vessel says who publishes its releases, with `ReleasePublisher`:

| Value | What happens |
|---|---|
| `Agent` (the default) | A Release employee builds and pushes, with a key from the vault |
| `WorkflowDispatch` | Armada starts the workflow in `ReleaseWorkflow` (a file name such as `release.yml`) on the default branch |
| `WorkflowOnTag` | Armada pushes the release's tag, and the workflow that listens for it publishes |

`TagPattern` in the vessel's release settings names its release tags, with `{version}` in the place of the version (`v{version}` by
default). The protection of the tags is read for that pattern with `*` in its place.

`POST /api/v1/releases/{id}/workflow` and the `start_release_workflow` tool start the workflow. Armada starts it only when:

- A person approved this release, for this vessel, at this version, and the approval names a commit.
- `WorkflowDispatch`: the head of the default branch is still that commit. A dispatch names a branch, so a branch that moved
  would publish something nobody approved.
- `WorkflowOnTag`: the remote lets nobody move, delete or freely create a tag of the pattern. Pushing the tag is the publish.
- The release was not caused by another repository's release, or a person approved it after that update.

A release has one workflow run. Asking again returns it. When GitHub gives no clear answer, the start is not sent again; Armada
looks for the run for 30 minutes. A run on any other commit counts as failed, and its message says to stop it and to check the
registry. Armada follows the run on its health check, so GitHub does not have to reach the Admiral.

### A key, or trusted publishing

| | A key in the vault | Trusted publishing from a workflow |
|---|---|---|
| What is stored | One key for each registry, replaced before it expires | Nothing. The registry trusts the repository and the workflow file |
| Who can publish | An employee with `Publish` and a grant of the key, on the host that holds it | Whoever can start that workflow: people with write access to the repository, and Armada |
| What it needs | A host with the registry's tools, and the rotation of the key | A registry that supports it, such as NuGet, npm or PyPI, and GitHub Actions |
| What to protect | The key, its grants and its host | The workflow file, the release branch and the release tags |

Choose trusted publishing where the registry offers it and the repository already builds in Actions. Choose a key where the
registry has no such route, or where the build needs a machine of your own.

## Release branches and tags

Armada checks the remote before a vessel counts as ready to publish. `GET /api/v1/vessels/{id}/remote-protection` reads, and never
changes:

- **The branch.** `Protected` when a ruleset asks for a pull request, restricts updates or uses a merge queue, or when branch
  protection asks for reviews or restricts who pushes.
- **The tags.** `Protected` when an active tag ruleset covers every tag of the pattern with Restrict updates and Restrict
  deletions. A ruleset that leaves some tags out is not counted.
- **New tags.** Counted only for `WorkflowOnTag`, with Restrict creations.

`Unknown` means that the token may not read it. It never counts as protected. `Findings` says what to change on GitHub. The
token needs read access to the repository's administration settings to see branch protection.

A vessel with `RequireMergeQueueForReleaseBranches` makes a tag from a release branch only after that branch landed through the
merge queue.

**What remains.** A captain in `Bypass` mode runs any command, so it can push a branch or a tag with the git credentials of its
host, whatever Armada decides. The remote's own protection is the stop for that. Protect both before you give anyone `Publish`.

## Toolchains

Each host is asked for the versions of `dotnet`, `node`, `npm`, `docker`, buildx, `git`, `gh`, `python` and `twine`. The answer is kept
for six hours. `armada toolchain list [--host HOST] [--probe]` shows it, and `armada doctor` lists a tool that a vessel's release
commands name and a host lacks. A release stage is not placed on such a host. A host that has not answered is not left out.

## Dependent updates

`armada deps show <fleet> --scan` reads the manifests in the default branch of every vessel of the fleet (project files,
`package.json`, Python requirements, Dockerfile base images) and shows which vessel uses what another one publishes.

A shipped release opens one **propagation**. Its targets are the vessels that use the release's packages, and the vessels that use
theirs, in dependency order. They run in batches no wider than the fan-out width; a batch waits for the one before it.

- **One root.** Every update is a lineage caused by the release, so the whole propagation counts on the release's root and one
  freeze of that root holds it.
- **An update is not a release.** It changes the dependency and opens the change for review. A dependent ships only when a person
  approved that vessel, at that version, after the update started and for this work. An earlier approval does not count, and a run of an
  update cannot mark a release shipped.
- **It cannot come back.** A release in the chain never updates a repository that was released earlier in the same chain.
- **Left for a person.** Repositories that depend on each other in a circle, and those whose default pipeline would publish, are
  named on the propagation and not updated.

`GET /api/v1/propagations/{id}` shows each target, its state and why it was left. `open_dependent_updates` opens one by hand;
calling it again returns the same propagation.

## Outward posts

`post_outward` writes where outsiders read, on the vessel's GitHub repository: a comment on an issue or a pull request, the notes
of a release whose tag exists, or a reply in a discussion. The `PostOutward` authority names channels:

| Channel | Covers |
|---|---|
| `github:owner/repo` | Everything below |
| `github:owner/repo/issues` | Comments on issues |
| `github:owner/repo/pulls` | Comments on pull requests |
| `github:owner/repo/releases` | Release notes |
| `github:owner/repo/discussions` | Replies in discussions |

- Without an authority that covers the channel, the post becomes a proposal. A post a person approved is recorded under that person, with the
  lineage it came from.
- **After untrusted content.** A run that read text from outside, such as an issue, a web page or a peer's message, asks a person
  first. A conversation keeps that mark. An authority may allow it (`AfterUntrusted`), for named channels and with a rate per hour.
  That lets a stranger's text lead to a post nobody read first, so keep it to a support desk's own channel.
- **Rate.** `RatePerHour` on the authority counts that employee's posts to the channel. `Outward.MaxPostsPerHour` (20) counts
  everyone's.
- **Redaction.** Values the run was handed and anything that looks like a credential are taken out first. When that cannot
  be done, nothing is posted.
- **Footer.** An employee's post ends with a line that says an AI agent wrote it. `Outward.Footer` turns that off.
- **Once.** A post is recorded before it is sent. `Unconfirmed` means that GitHub gave no clear answer: look before posting
  again, because Armada never sends it twice.
- **Release notes** never replace notes that are there, and never create a tag.

## The release's record

`armada release audit <release> [--output FILE]` and `GET /api/v1/releases/{id}/audit` give one record: who approved the version,
which employees built, verified and published it, under which grant, on which host, with which hashes, to which addresses, and
every outward post made for it. `Missing` names what the record cannot say, such as an approval that was never given.
