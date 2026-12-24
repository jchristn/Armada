# Releasing Armada

Cutting an Armada release means working through the checklist below, from the commit you choose to the final tag. Work it top to
bottom and do not skip a gate because the previous release passed it. Most of what goes wrong in a release is
something that was green last time.

One rule sits above everything else: **version numbers change only on the maintainer's explicit instruction.** An
agent preparing a release does not bump `Version` in `src/Directory.Build.props`, `src/Armada.Helm/Armada.Helm.csproj`,
`ProductVersion` in `src/Armada.Core/Constants.cs`, the dashboard's and `sdk/typescript`'s `package.json` and `package-lock.json`, `sdk/python/pyproject.toml`, the build
scripts, the image tags in the `docker/` compose files and in the Kubernetes folders (`k8s/`, `minikube/`, `k3s/`), the Postman collection, or the CHANGELOG heading on its own. It may propose a bump and explain why, then wait
for approval. A pre-release label is applied only on the maintainer's instruction. 2.0.0 has no release candidate: the first tag
is `v2.0.0`, and fixes follow as `v2.0.1` and so on.

## Version locations

`Services.ReleaseVersion` compares the places below with `ProductVersion`, except where the table says that no test reads
them, and fails when one differs. All of them said 2.0.0 on
2026-12-23, on commit `d50220713`. For a patch release, change them together, on the maintainer's word, and run the suite.

| Place | What holds the version | 2.0.0 |
|---|---|---|
| `src/Armada.Core/Constants.cs` | `ProductVersion` | yes |
| `src/Directory.Build.props`, `src/Armada.Helm/Armada.Helm.csproj` | `<Version>` | yes |
| `src/Armada.Dashboard`, `src/Armada.VSCode`, `src/Armada.Mobile`, `src/Armada.Onboarding/portal`, `sdk/typescript` | `package.json`, and `package-lock.json` in two places | yes |
| `src/Armada.Mobile/app.config.ts` | `RELEASE_VERSION` and `STORE_VERSION`. The stores count build numbers themselves | yes |
| `sdk/python/pyproject.toml` | `version` | yes |
| `docker/armada/compose.yaml`, `docker/armada/compose.split.yaml`, `docker/proxy/compose.yaml` | Image tags | yes, `v2.0.0` |
| `k8s/` (every `image:` line), `k3s/kustomization.yaml` (`newTag`, four times) | Image tags | yes, `v2.0.0` |
| `docs/REST_API.md`, `docs/MCP_API.md`, `docs/PROXY_API.md`, `Armada.postman_collection.json` | The version line and the health examples | yes |
| `README.md` | The line under the title, which no test reads | yes |
| `DOCKERHUB_README.md` (two places), `docker/demo/compose.yaml` (the default image) | Image tags, which no test reads | yes, `v2.0.0` |

The client contract has a number of its own, `ContractVersion` `2.0` in `Constants.cs`, `sdk/typescript/src/contract.ts` and
`sdk/python/armada_client/contract.py`. A patch release does not change it.

## What a person does for 2.0.0

An agent can prepare every step and run every check. These acts are the maintainer's, in this order, each on their own word:

1. **Read the readiness report** (`docs/READINESS_2.0.md`) on the commit to be released, and decide to release. Nothing in the
   report blocks by itself.
2. **Run the manual workflows** on that commit: `full.yml`, `db-parity.yml`, `install-verify.yml` and `security.yml`.
3. **Set the date.** `## v2.0.0 (unreleased)` in [CHANGELOG.md](../CHANGELOG.md) and `## 2.0.0 (unreleased)` in
   `src/Armada.VSCode/CHANGELOG.md` get the day of the tag. `scripts/common/set-release-date.sh 2.0.0` changes those two
   lines and nothing else (a second argument, `yyyy-mm-dd`, gives another day than today), and refuses unless each file has
   its heading once. Commit the two files.
