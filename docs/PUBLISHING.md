# Publishing

How a release leaves Armada, and what follows it. Publishing is off until a person gives an employee the `Publish`
authority and approves a version. Every act below is recorded, and no record holds a secret value.

## The first release of a repository

What a new vessel needs before its first release, in order. The example publishes the NuGet package `My.Library` of the vessel
`my-library`. The other kinds differ only in the registry, see [REGISTRIES.md](REGISTRIES.md#kinds).

1. **How it is packed.** In the dashboard, under Configuration, Workflow Profiles, add a profile for the vessel and fill in the build, the test and the package command
   (`dotnet pack -c Release -o artifacts`). The release runs these at the approved commit.
2. **Where the version stands.** Armada finds `<Version>` in project files, the version of `package.json` and other common places. On the
   vessel's page, under **Release settings**, add the rest: a file, and a pattern whose first group is the version.
   A first release is proposed with the version that the files say.
3. **The key and the registry.** Both ask for your password again.

   ```bash
   armada secret add nuget-key --kind RegistryKey --expires 30d
   armada registry add nuget --kind NuGet --url https://api.nuget.org/v3/index.json --secret nuget-key --vessel my-library --package My.Library --artifact '*.nupkg' --key-reach "push My.* only"
   ```

4. **Who publishes.** An employee with the `Release` duty that may publish there, and that may use the key. Every tenant has one, the
   Release Engineer; your own (`armada employee hire "Publisher" --duty Release`) goes first when you have exactly one. Brokered means
   that Armada pushes and the employee never has the key.

   ```bash
   armada authority grant "Release Engineer" Publish --scope Registry=nuget --scope Vessel=my-library
   armada secret grant nuget-key --employee "Release Engineer" --vessel my-library --registry nuget --brokered --key-reach "push My.* only"
   ```

5. **Look before you start.** This changes nothing. It prints the version, the packages, every command, who publishes and verifies, the
   repositories that follow, and what is still missing.

   ```bash
   armada release start my-library --dry-run
   ```

Then start it, as [below](#the-release-pipeline). To try all of this without a public registry, see
[Rehearse with a local registry](#rehearse-with-a-local-registry).

## Who publishes: the agent or a workflow

Each vessel says who publishes its releases, with `ReleasePublisher`:

| Value | What happens |
|---|---|
| `Agent` (the default) | A Release employee builds and pushes, with a key from the vault |
| `WorkflowDispatch` | Armada starts the workflow in `ReleaseWorkflow` (a file name such as `release.yml`) on the default branch |
| `WorkflowOnTag` | Armada pushes the release's tag, and the workflow that listens for it publishes |

A release of a vessel that a workflow publishes starts as any other, and Armada skips its own build and push. A vessel
with either workflow value that names no `ReleaseWorkflow` is refused when the release starts.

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

Where GitHub can reach it, a [GitHub trigger](TRIGGERS.md) that takes `workflow_run` events of the repository makes Armada look at
once. Only the repository and the run number are taken from the delivery. The state, the commit and the conclusion are read from
GitHub, so a delivery cannot mark a release as published. The trigger also starts its own target, as every trigger does.

### A key, or trusted publishing

| | A key in the vault | Trusted publishing from a workflow |
|---|---|---|
| What is stored | One key for each registry, replaced before it expires | Nothing. The registry trusts the repository and the workflow file |
| Who can publish | An employee with `Publish` and a grant of the key, on the host that holds it | Whoever can start that workflow: people with write access to the repository, and Armada |
| What it needs | A host with the registry's tools, and the rotation of the key | A registry that supports it, such as NuGet, npm or PyPI, and GitHub Actions |
| What to protect | The key, its grants and its host | The workflow file, the release branch and the release tags |

Choose trusted publishing where the registry offers it and the repository already builds in Actions. Choose a key where the
registry has no such route, or where the build needs a machine of your own.

## Registries and keys

A registry says where packages go, and which secret of the vault opens it. [REGISTRIES.md](REGISTRIES.md) has the kinds, a NuGet
and a container example, and what happens when a key expires.

## The release pipeline

A person starts a release. No employee, standing order or other repository's release can.

```bash
armada release start my-library --dry-run      # what would happen: version, packages, commands, what is missing
armada release start my-library
armada release approve rel_... --version 1.5.0 # or without --version for the proposed number
armada release status rel_...
armada release retry rel_...                   # start the stage that stopped again
armada release cancel rel_...                  # end it; what was published stays
```

| Stage | What happens |
|---|---|
| Prepare | An employee with the `Release` duty reads the diff, proposes the version and writes the notes |
| ApproveVersion | A person approves the number, in Needs You. No authority stands in for that. The approval is for this commit: when more lands, it goes stale and a new one is asked |
| BuildAndTest | Armada writes the version into the version locations, builds, tests and packs at the approved commit |
| Verify | An employee who did not build it, with the `Judge` duty, checks the result. The one that the stage names, else one of the publisher's organization, else a shared one, else the built-in Code Reviewer |
| Publish | One small stage for each registry, below |
| Confirm | Armada asks each registry until it serves the version with the right digest, then installs it into an empty directory and runs the `SmokeCommand` |
| TagAndNotes | The tag is pushed and the release records are completed. For GitHub Releases and tag-driven workflows the tag is pushed first |
| Propagate | Repositories that use the package get an update, see [Dependent updates](#dependent-updates) |

Prepare, Verify and Publish are the stages of the built-in pipeline `Release`. Edit it like any pipeline to set, for every release, who
verifies or publishes, a captain target or time limits. An employee that does not hold the stage's duty is passed over, and the one that
publishes never verifies. A dispatch with this pipeline is refused. Whoever verifies is given the release notes, and a list of what is in
each built file with sizes and SHA-256, so that it can compare them with the commit.

**When Verify does not pass.** A release runs in no voyage, so a Judge that blocks it starts no rework round.

- A Judge that fails the release (`FAIL` or `NEEDS_REVISION`) stops it, and nothing is published. If the finding is wrong, retry the
  release: it builds and verifies again. If it is right, cancel the release, fix what the finding names (a version location, the
  changelog, or what the release notes rest on), land the fix and start a new release.
- A Judge that reports a conflict in what it was asked (`SPEC_CONFLICT`) sends Verify to a review in Needs You. Approve it if the
  finding is wrong: Verify ends as passed, the review finishes without landing anything (a Judge changes no file), and the release
  goes on to Publish, or ends there for a dry run. Deny it if the finding is right: the release stops and nothing is published.

`GET` and `PUT /api/v1/vessels/{id}/release-settings` hold the tag pattern, the smoke command and the **version locations**: a file and a
pattern for each place that names the version. Armada finds the common ones itself. A change to one of them outside a release is
refused, unless a person approved that version for the objective.

A **dry run of a pipeline** (`DryRun` on the start request) also builds, verifies and runs the registry tool's own dry run, then stops. It
claims no version, pushes nothing and makes no tag. It names each registry that has no dry run.

### The Publish stage

It starts only when all of these hold, and they are checked again right before the push: the employee has `Publish` for this registry and
vessel; a person approved the version; somebody else verified this commit; the files are the ones that were verified; a secret
grant covers the registry; the release holds the publish intent; the key is there and has not expired. A refusal has the code
`ReleaseBlocked`, and its `Condition` names the first one that does not hold, for example `ApprovedVersion` or `RegistryGrant`.

The stage has no source tree. Its directory holds the verified files and one script for each push, with a home directory of
its own. The key is in no file, and no other secret the employee holds is handed over. The stage also
loses every variable of the host that looks like a credential, except those its own harness signs in with. A request to run anything else is refused, also one that only reads, and so is a script or a package that changed; the
brief is therefore in the prompt. npm gets a prerelease with `--tag next`, so that `latest` stays,
and a GitHub release of a prerelease version is marked as a prerelease. With
`--brokered true`, or a brokered grant, the agent never has the key: it calls `publish_package`, and Armada pushes. Choose that
where you can.

**What remains.** An agent that holds a key can use it in another way than its script does. A captain that runs outside the CLI
permission prompt is not stopped by it, so a Publish stage runs only on a captain that can be made to ask for everything: Claude Code, Pi, or
an API endpoint. For Claude Code the host's and the repository's own settings, hooks and allow rules are not read in that stage. The reach of the key and the registry's own rules are the last line, so prefer brokered registries.

### Once, and what happens after a crash

A version can be pushed once and never taken back, so Armada never pushes to find out. Before a push it writes a
**publish intent** for the registry, package and version; only one release can hold it. After a push that stopped, for any reason, the
registry is asked:

| The registry says | Armada does |
|---|---|
| The version is there with the same digest | Counts it as published |
| It is there with another digest | Stops. A person decides |
| It was there and was deleted | Marks the version as used up. The release ends and needs another number |
| Part of it is there | Pushes what is missing |
| Nothing is there | Waits `Publishing.SettleMinutes` from the start of the push, asks again, and then pushes again |
| No clear answer | Pushes nothing and asks later |

A release stage that stopped is never simply started again ([RECOVERY.md](RECOVERY.md)). `armada release status` shows each intent.
`POST /api/v1/publish-intents/{id}/abandon` frees a version that nothing was pushed for, for example after a cancelled release.

A registry that shows a push later than `SettleMinutes` can be asked to take it a second time. The registry then refuses it, and
nothing is published twice. Raise the setting for a registry that is slow to show what it took.

### A push that nobody can confirm

When the Harbor of a release is gone, or the registry gives no answer, Armada cannot know whether a push arrived. Once the registry
had `Publishing.SettleMinutes`, Needs You and the page of the release ask whether the push is lost. Somebody who may approve the
release answers from an elevated session with a reason, also with `armada release approve rel_... --comment "That computer is gone."`.

Armada asks the registry once more first. If it holds what was built, the release goes on. Otherwise the release ends as failed,
the act is recorded, and the version counts as possibly published: no release pushes it again. Cancel the release to release
another version, or retry it to ask the registry once more. When the Harbor comes back, Armada pushes nothing. It confirms the
version if the registry holds it, and frees it if the Harbor and the registry say that it never arrived.

### Withdrawal

`armada release withdraw rel_... --reason "..."` asks for a withdrawal. A person approves it, and then Armada unlists, deprecates or
deletes, whatever the registry offers. The number stays used, and whoever downloaded the package keeps it.

### A release on a Harbor

A release runs on one computer: the Admiral's own, or a Harbor. The key decides. When a Harbor holds the keys of the registries
([VAULT.md](VAULT.md#where-a-value-lives)), that Harbor prepares, builds, tests, verifies, publishes and tags. The preview names it. Without such a key a
release runs on the Admiral, except on a hosted Admiral and with `RequireHarborForLaunch`: there it runs on a connected Harbor of
the tenant that has the repository, a publishing host first.

- The Harbor uses its checkout of the repository only to fetch. It builds in a directory of its own, and your branch and files stay as they are.
- The key never leaves the Harbor. The Admiral sends a reference to the secret, and the Harbor takes the value out of everything it answers.
- The Publish stage has every protection it has on the Admiral. The captain must be a Claude Code or Pi captain whose Harbor can send its permission
  prompts to Armada.
- For a registry with `--brokered true` the Harbor pushes, and no agent has the key. The grant of a key that a Harbor holds is always `EnvironmentVariable` or `File`,
  also for such a registry. Armada then gives it to no captain.

Armada refuses the preview or the start, and says why, when:

- keys of the release live on two Harbors, or on a Harbor and the Admiral,
- the Harbor is away, disabled, shared by all tenants, of another tenant, or too old (`release-publish-v1`, see [HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md)),
- the Admiral is hosted and holds one of the keys itself,
- a registry is a folder. A folder on a Harbor is not one the Admiral can ask,
- the Harbor's checkout has another repository as its origin.

**When the link closes.** A release waits for its Harbor and goes on when it is back. The Harbor writes each push to a file on its disk before the push
begins. Until the Harbor has answered for a push, Armada does not push that version again, even when the registry holds nothing.
A push whose process may still run counts as running until its time limit. If a Harbor is gone for good in the middle of a push, the
release stays where it is until the registry shows the version.

## Rehearse with a local registry

A release can run from start to end without a public registry. For NuGet, a folder is a registry:

```bash
mkdir -p /srv/feed
armada registry add rehearsal --kind NuGet --url /srv/feed --secret rehearsal-key --vessel my-library --package My.Library --artifact '*.nupkg'
```

`rehearsal-key` is a secret with any value, because a folder asks for none. Grant the employee `Publish` and the secret for this
registry, as for a real one. For npm, Python and containers, run a registry on this computer, such as Verdaccio, pypiserver or
`docker run -p 127.0.0.1:5000:5000 registry:2`, and give its address with `--url` (and `--publish-url` where it takes files elsewhere).
Set `Publishing.LoopbackOnly` to `true` on the Admiral you rehearse on: it then talks to registries on its own computer only, and
refuses every other one. The tag is still pushed to the vessel's remote, so rehearse on a copy of the repository.

Armada's own tests do the same. `LocalRegistryHost` (`src/Test.Shared/Infrastructure`) is an npm registry, a Python index and a
container registry on one loopback port, with a folder as the NuGet feed, and `ReleaseRig` puts a vessel, an employee and keys around it:

```bash
dotnet run --project src/Test.Automated --framework net10.0 -- --suites E2E.ReleasePipeline
```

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
- **A prerelease counts.** Dependents get update work from a prerelease version such as `1.1.0-rc.1` too. Nothing ships by that: each
  update waits for its review, and a dependent that should stay on the stable version closes it.
- **Who does it.** The nearest Build employee of the organization that released, or the built-in Software Engineer when it has none.
- **An update is not a release.** It changes the dependency and opens the change for review. A dependent ships only when a person
  approved that vessel, at that version, after the update started and for this work. An earlier approval does not count, and a run of an
  update cannot mark a release shipped.
- **It cannot come back.** A release in the chain never updates a repository that was released earlier in the same chain. A
  release links the missions whose commits landed since the last one, so it stays in the chain of an update it ships, also when
  a person starts it. A commit that was squashed outside Armada is not recognized.
- **Left for a person.** Repositories that depend on each other in a circle, and those whose default pipeline would publish, are
  named on the propagation and not updated. They wait in Needs You as `propagation_left`, until a person closes that with
  `armada release settle <propagation>`.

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
