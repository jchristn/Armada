# New repositories

`scaffold_vessel` (MCP and WebSocket), `POST /api/v1/vessels/scaffold` and `armada vessel scaffold` start a new project: the
Admiral writes the first version of a repository, creates the repository under an account, pushes the first commit and
registers it as a vessel in a fleet. Each has a preview that creates nothing (`preview_vessel_scaffold`,
`/scaffold/preview`, `--dry-run`).

```bash
armada vessel scaffold acme/billing --fleet backend --template service --dry-run
```

## Where a repository starts

- **From a template:** a directory under `Scaffolding.TemplateDirectory` on the Admiral. Its files are copied without any
  `.git`.
- **From nothing:** one `README.md` with the name and the description.
- **From a mission:** with `Instructions`, a Build mission writes the repository first, in a [scratch
  workspace](WORKSPACES.md) that starts with the template's files or the `README.md`. The repository is created when the
  mission completes. If it fails, nothing is created.

The Admiral publishes what the mission wrote, so the mission runs on a captain of the Admiral itself. It waits while the only
free captains are on Harbors. A hosted Admiral runs missions on Harbors only and refuses `Instructions`.

## Where it is created

| Setting | Meaning |
|---|---|
| `GitHubToken` | The Admiral's own credential. Repositories are created on GitHub under the account: an organization, or the token's user |
| `Scaffolding.LocalRepositoryRoot` | Bare repositories in this directory on the Admiral, in place of GitHub |
| `Scaffolding.TemplateDirectory` | The templates offered |

Captains never see the token. It is passed to `git push` through the environment, only for github.com, and git runs in a
copy of what a mission wrote, without the mission's `.git`, so no hook or git setting of the mission runs.

## Who may create one

A tenant admin may. An employee's run needs both:

- `CreateVessel` for the `Account`. A `Public` repository also needs an item that names a `Visibility`, so an item for the
  account alone never makes anything public.
- `Dispatch` that reaches the fleet the vessel joins.

Without either, nothing is created and the request becomes a proposal that names the account, the repository and the
visibility. Approving it runs the same request as the person who approved it.

## When it fails

Each request is kept in `vessel_scaffolds` (`vsf_` prefix) with its state: `Scaffolding`, `Publishing`, `Registered` or
`Failed`, and the error. If the push or the registration fails after the repository was created, the repository is left as
it is and the error names it; register it with `add_vessel`.
