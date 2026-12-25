# Armada on Kubernetes

The Armada hosted platform (the Admiral, the standalone dashboard, the proxy, the onboarding service, and optionally
PostgreSQL) runs on Kubernetes from three top-level folders:

| Folder | For | What it changes |
|---|---|---|
| [`k8s/`](../k8s/README.md) | Any cluster, as the base of your own overlay | Nothing: ingress-nginx, the cluster's default storage class, onboarding on SQLite with one replica |
| [`minikube/`](../minikube/README.md) | Development and testing on one machine | One replica of everything, small requests, plain HTTP hosts under `armada.test`, images built from the checkout (`imagePullPolicy: Never`) |
| [`k3s/`](../k3s/README.md) | A small self-hosted cluster, one node or a few | `local-path` storage, Traefik, PostgreSQL for onboarding with two onboarding replicas, image tags in one place for upgrades |

`minikube/` and `k3s/` are Kustomize overlays that start from `../k8s`; each folder has a README, a
`secrets.example.yaml`, and scripts. Render any of them with `kubectl kustomize <folder>` to see exactly what will be
applied.

The ports, images, health endpoints and data paths are those of
[HOSTED_PLATFORM_CONTRACT.md](HOSTED_PLATFORM_CONTRACT.md#runtime-layout), checked against the Dockerfiles. Two
details follow the real images rather than that table: the proxy reads its settings from the file named by
`ARMADA_PROXY_SETTINGS_FILE` (the manifests mount it at `/config/proxysettings.json`, as `docker/proxy/compose.yaml`
does) and answers health checks at `GET /proxy-api/v1/status/health`.

- [Architecture on a cluster](#architecture-on-a-cluster)
- [One Admiral replica](#one-admiral-replica)
- [Storage](#storage)
- [Ingress and WebSockets](#ingress-and-websockets)
- [What an ingress must expose](#what-an-ingress-must-expose)
- [Network policy](#network-policy)
- [Secrets](#secrets)
- [The master key](#the-master-key)
- [The first credential](#the-first-credential)
- [Settings](#settings)
- [Upgrades](#upgrades)
- [Backups](#backups)
- [Check a deployment](#check-a-deployment)
- [Validation](#validation)

## Architecture on a cluster

```mermaid
flowchart LR
    users["Browsers, mobile app,<br/>MCP clients"] --> ing["Ingress<br/>(ingress-nginx or Traefik)"]
    harbors["Harbors on developer<br/>machines"] -- "wss /v1.0/harbor/connect" --> ing
    ing --> adm["armada-admiral<br/>StatefulSet, 1 replica<br/>7890 REST/WS, 7891 MCP"]
    ing --> dash["armada-dashboard<br/>Deployment, 8080"]
    ing --> prx["armada-proxy<br/>Deployment, 7893"]
    ing --> onb["armada-onboarding<br/>Deployment, 7895"]
    dash --> adm
    onb -- "provisioning token" --> adm
    onb --> odb[("onboarding database<br/>SQLite volume or PostgreSQL")]
    adm --> avol[("Admiral volume<br/>/app/data")]
    adm -- "RemoteControl tunnel" --> prx
```

| Workload | Kind | Replicas | Image | Port | Health |
|---|---|---|---|---|---|
| Admiral | StatefulSet `armada-admiral` | exactly 1 | `jchristn77/armada-server:v2.0.0` | 7890, 7891 | `GET /api/v1/status/health` |
| Dashboard | Deployment `armada-dashboard` | 2 (1 on minikube) | `jchristn77/armada-dashboard:v2.0.0` | 8080 | `GET /dashboard/` |
| Proxy | Deployment `armada-proxy` | 1 | `jchristn77/armada-proxy:v2.0.0` | 7893 | `GET /proxy-api/v1/status/health` |
| Onboarding | Deployment `armada-onboarding` | 1 on SQLite, 2 to 5 on PostgreSQL | `jchristn77/armada-onboarding:v2.0.0` | 7895 | `GET /api/v1/health` |
| Onboarding database | StatefulSet `armada-onboarding-db` (component `postgres`) | 1 | `postgres:17.6-alpine` | 5432 | `pg_isready` |
| Admiral database | StatefulSet `armada-admiral-db` (component `admiral-postgres`) | 1 | `postgres:17.6-alpine` | 5432 | `pg_isready` |

The Admiral runs in hosted mode (`hostedMode: true`, split deployment, `requireHarborForLaunch`, Harbor credentials
required): tenant work never runs in the Admiral pod, only on Harbors that dial in. Every pod runs as a non-root user
(UID 1654 for the .NET images, 101 for nginx, 70 for PostgreSQL) with privilege escalation off, all capabilities
dropped, the runtime's default seccomp profile, no service account token, resource requests and limits, and
readiness and liveness probes. The Admiral also has a startup probe that allows ten minutes for schema migrations.

The proxy keeps one replica: the tunnels that Armada instances open to it live in the memory of the pod they reached,
so a browser request for that tunnel must land on the same pod.

## One Admiral replica

The Admiral is a StatefulSet with `replicas: 1`, and it must stay that way:

- **One dispatcher.** Only `AdmiralService` runs a dispatch pass. Two Admirals over one database would both assign
  the Pending queue, launch the same mission twice, and race each other's status transitions.
- **One SQLite writer.** SQLite allows one writer, and its file lives on a `ReadWriteOnce` volume.
- **In-memory state.** Harbor links, WebSocket subscribers and running stage clocks live in the Admiral process.

A StatefulSet never runs two pods with the same ordinal, so an update or a node failure stops the old pod before the
new one starts. That holds with PostgreSQL too (`admiral-postgres` component): the database no longer limits writers,
but the dispatcher still does. Never put a `HorizontalPodAutoscaler` (or KEDA `ScaledObject`) on the Admiral. The
`Services.KubernetesManifests` test suite fails if the Admiral workload is not one StatefulSet with `replicas: 1`, if
an overlay or component patches its replica count, or if an autoscaler targets it. Scale the Admiral vertically
(its resource limits) instead; scale the work by adding Harbors.

The onboarding service holds its state in its database, so it can run several replicas once that database is
PostgreSQL. On SQLite it runs one replica with `strategy: Recreate`.

## Storage

| Claim | Mounted at | Holds | Size (base) |
|---|---|---|---|
| `data-armada-admiral-0` (volumeClaimTemplate) | `/app/data` | `settings.json`, `db/armada.db`, logs, black box, artifacts, scratch workspaces, docks, repos, battery packs, `backups/`, and the master key's fingerprint (`master.key.id`) | 20 Gi |
| `armada-onboarding-data` | `/app/data` | Onboarding SQLite database and files (removed by the `postgres` component) | 5 Gi |
| `data-armada-onboarding-db-0` | `/var/lib/postgresql/data` | Onboarding PostgreSQL | 10 Gi |
| `data-armada-admiral-db-0` | `/var/lib/postgresql/data` | Admiral PostgreSQL | 10 Gi |

The claims use the cluster's default storage class (`local-path` on k3s, named explicitly in that overlay; the
`standard` hostpath provisioner on minikube). Pods set `fsGroup` so a fresh volume is writable by their user.
Deleting the namespace deletes the claims; deleting the StatefulSet does not.

With the `postgres` component the onboarding data directory is per pod (`emptyDir`): anything the onboarding service
keeps on disk rather than in its database is not shared between replicas.

## Ingress and WebSockets

The base has one `Ingress` named `armada` with a host per service:

| Host (base) | Service and port | Carries |
|---|---|---|
| `admiral.armada.example.com` | `armada-admiral:7890` | REST, the Admiral's dashboard, the WebSocket `/ws`, the Harbor link `/v1.0/harbor/connect` |
| `mcp.armada.example.com` | `armada-admiral:7891` | MCP (`/mcp`), streamed responses |
| `dashboard.armada.example.com` | `armada-dashboard:8080` | Standalone dashboard; its nginx proxies the API and `/ws` to the Admiral |
| `proxy.armada.example.com` | `armada-proxy:7893` | Armada.Proxy portal and tunnels |
| `portal.armada.example.com` | `armada-onboarding:7895` | Onboarding portal (`/`) and API (`/api/v1`) |

MCP gets its own host because it is a separate port on the Admiral. The Admiral listens on `0.0.0.0`, so its MCP
listener accepts any `Host` header and the ingress needs no `Host` rewrite.

The Harbor link, the dashboard WebSocket and the proxy tunnel stay open for hours, and MCP streams responses. The
ingress must pass WebSocket upgrades and must not close an idle connection after a minute:

- **ingress-nginx** (base, minikube) passes upgrades by itself. The annotations set `proxy-read-timeout` and
  `proxy-send-timeout` to 3600 seconds, turn response and request buffering off (MCP streams, large uploads), and
  allow 512 MB bodies.
- **Traefik** (k3s) passes upgrades by itself too; no middleware is needed for WebSockets. `k3s/traefik.yaml` is a
  `ServersTransport` with no response-header timeout and a one-hour idle timeout, named on every Armada Service with
  the `traefik.ingress.kubernetes.io/service.serverstransport` annotation. `k3s/traefik-config.yaml` sets the
  entrypoints' read and write timeouts to none and their idle timeout to an hour.

`harbor.advertisedMcpBaseUrl` must be the MCP URL a Harbor can reach: the Admiral sends it to every Harbor, and the
captains there call home through it. The overlays set it through the `ARMADA_MCP_PUBLIC_URL` key of the
`armada-public-urls` ConfigMap. A Harbor connects with `ServerLinkUrl` `wss://admiral.<domain>/v1.0/harbor/connect`
and its own Harbor credential as the `AccessKey` ([HARBOR.md](HARBOR.md), [REMOTE_SERVER.md](REMOTE_SERVER.md#harbors-on-other-machines)).

TLS: the base names an `armada-tls` Secret for all five hosts. cert-manager can fill it (annotation
`cert-manager.io/cluster-issuer`, commented in the base; `k3s/cluster-issuer.example.yaml` is a Let's Encrypt issuer),
or you create it from your own certificate. minikube uses plain HTTP.

## What an ingress must expose

Each host of the base sends every path (`/`) to its service, so nothing below needs a rule of its own. Use the table when your
ingress or firewall allows paths one by one:

| Host | Path | Who calls | Credential |
|---|---|---|---|
| Admiral | `/api/v1/` and `/ws` | The dashboard, the apps, the CLI, scripts | A session or a token |
| Admiral | `/dashboard/`, `/img/` | Browsers | None for the files |
| Admiral | `/v1.0/harbor/connect` (WebSocket) | Harbors | A Harbor credential |
| Admiral | `/a2a/` | Agents outside, when employees are published over A2A ([A2A_API.md](A2A_API.md)). Agent Cards and keys are below it, in `/a2a/<tenant>/<handle>/.well-known/agent-card.json` and `/a2a/<tenant>/.well-known/jwks.json` | None for a public card and the keys. Otherwise a token or a peer's secret |
| Admiral | `POST /api/v1/triggers/<id>/webhook` | Senders of webhooks and GitHub ([TRIGGERS.md](TRIGGERS.md)) | The signature of the delivery |
| MCP | `/mcp` | Captains on Harbors, and people's own coding agents | A run token, or a harness token |
| Proxy | `/tunnel` (WebSocket) | Admirals elsewhere that this proxy serves | The proxy password |
| Proxy | `/`, `/proxy-api/`, `/dashboard/`, `/api/v1/`, `/ws` | Browsers and apps that reach such an Admiral through the proxy | The proxy password, then the Admiral's own sign-in |
| Proxy | `/instances/<id>/a2a/`, `/instances/<id>/api/v1/triggers/<id>/webhook` | Agents and webhook senders for such an Admiral | Checked by that Admiral |

Give the sender of a webhook no more than its path. An ingress that asks for a sign-in of its own in front of `/a2a/` or the
webhook path keeps those callers out, because they cannot answer it. Streamed A2A answers need response buffering off, as MCP
does; the base turns it off for all hosts.

`a2a.publicBaseUrl` is the address that Agent Cards name. The manifests fill it from `ARMADA_ADMIRAL_PUBLIC_URL`. Without it a
card names the address of the request as the Admiral saw it, which behind TLS at the ingress starts with `http://`.

The proxy's settings have `trustForwardedHeaders` on, because the ingress sets `X-Forwarded-For` and the network policy lets
nobody else in. Without it the proxy would count all callers as one when it limits their rate.

## Network policy

`k8s/networkpolicy.yaml` denies all ingress traffic in the namespace by default and then allows:

| To | From |
|---|---|
| Admiral (7890, 7891) | the ingress controller, onboarding pods, dashboard pods (the dashboard's nginx proxies the API to the Admiral) |
| Onboarding (7895) | the ingress controller |
| Dashboard (8080) | the ingress controller |
| Proxy (7893) | the ingress controller, the Admiral (its RemoteControl tunnel) |
| Onboarding database (5432) | onboarding pods only |
| Admiral database (5432) | the Admiral only |

The ingress controller is matched by namespace and pod labels: `ingress-nginx` in the base and on minikube, Traefik
in `kube-system` on k3s. If your controller has other labels, patch the first `from` entry of the four policies.
Egress is not restricted: the Admiral reaches git hosts, model providers and the proxy; the onboarding service reaches
the Admiral, its database, the email provider and the payment provider.

A policy takes effect only when the cluster's network plugin enforces it. k3s does by default; start.sh starts
minikube with Calico for the same reason.

## Secrets

Credentials are Kubernetes Secrets referenced by the pods, never ConfigMaps and never files in the repository:

| Secret | Keys | Used by |
|---|---|---|
| `armada-admiral-secrets` | `ARMADA_INITIAL_ADMIN_PASSWORD` | Admiral. The password of `admin@armada`. Without it the Admiral makes one at its first start and prints it in its log |
| `armada-admiral-secrets` | `ARMADA_ENROLLMENT_CODE` (optional) | Admiral. See [The first credential](#the-first-credential) |
| `armada-admiral-master-key` | `ARMADA_MASTER_KEY` | Admiral, as the file `/run/secrets/armada/master.key`. See [The master key](#the-master-key) |
| `armada-proxy-secrets` | `ARMADA_PROXY_PASSWORD` | Proxy. Each Armada instance that tunnels in needs the same value, in **Settings** > **Server** > **Remote Control** |
| `armada-onboarding-secrets` | `ARMADA_ONBOARDING_ADMIRAL_TOKEN`, `..._SMTP_PASSWORD`, `..._PAYMENT_SECRET_KEY`, `..._PAYMENT_PUBLISHABLE_KEY`, `..._PAYMENT_WEBHOOK_SECRET`, `..._STAFF_PASSWORD` | Onboarding |
| `armada-onboarding-db` | `POSTGRES_PASSWORD`, `ARMADA_ONBOARDING_DB_CONNECTION` | Onboarding database and onboarding (component `postgres`) |
| `armada-admiral-db` | `POSTGRES_PASSWORD` | Admiral database and the Admiral's settings init container (component `admiral-postgres`) |
| `armada-tls` | `tls.crt`, `tls.key` | Ingress |

Each folder ships `secrets.example.yaml` with `REPLACE_ME` placeholders only. Copy it to `secrets.yaml` (git ignores
`secrets.yaml` in all three folders), fill it in, and apply it before the manifests; the scripts do that. For a
GitOps setup use your secret manager (Sealed Secrets, External Secrets, SOPS) to produce the same Secret names.
`Services.KubernetesManifests` fails if a Secret appears anywhere but a `secrets.example.yaml`, if an example holds a
value without `REPLACE_ME`, or if a settings file in the folders sets a password, token or key.

The onboarding service's Admiral token belongs to a dedicated sysadmin user. It can only be created once the Admiral
runs: sign in, create the user, run `armada token create --kind provisioning` as that user, put the token in the Secret, and restart the onboarding deployment.
Rotate it the same way, then revoke the old credential.

## The master key

The Admiral encrypts stored secrets, and the copies of tokens that an admin can show again, with a master key
([VAULT.md](VAULT.md)). On a cluster it is a Secret of yours, which the Admiral reads as a file:

```bash
openssl rand -base64 32      # the value of ARMADA_MASTER_KEY in secrets.yaml
```

- **Make it once, before the first start, and keep a copy** apart from the database backups. `k3s/backup.sh` does not copy it.
  Whoever has the key and a backup can read every stored secret, and without the key no stored secret opens.
- **It does not change by itself.** The volume holds the key's fingerprint, and the Admiral refuses to start with another key:
  `MasterKeyUnavailableException` in its log names the file. Put the old value back. `armada secret rotate-key` cannot change a
  key that the Secret mounts.
- **Who can read Secrets in the namespace can read the key.** Limit that with your cluster's roles, and turn on encryption of
  Secrets at rest.

## The first credential

Somebody signs in as `admin@armada` with `ARMADA_INITIAL_ADMIN_PASSWORD`, and creates tokens from there. When a program should
get the first token, uncomment `ARMADA_ENROLLMENT_CODE` in `secrets.yaml`, give it the output of `openssl rand -hex 24`, and
let the program redeem it:

```bash
curl -s -X POST https://admiral.armada.example.com/api/v1/credentials/enroll \
  -H 'Content-Type: application/json' -d '{"Code":"<the code>","Name":"deploy"}'
```

The answer holds a personal token of `admin@armada` in `BearerToken`. The code works once, also when the pod restarts with the
same value. The token cannot do what only a person may do, so the onboarding service's provisioning token still takes a sign-in.

## Settings

The Admiral writes to its settings file (derived values at startup, changes made in the dashboard), so the ConfigMap
cannot be mounted at `/app/data/settings.json`. The `seed-settings` init container copies `k8s/admiral/settings.json`
from the `armada-admiral-settings` ConfigMap to the volume and fills in `__ARMADA_MCP_PUBLIC_URL__` and
`__ARMADA_ADMIRAL_PUBLIC_URL__` (and `__ARMADA_DB_PASSWORD__` with the `admiral-postgres` component). With `ARMADA_SETTINGS_SEED_MODE=Always` (the
default) it does so on every start, so the ConfigMap is the source of truth and a dashboard change lasts until the
next restart; with `IfMissing` it writes the file once and dashboard changes persist. Keep values free of double
quotes and backslashes; they end up inside JSON.

The onboarding service reads `ARMADA_ONBOARDING_*` environment variables that override its `onboarding.json`:
non-secret values from the `armada-onboarding-config` ConfigMap, secret ones from the Secrets above, and
`ARMADA_ONBOARDING_PUBLIC_URL` from `armada-public-urls`.

## Upgrades

1. Back up (next section). The upgrade scripts do this first.
2. Change the image tags. On k3s `upgrade.sh <version>` rewrites the `images:` tags in `k3s/kustomization.yaml`; in
   your own overlay add the same `images:` list. The base pins every image to the release tag, as the compose files do.
3. Apply and wait. The StatefulSet stops the old Admiral before the new one starts. At startup the Admiral finds the
   pending schema migrations, copies its SQLite database (with its `-wal` and `-shm` files) to
   `/app/data/backups/pre-migration-<time>` (keeping `database.migrationBackupRetentionCount`, default 5), and then
   migrates. The startup probe gives it ten minutes; the rollout waits for readiness.
4. On PostgreSQL the Admiral does not copy the database; take a `pg_dump` first. Setting
   `database.requireBackupConfirmationForMigrations` makes startup refuse to migrate until
   `ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION` (or `confirmedBackupForSchemaVersion`) confirms the backup.
5. The upgrade to 2.0 is stricter, because it drops the old tables it has moved. On PostgreSQL it always refuses to start
   until that variable holds exactly the target schema version, which the log names. On SQLite it takes one checked backup
   in `/app/data/backups/upgrade-2.0-<time>`, which is never deleted, and stops while another process has the database open.
6. 2.0 needs the Secret `armada-admiral-master-key`, and the pod waits in `ContainerCreating` without it. Add it from
   `secrets.example.yaml` and apply `secrets.yaml` before the manifests. `k3s/upgrade.sh` checks for it first.
7. In a `settings.json` of your own overlay, use the 2.0 names of the settings and add the `a2a` and `vault` sections of
   `k8s/admiral/settings.json`. With the seed mode `Always` the Admiral converts the old names again at every start
   ([the whole runbook](UPGRADING.md#kubernetes-with-seeded-settings)).

To roll back, restore the backup taken before the upgrade and apply the previous tags: migrations only move forward.
See [UPGRADING.md](UPGRADING.md).

## Backups

| Data | How |
|---|---|
| Admiral on SQLite | `GET /api/v1/backup` with an admin token from inside the pod: a consistent snapshot of `armada.db` plus `settings.json` ([OPERATIONS.md](OPERATIONS.md#backups-and-restore)). Without a token, a tar of `/app/data/db` and `settings.json` from the live volume |
| Admiral on PostgreSQL | `pg_dump -Fc` in the `armada-admiral-db-0` pod |
| Onboarding on PostgreSQL | `pg_dump -Fc` in the `armada-onboarding-db-0` pod |
| Onboarding on SQLite | a tar of the onboarding pod's `/app/data` |

`k3s/backup.sh` does all of these into a timestamped local folder; the same commands work on any cluster:

```bash
kubectl -n armada exec -i armada-admiral-0 -c admiral -- \
  sh -c 'read -r T; curl -fsS -H "Authorization: Bearer $T" http://127.0.0.1:7890/api/v1/backup' \
  <<< "$ARMADA_ADMIN_TOKEN" > admiral-backup.zip
kubectl -n armada exec armada-onboarding-db-0 -- pg_dump -U onboarding -d onboarding -Fc > onboarding.pgdump
```

To restore the Admiral from a backup ZIP, `POST /api/v1/restore` it and restart the pod
(`kubectl -n armada delete pod armada-admiral-0`). To restore PostgreSQL, `pg_restore --clean` into the database pod
while the service that uses it is scaled to 0. Volume snapshots (CSI `VolumeSnapshot`) are a good addition where the
storage class supports them; take them with the Admiral scaled to 0 or rely on the SQLite backup above.

## Check a deployment

`scripts/common/smoke-deployment.sh` asks a running deployment what its clients ask: health, the dashboard, sign-in, the
WebSocket, the Harbor link, MCP with and without a token, A2A, the standalone dashboard, the proxy and the portal. It needs
`curl` and `python3`, and its exit status is the number of checks that failed.

```bash
ARMADA_SMOKE_PASSWORD='<admin password>' scripts/common/smoke-deployment.sh \
  --admiral https://admiral.armada.example.com --mcp https://mcp.armada.example.com \
  --dashboard https://dashboard.armada.example.com --proxy https://proxy.armada.example.com \
  --portal https://portal.armada.example.com
```

Before the names have DNS, add `--connect <address of the ingress>:443`, and `--insecure` while the certificate is your own.
Set `ARMADA_SMOKE_ENROLLMENT_CODE` to redeem the code of the Secret too: that uses it up.

When something is missing:

| You see | Why | What to do |
|---|---|---|
| The Admiral or onboarding waits, then ends with `The database cannot be used: ...` | PostgreSQL did not answer within two minutes, or refused the password | Look at the database pod and at its Secret. Kubernetes starts the pod again |
| `Settings are not valid: ARMADA_ONBOARDING_PORT must be a number` | Your own manifest lets Kubernetes add variables for each Service | Set `enableServiceLinks: false` on the pod, as these manifests do |
| `ContainerCreating` for long | A Secret is missing, often `armada-admiral-master-key` | `kubectl -n armada describe pod <name>` names it |

## Validation

- `Services.KubernetesManifests` (Test.Automated): the one-replica rule, no autoscaler on the Admiral, image tags equal
  to `Constants.ProductVersion`, Secrets only in examples with placeholders, every pod non-root with resources and
  probes, the Admiral settings files parse as Admiral settings in hosted split mode. When `kubectl` is on PATH it also
  runs `kubectl kustomize` on `k8s/`, `minikube/`, `k3s/` and the base with both components, and checks the rendered
  output the same way.
- `Services.ReleaseVersion` checks that the image tags in all three folders match the release version, so a version
  bump updates them ([RELEASING.md](RELEASING.md)).
- CI (`.github/workflows/ci.yml`, job `kubernetes-manifests`) renders each folder and validates the result with
  `kubeconform` against the Kubernetes schemas (and the CRD catalog for Traefik and cert-manager resources).