4. **Approve the names of the client packages**, if they are published with this release. Until then `sdk/typescript` has
   `"private": true` and `sdk/python` the classifier `Private :: Do Not Upload`, and no registry takes them, TestPyPI
   included. Approving them means one commit that removes those two lines. For 2.0.0 the owner approved
   `armada-ai-client` for npm and PyPI and kept `Armada.Helm` for NuGet on 2026-12-24, and the two lines were removed
   the same day. Say whether the Python package is tried on
   TestPyPI first: PyPI takes each version once. The names, and what the registries said on 2026-12-23 (read only, no
   login):

   | Package | Name | Registry | On 2026-12-23 |
   |---|---|---|---|
   | TypeScript client (`sdk/typescript`) | `armada-ai-client` | npm | Not taken (`npm view armada-ai-client` 404) |
   | Python client (`sdk/python`), imported as `armada_client` | `armada-ai-client` | PyPI and TestPyPI | Not taken on either (`pip index versions`, and `/pypi/armada-ai-client/json` 404) |
   | CLI tool (`src/Armada.Helm`, command `armada`) | `Armada.Helm` | nuget.org | Not taken: no version was ever published under this id, and the owner `jchristn` has no package named Armada |

   Names close to these belong to others: `armada-ai` on npm and on PyPI (another orchestration tool for coding agents),
   and `armada-client` on PyPI (G-Research's Armada), whose module is also called `armada_client`. A Python environment
   with both packages has one `armada_client` folder, written by whichever was installed last.
5. **Merge** `feature/v2.0.0` into `main`.
6. **Build and push the images** before anyone deploys from the merged commit, because the compose files and manifests name them:
   the Admiral, dashboard, proxy and onboarding images. `build-all.sh` in the root builds all four.
7. **Approve the version** on the release approval card, where Armada publishes itself. It needs the registry keys in the vault
   and a grant of `Publish` ([PUBLISHING.md](PUBLISHING.md)).
8. **Sign.** The certificates and their passwords are secrets of the repository (step 7 below). Without them, put the notice about
   unsigned software in the release notes.
9. **Tag** `v2.0.0` and push the tag. The tag builds the installers and makes the GitHub release. It does not publish to NuGet.
10. **Publish the VS Code extension** to the Marketplace and Open VSX, update the Docker Hub description from
    `DOCKERHUB_README.md`, and deploy the hosted proxy and onboarding portal.
11. **Release the mobile app** when the store has approved it. It works with a 1.x and a 2.0 Admiral, so it can go out on another day.
12. **Check a fresh install and an upgrade from 1.7.0** by hand, on Windows, macOS and Linux ([step 10](#10-after-the-release)).

If Armada's own release fails, start `release.yml` by hand with the version and **publish_nuget** on, and write down why.

After the tag, record the hashes of the migrations that 2.0.0 shipped in
`src/Test.Shared/Suites/Database/ShippedMigrationHashes.cs`, from a build of the tag, and raise `LastShippedVersion`, which is
still 154. On a clean checkout of the tag:

```bash
scripts/common/print-migration-hashes.sh --after 0 > /tmp/all-hashes.txt   # the 1.7.0 entries must equal the file's
scripts/common/print-migration-hashes.sh                                    # the migrations the tag adds, per provider
```

On `d50220713` (2026-12-23) the first command reproduced all 153 SQLite and 137 PostgreSQL hashes of the file, and the second
printed 138 migrations per provider, 155 to 321. Paste the two lists into the `Sqlite` and `Postgresql` dictionaries, set `LastShippedVersion` to the last version printed
(321 for 2.0.0), change the comments and the case text that say v1.7.0 to the new release, and run `Database.SchemaSource`.
From then on those migrations never change, and `docs/api-surface-2.0.json` is frozen.

A patch release (2.0.1 and later) follows the same steps. It needs steps 4, 10 and 11 only for what changed.

## What an agent checks on the commit to be tagged

These checks need no secret and publish nothing. Run them on a clean checkout of the commit that the maintainer will tag,
one at a time, and put what they print in the readiness report.

1. **Version locations.** Run `Services.ReleaseVersion` and read the table above against the files. Change nothing: a
   difference goes to the maintainer.
2. **The API surface is current.** Run `scripts/common/generate-api-surface.sh`, then `scripts/common/generate-python-sdk.sh`.
   `git status` must show no change. A change means a route, tool, command, setting or type moved after the files were
   last written, and the commit is not the one to tag.
3. **The client packages install.** `scripts/common/try-client-packages.sh` builds the TypeScript and Python clients, pushes
   them to the local npm registry and Python index that `E2E.ReleasePipeline` uses, installs each from there into a temp
   folder and imports it. With `--url` and `--token` of a throwaway Admiral (`benchmarks/start-bench-server.sh`), each
   client also lists the vessels once. Nothing goes to npm, PyPI, TestPyPI or NuGet. An upload to TestPyPI is the
   maintainer's to order (step 4 above).
4. **The readiness report.** Run again every row of [READINESS_2.0.md](READINESS_2.0.md) that a script can repeat, and
   write the commit, the date and the numbers into it. A row that needs a person, a real workspace or the registry keys
   keeps its last numbers and says so.
5. **The documents.** Run the `Docs.` suites.

### One upload to TestPyPI

When the maintainer orders it (step 4), the Python package goes to TestPyPI once, from the commit that removed the
classifier `Private :: Do Not Upload`: TestPyPI refuses that classifier as PyPI does, and `twine check` does not look for it.
The maintainer provides a TestPyPI API token: scoped to the project `armada-ai-client` if the project exists there, or for
the whole account for the first upload, which creates the project. No `~/.pypirc` is needed: twine knows the name
`testpypi`, and takes the token from the environment.

```bash
python3 -m venv /tmp/twine-venv && /tmp/twine-venv/bin/pip install build twine
rm -rf /tmp/armada-py-dist
/tmp/twine-venv/bin/python -m build --outdir /tmp/armada-py-dist sdk/python
/tmp/twine-venv/bin/twine check --strict /tmp/armada-py-dist/*
export TWINE_USERNAME=__token__
read -rs TWINE_PASSWORD && export TWINE_PASSWORD      # paste the pypi-... token; it stays out of the shell history
/tmp/twine-venv/bin/twine upload --repository testpypi --non-interactive /tmp/armada-py-dist/*
unset TWINE_PASSWORD
```

Then install it in a new virtual environment, with the dependencies from PyPI:
`pip install --index-url https://test.pypi.org/simple/ --extra-index-url https://pypi.org/simple/ armada-ai-client==2.0.0`,
and `import armada_client`. TestPyPI also takes each version once: a second try needs a new version number, which is the
maintainer's to give.

## 1. Decide what is in the release

Pick the commit you intend to tag and make sure `main` (or the release branch) is at it. Read the intended release
section of [CHANGELOG.md](../CHANGELOG.md) against the commits since the last tag. Every user-visible change, every new or changed setting,
every migration, and every breaking change belongs under its release heading. A release with an incomplete
CHANGELOG is not ready, however green the tests are.

If the release changes the database schema, confirm that the migration is registered for both providers (SQLite and PostgreSQL) and that
[UPGRADING.md](UPGRADING.md) describes anything an operator must do by hand.

## 2. Continuous integration is green

Every push and pull request runs the quick checks of `.github/workflows/ci.yml`: a warning-free Release build on Linux
with the fast suites (`Models`, `Client`, `Metrics`, `Database` on SQLite, `Runtimes`) and a few targeted groups (runtime
logins, the Kubernetes manifests, pipeline contracts and routing), the dashboard build, the Kubernetes manifests checked
with kubeconform, and the two client packages:

- The TypeScript client: `npm ci`, `npm run typecheck`, `npm test` and `npm run build` in `sdk/typescript`. Before a name
  is approved the package is marked private, so nothing can publish it (step 4).
- The Python client: `scripts/common/generate-python-sdk.sh --check`, then `mypy`, `ruff check .`, `ruff format --check .`,
  `pytest` and a wheel build in `sdk/python`. Before a name is approved, its classifier `Private :: Do Not Upload` keeps
  it off PyPI (step 4).

ci.yml must be green on the release commit. Nothing in the repository runs on a schedule. The full verification is
manual: run `.github/workflows/full.yml` (Actions > full > Run workflow) on the release commit. Every job must be green:

- `dotnet build src/Armada.sln -c Release -warnaserror` on Windows, macOS, and Linux (NuGet vulnerability-audit
  warnings `NU1900`-`NU1904` are left as warnings). A new compiler warning fails the build.
- `Test.Automated` on `net10.0` on all three operating systems, in four parts each (`--part 1/4` to `4/4`), with
  results uploaded as artifacts. A failure prints its reason when it happens.
- The dashboard: `npm ci`, `npm run build`, and `npm run test:run` in `src/Armada.Dashboard`.
  The dashboard's `dist/` is build output and is not committed (it is in `.gitignore`); the Docker images, the
  release workflow and the deploy scripts build it from source, so there is no committed copy to drift.
- The mobile app: typecheck, lint, Jest, route screens, and the parity manifest.
- The TUI parity gate: `python3 scripts/tui/generate-parity-manifest.py --check` (the manifest matches the dashboard
  source and has no planned entries).
- The compose check: `docker/armada/compose.yaml`, `docker/armada/compose.split.yaml` and `docker/proxy/compose.yaml`
  render with `docker compose config`, and each still refuses to render without each of its required secrets
  (`ARMADA_INITIAL_ADMIN_PASSWORD` and `ARMADA_GRAFANA_ADMIN_PASSWORD` for the two Armada files, `ARMADA_PROXY_PASSWORD`
  for the proxy).

Run `.github/workflows/security.yml` too: it fails on a NuGet package with a known vulnerability, a high or critical
dashboard npm advisory, or a mobile advisory outside its reviewed allowlist.

A rerun that turns a red job green is not a pass until you know why it was red. Note any intermittent end-to-end
failure you saw in the release notes.

## 3. Provider parity is green

`.github/workflows/db-parity.yml` runs `scripts/common/run-db-parity-tests.sh` against SQLite and PostgreSQL
on an Ubuntu runner. It is manual (Actions > db-parity > Run workflow); a run against the release commit
must report `RESULT: PARITY OK`. To run it locally:

```bash
scripts/common/run-db-parity-tests.sh                                # both providers
scripts/common/run-db-parity-tests.sh --providers sqlite,postgresql   # a subset
```

The script also takes `--framework` (default `net10.0`) and `--no-build`. Docker must be running for
PostgreSQL.

## 3a. The reliability gate passes

From 1.5.0 a release that changes routing, recovery, the API runtime or the stage contracts also runs the reliability
gate, because those are the changes that decide whether an open model can share a pipeline with Opus and GPT-6.1, and
no unit suite measures that. Start an isolated Admiral and run every reference pipeline against the release commit:

```bash
benchmarks/start-bench-server.sh --name gate --port 25160 --real-agents --telemetry
dotnet run --project src/Armada.Gate -- --url http://127.0.0.1:25160
```

The gate exits 0 only when every measured measure passes. Measures it cannot score from a battery run show as
`NotMeasured` and name the suite or benchmark that covers them; check that each of those is green in step 2. Attach
the report from `benchmarks/results/gate-<time>.md` to the release notes, and quote the before and after numbers in
the CHANGELOG. Keep to the run budget in [benchmarks/README.md](../benchmarks/README.md#acceptance-gate-150): frontier
models a few runs, open models on a metered service sparingly. The endpoint file with credentials stays in
`benchmarks/config/gate-endpoints.local.json`, which git ignores.

## 3b. The end-to-end release matrix passes

From 1.7.0 every release runs the end-to-end matrix in `benchmarks/e2e/matrix.release.json`: five staffings times
five tasks, landed with MergeAndPush on a temporary private GitHub repository and graded by hidden acceptance tests.
Run it against an isolated Admiral built from the release commit, as described in
[benchmarks/e2e/README.md](../benchmarks/e2e/README.md#release-matrix), and delete the repository and its vessels
afterwards with the driver's `cleanup` command.

The report's *Release gate* section must show:

- **G2:** every cell of H-Claude, H-DeepSeek, X-Cloud and X-ClaudeWorker is Pass (20 of 20), and X-ClaudeJudge, the
  staffing with a local Qwen stage, finishes all five cells inside the 180-minute cap with at least one recorded reroute
  or tier-up.
- **G5:** H-Claude and H-DeepSeek finish the discount-codes task in 10 minutes or less, and the median prompt of
  the QA Engineer (Test Engineer in the baseline) is at most half the 2026-12-02 baseline (20,000 estimated tokens).

Write the run up as `benchmarks/e2e/reports/{yyyyMMdd}-{title}.md` and `.html`. Evidence that names real hosts or
accounts stays in the git-ignored `benchmarks/results/<version>/*.local.md`.

## 4. The upgrade test passes

`scripts/common/run-upgrade-test.sh --providers all` (Windows: `scripts\windows\run-upgrade-test.bat`, through Git
Bash) builds the previous release (default the `v1.7.0` tag, the oldest release 2.0.0 upgrades from), seeds it with representative data (fleets, vessels, a
captain, missions in every status, voyages, merge queue entries, edited employees, pipelines, and prompt templates,
signals, a backlog objective, and a second tenant), upgrades the database with the candidate, and runs the
`Upgrade.FromBaseline` suite on SQLite and PostgreSQL. It must pass on every provider. Use
`--from-ref <ref>` for another baseline. Details are in [UPGRADING.md](UPGRADING.md#testing-an-upgrade).

## 5. Simulated user testing

Run a full session per [archive/SIMULATED_USER_TESTING.md](../archive/SIMULATED_USER_TESTING.md) against the candidate (the 1.0
results are in [SIMULATED_USER_TESTING_RESULTS_1.0.md](SIMULATED_USER_TESTING_RESULTS_1.0.md)). Use an
isolated `armada-usertest` stack with its own data directory and ports so it cannot touch a real install or a
developer's `~/.armada`. Triage every finding: S1 and S2 findings block the release; lower severities are either fixed
or recorded in [BACKLOG.md](BACKLOG.md) with a reason. A release candidate (`-rc.N`), for a release that has one,
gets at least a week of real use on the maintainer's own repositories before promotion.

## 6. Build the packages

Packaging is driven by `publisher.json` and `src/Armada.Publisher`. The install paths are:

| Platform | Channel | Artifact |
|----------|---------|----------|
| Any | Docker images (`scripts/<os>/build-all`, run by hand) | Admiral, dashboard, proxy |
| Any | NuGet global tool (`nuget-cli`) | CLI (`armada`) |
| Windows | Inno Setup (`inno-harbor`) | Harbor `.exe` installer |
| Windows | WiX (`wix-cli`) | CLI (`armada`, with the TUI) `.msi` |
| Windows | WiX (`wix-server`) | Admiral `.msi` |
| macOS | `.app` in a `.dmg` (`dmg-harbor`) | Harbor |
| macOS | `.pkg` (`pkg-cli`) | CLI (`armada`, with the TUI) |
| macOS | `.pkg` (`pkg-server`) | Admiral |
| Linux | fpm (`linux-cli`, `linux-harbor`, `linux-server`) | `.deb` and `.rpm` for all three |

Homebrew, Scoop, Chocolatey, winget, and AppImage channels are disabled in `publisher.json` until they are
implemented. Do not re-enable one for a release without implementing and testing it.

The normal path is CI: pushing the tag (step 9) runs `.github/workflows/release.yml`, which fans out to Windows,
macOS, and Linux runners and packages each OS's channels natively. To build locally, run the preflight and then the
script for your OS, passing the version you were told to release:

```bash
dotnet run --project src/Armada.Publisher -- doctor
./build-installers.sh <version>          # macOS or Linux
build-installers.bat <version>           # Windows
```

Installers land in `installers/<version>/`. Each OS builds only its own formats; see
[BUILDING_INSTALLERS.md](../BUILDING_INSTALLERS.md) for the toolchain per platform. Docker images are built and
pushed with `scripts/macos/build-all.sh <tag>` (or the `linux` / `windows` equivalent) to `jchristn77/armada-server`,
`jchristn77/armada-dashboard`, and `jchristn77/armada-proxy`; the repository-root `build-all.sh <tag>` builds the
same three and `jchristn77/armada-onboarding` on the cloud builder (see [DOCKER.md](DOCKER.md#building-images-from-source)). Push the images before
pushing a commit whose compose files or Kubernetes manifests name the new tag: the compose files and the `k8s/` and
`k3s/` manifests pull those tags rather than building. The Kubernetes manifests also run
`jchristn77/armada-onboarding`, which needs the same tag. When the version changes, update the image tags in
`k8s/` (every `image:` line) and the `newTag` values in `k3s/kustomization.yaml`; `Services.ReleaseVersion` and
`Services.KubernetesManifests` fail until they match `ProductVersion` (see [KUBERNETES.md](KUBERNETES.md#upgrades)). The release workflow does not
build or push Docker images, so run one of these for every release. The `scripts/` builds, the proxy
included, target `linux/amd64` and `linux/arm64/v8`.

On macOS, `scripts/macos/build-harbor-app.sh` builds the Harbor `.app` and `.dmg` for both architectures and checks
the result: the image verifies, the drag-to-install layout, every required `Info.plist` key (bundle id, version,
`LSUIElement`), the `.icns`, the code signature, and `--install-startup --dry-run` from the bundled binary. It reports
whether the image is Developer ID signed, notarized, and stapled; pass `--require-notarized` for a release build so an
unsigned image fails.

Then run the install verification below on the release commit, and smoke-test at least one built artifact per
platform by hand before publishing: install it on a clean machine or VM, start it, reach a logged-in dashboard, and
dispatch one mission.

### Install verification

`.github/workflows/install-verify.yml` installs every supported path on a clean runner or container and drives it
end to end: the Admiral becomes healthy, `/dashboard` serves the React build and its script loads, `admin@armada`
logs in through `POST /api/v1/authenticate` and the session works on `GET /api/v1/whoami`, a fleet and a vessel are
created from a temporary bare git repository, and one voyage with one mission is dispatched. The mission runs on an
API-endpoint captain whose model endpoint is `scripts/common/install-verify/stub_inference.py`, a stub
OpenAI-compatible server that asks the captain to write `INSTALL_SMOKE.md` and commit it, so no model or API key is
involved. The mission must reach `WorkProduced` (or later) and its diff must contain the file. The workflow is manual
(Actions > install-verify > Run workflow); a run against the release commit must be green.

| Path | Script | What it installs | Where |
|------|--------|------------------|-------|
| Docker | `verify-docker.sh` | `docker/armada/compose.yaml` with the Admiral and dashboard built from the checkout into per-run tags (`--no-build` runs the published images instead), under a throwaway project with its own ports and data | ubuntu runner; local with Docker |
| Linux packages | `verify-linux-package.sh --format deb` / `--format rpm` | `linux-server` package installed with `apt-get` in `ubuntu:24.04` or `dnf` in `fedora:42`, plus `--install-service --dry-run` | ubuntu runner; local with Docker (builds with fpm in a container when fpm is missing) |
| NuGet global tool | `verify-dotnet-tool.sh` | `Armada.Helm` packed locally and installed with `dotnet tool install --tool-path`, then `armada server start` / `stop` | ubuntu and macOS runners; local |
| macOS server `.pkg` | `verify-macos-pkg.sh` | `pkg-server` built, expanded with `pkgutil`, payload checked and installed into a temp root, plus `--install-service --dry-run` | macOS runner; local Mac |
| Windows | `verify-windows.ps1` | the NuGet global tool as above, plus `Armada.Server.exe --install-service --dry-run` | windows runner |
| First-run (onboarding) | `verify-onboarding.sh` | the NuGet tool into a fresh `HOME` and data directory, then the first-run path to a mission landed (LocalMerge) into a local checkout, timed against the ten-minute goal | ubuntu and macOS runners; local |

To run one locally (each needs the .NET SDK, git, and Python 3; Docker for the first two), build the dashboard first
(`npm ci && npm run build` in `src/Armada.Dashboard`), except for `verify-docker.sh`, whose images build it. Its `dist/` is
not committed, and without it the dashboard step fails:

```bash
scripts/common/install-verify/verify-docker.sh
scripts/common/install-verify/verify-linux-package.sh --format deb
scripts/common/install-verify/verify-linux-package.sh --format rpm
scripts/common/install-verify/verify-dotnet-tool.sh
scripts/common/install-verify/verify-macos-pkg.sh            # macOS only
pwsh scripts/common/install-verify/verify-windows.ps1        # Windows only
scripts/common/install-verify/verify-onboarding.sh           # prints a stage timing table
```

The scripts never touch `~/.armada`, the global dotnet tool directory, `docker/armada/db`, or any system location:
each uses a temp directory for `ARMADA_DATA_DIR` and `HOME`, binds only ports in 34000-34100 on 127.0.0.1 (move the
range with `IV_PORT_BASE`), installs the macOS payload into a temp root instead of running `installer`, uses
`--dry-run` for every service flag, and stops what it started by PID or compose project name. Pass `--keep` to keep
the temp directory (and, for Docker, the stack) for inspection. A script prints `PASS` or `FAIL` per step and exits
non-zero on any failure.

`verify-onboarding.sh` fails when any step fails or when the total exceeds `ONBOARDING_BUDGET_SECONDS` (600 by
default). With the stub captain the whole path takes seconds, so a run that approaches the budget is a regression to
investigate even when it passes.

Not covered: the Windows `.msi` and Inno installers (a real install registers a service and a login item), installing
the Harbor `.dmg` and Harbor packages (Harbor needs a desktop session; `build-harbor-app.sh` checks the built image
only), real service registration, and CLI captains (Claude Code, Codex, and the others need their own logins).
Exercise those by hand on a clean machine as above.

### Onboarding by hand with a real captain

Once per release candidate, time the first-run path as a new user would, on a machine with no `~/.armada` (or with
`ARMADA_DATA_DIR` pointed at an empty directory) and a working Claude Code login:

1. Start a timer. Install: `dotnet tool install -g Armada.Helm` (or the platform package).
2. `armada server start`; open `http://localhost:7890/dashboard` and sign in as `admin@armada` with the password it printed; change the
   password when asked.
3. Create a fleet, then a vessel from a local checkout (repository URL and working directory both set to the
   checkout, landing mode LocalMerge).
4. Add a captain with the Claude Code runtime, and dispatch a voyage with one small mission, for example
   "Add a CONTRIBUTORS.md file listing the maintainer".
5. Stop the timer when the mission shows Complete and the file is committed in the checkout.

Record the time and anything that made you stop and think in the release notes. Over ten minutes, or any step that
needed documentation the dashboard did not point to, is an S2 onboarding finding.

## 7. Signing

Signing runs only when the credentials are present, and every channel logs a clear line when it falls back to an
unsigned build.

On Windows, the Inno and WiX channels Authenticode-sign their installers with `signtool` when `WINDOWS_CERT_BASE64`
(a base64-encoded PFX) and `WINDOWS_CERT_PASSWORD` are set. On macOS, the `.app`, `.dmg`, and `.pkg` are signed with
the Developer ID identity from the imported certificate (or `APPLE_SIGNING_IDENTITY` and `APPLE_INSTALLER_IDENTITY`)
and submitted for notarization and stapling when the `APPLE_CERT_*`
and `APPLE_NOTARY_*` secrets are set. The certificates, App Store Connect key, environment variables, and
`publisher.json` keys are listed in [BUILDING_INSTALLERS.md](../BUILDING_INSTALLERS.md#macos-signing-and-notarization). Without them, the macOS app is ad-hoc signed (Apple Silicon will not run a
completely unsigned binary) and is not notarized. Linux `.deb` and `.rpm` packages are not signed, and there
is no apt or yum repository: `publisher.json` reserves `GPG_PRIVATE_KEY` and `REPO_SYNC_CREDENTIALS` (the release
workflow passes both to the Linux job) for repository signing that is not implemented yet.

When a release ships unsigned on any platform, the release notes must carry the unsigned-software notice: Windows
users click **More info**, then **Run anyway** on the SmartScreen dialog; macOS users open **System Settings**,
**Privacy & Security**, and click **Open Anyway**, or run `xattr -dr com.apple.quarantine "/Applications/Armada
Harbor.app"`.

## 8. Checksums

The publisher writes a `.sha256` sidecar next to each built package and a `SHA256SUMS` file per channel, and the
build scripts regenerate `installers/<version>/SHA256SUMS` over everything they collected. In CI, the final
`release` job of `.github/workflows/release.yml` gathers the installers from all three OS jobs into one directory,
writes a single `SHA256SUMS` covering every file, and attaches both to the GitHub Release. After the release is
published, download a few artifacts from the Release page and verify them:

```bash
shasum -a 256 -c SHA256SUMS --ignore-missing      # macOS
sha256sum -c SHA256SUMS --ignore-missing          # Linux
```

If you built any installer by hand outside CI, regenerate the manifest before attaching it
(`dotnet run --project src/Armada.Publisher -- checksums --dir <directory>`); a stale `SHA256SUMS` is worse than none.

## 9. CHANGELOG and tag

Once the maintainer has approved the version number:

1. Consolidate all changes included in the release under its approved CHANGELOG heading. If an Unreleased section exists, move its included entries into that release. Keep an Unreleased section only for changes deferred to a future release.
2. Commit, then tag the exact commit that passed steps 2 through 5:

   ```bash
   git tag v<version>
   git push origin v<version>
   ```

The tag triggers `.github/workflows/release.yml`, which builds, signs (when secrets exist), packages, and attaches
everything to a GitHub Release. It does not publish to NuGet: Armada's own release does, or a person who starts the workflow by
hand with **publish_nuget** on. The workflow can also be dispatched by hand with a version input. Watch it to the
end; a release with one failed OS job is a partial release and should be fixed or pulled, not left up.

## 10. After the release

Confirm the GitHub Release lists every expected artifact and `SHA256SUMS`, that the NuGet package is live
(`dotnet tool install -g Armada.Helm --version <version>`), that the Docker Hub tags `v<version>` and `latest` exist
for `jchristn77/armada-server`, `jchristn77/armada-dashboard`, `jchristn77/armada-proxy` and `jchristn77/armada-onboarding`, and that `docker/update.sh`
from the tagged checkout pulls those tags and brings up a healthy stack. Then tell users about any manual upgrade steps.
