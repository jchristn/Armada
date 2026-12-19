# Release engineering

A release desk. Each working day it tells you what has landed and was not released, and which keys end soon. You start a release and
approve its number; the Publisher builds, the Release Checker verifies, and each package is published once. The repositories that use
it then get their update for review.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/release-engineering.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Release Desk | Manage, Converse | Knows what waits to ship |
| Publisher | Release | Prepares and publishes |
| Release Checker | Judge | Verifies what will be published |
| Update Engineer | Build | Moves other repositories to the new version |

## What it may do without asking you

| Who | What |
|---|---|
| Release Desk | `Dispatch` on the fleet Product, at most 4 unfinished missions, for the updates |
| Release Desk | `OpenPullRequest` on the fleet Product, for the same |

It never starts a release or approves a number. It cannot publish at all until you add a registry and grant it, per package.
It never sees a key when the registry is brokered: Armada pushes.

## Apply it

It expects a fleet named Product that holds the library and the repositories that use it. The first command below shows what would change and changes nothing. `--grant-authority` gives what the table above
lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada fleet add Product
armada vessel add my-library https://github.com/OWNER/my-library.git --fleet Product
armada vessel add my-app https://github.com/OWNER/my-app.git --fleet Product
armada org apply examples/organizations/release-engineering/manifest.yaml --dry-run
armada org apply examples/organizations/release-engineering/manifest.yaml --grant-authority --reason "Try Release engineering"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one.
2. **How it is packed, and where the version stands.** In the dashboard, **Configuration**, **Workflow Profiles**: a profile for the
   repository with its package command. On the repository's page, **Release settings**: where the version is written.
3. **The key and the registry.** Both ask for your password again.

   ```bash
   armada secret add nuget-key --kind RegistryKey --expires 30d
   armada registry add nuget --kind NuGet --secret nuget-key --vessel my-library --package My.Library --artifact '*.nupkg' --key-reach "push My.* only"
   ```
4. **Let the Publisher publish that package.**

   ```bash
   armada authority grant "Publisher" Publish --scope Registry=nuget --scope Vessel=my-library
   armada secret grant nuget-key --employee "Publisher" --vessel my-library --registry nuget --brokered --key-reach "push My.* only"
   ```
5. **Look, start, approve.** The first command changes nothing and names what is still missing.

   ```bash
   armada release start my-library --dry-run
   armada release start my-library
   armada inbox
   ```
6. **Replace the key before it ends.** The desk warns you two weeks ahead.

## The example run

A library has one feature that was not released. A person starts release 1.1.0 and approves it; it goes to two local registries once each, and the repository that uses it gets its update. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
