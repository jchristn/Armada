# Armada on k3s

The Armada hosted platform on a small self-hosted [k3s](https://k3s.io) cluster; one node is enough. This overlay uses
the [`../k8s`](../k8s/README.md) base with the `local-path` storage class, Traefik (the ingress controller k3s
installs) instead of ingress-nginx, and PostgreSQL for the onboarding service with two onboarding replicas
(`../k8s/components/postgres`). The Admiral stays on SQLite with exactly one replica. Background is in
[docs/KUBERNETES.md](../docs/KUBERNETES.md).

The scripts are `.sh` only: k3s runs on Linux, and an operator runs them on the node or on a Linux or macOS machine
with `kubectl` access. They use `kubectl`, or `k3s kubectl` on a node without a separate kubectl.

| File | What it is |
|---|---|
| `kustomization.yaml` | The overlay: image tags, hosts, public URLs, Traefik annotations, storage class |
| `traefik.yaml` | A Traefik `ServersTransport` for long-lived backend connections |
| `traefik-config.yaml` | Traefik entrypoint timeouts (a k3s `HelmChartConfig`, applied by install.sh) |
| `cluster-issuer.example.yaml` | Optional cert-manager `ClusterIssuer` for Let's Encrypt |
| `secrets.example.yaml` | The Secrets this overlay needs, placeholders only |
| `install.sh` | Apply the Traefik timeouts, namespace, Secrets and overlay; wait for the rollout |
| `upgrade.sh` | Back up, change the image tags, apply, wait |
| `backup.sh` | Back up the Admiral and onboarding data to a local folder |

## One-node setup

1. A Linux machine with 4 CPUs, 8 GB of memory and 50 GB of disk, ports 80 and 443 reachable from your users and
   their Harbors. Install k3s:

   ```bash
   curl -sfL https://get.k3s.io | sh -
   sudo k3s kubectl get nodes
   ```

   To run kubectl as yourself, copy `/etc/rancher/k3s/k3s.yaml` to `~/.kube/config` (owned by you, mode 600).
   k3s enforces NetworkPolicies with its built-in controller, so the policies in the base take effect.

2. DNS: point five names at the node's public address, for example with one wildcard record
   `*.armada.example.com`:

   | Host | Serves |
   |---|---|
   | `admiral.armada.example.com` | Admiral REST, its dashboard, the WebSocket (`/ws`) and the Harbor link |
   | `mcp.armada.example.com` | Admiral MCP |
   | `dashboard.armada.example.com` | Standalone dashboard |
   | `proxy.armada.example.com` | Armada.Proxy |
   | `portal.armada.example.com` | Onboarding portal and API |

3. Edit `kustomization.yaml`: replace `armada.example.com` with your domain in the Ingress patch (hosts and TLS list)
   and in the `armada-public-urls` literals.

4. TLS, one of:
   - cert-manager: install it, copy `cluster-issuer.example.yaml` to `cluster-issuer.yaml`, set your email,
     `kubectl apply -f cluster-issuer.yaml`, and add `cert-manager.io/cluster-issuer: letsencrypt` to the Ingress
     annotations in `kustomization.yaml`. cert-manager fills the `armada-tls` Secret.
   - Your own certificate covering the five names:
     `kubectl -n armada create secret tls armada-tls --cert=fullchain.pem --key=privkey.pem`
     (create the namespace first with `kubectl apply -f ../k8s/namespace.yaml`).

5. Secrets: `cp secrets.example.yaml secrets.yaml` (git ignores it) and replace every `REPLACE_ME` value except
   `ARMADA_ONBOARDING_ADMIRAL_TOKEN`, which needs a running Admiral. Use the same password in `POSTGRES_PASSWORD` and
   in the connection string. Make `ARMADA_MASTER_KEY` with `openssl rand -base64 32` and keep a copy of it apart from the
   backups ([why](../docs/KUBERNETES.md#the-master-key)). Delete the payment lines when billing is off.

6. Install:

   ```bash
   ./install.sh
   ```

   It applies `traefik-config.yaml` (skip with `--skip-traefik-config` if you manage Traefik yourself), the namespace,
   the Secrets and the overlay, then waits for the rollout.

7. Sign in at `https://admiral.<your domain>/dashboard` as `admin@armada` with `ARMADA_INITIAL_ADMIN_PASSWORD`.
   Create a sysadmin user for the onboarding service, sign in as it, run `armada token create --kind provisioning`, put
   the token in `ARMADA_ONBOARDING_ADMIRAL_TOKEN` in `secrets.yaml`, and run `./install.sh` again, then
   `kubectl -n armada rollout restart deployment/armada-onboarding`.

8. Check it from outside with `scripts/common/smoke-deployment.sh` ([how](../docs/KUBERNETES.md#check-a-deployment)).

## The Harbor link URL

The Admiral runs in hosted mode: missions run only on Harbors, which dial out to it over a WebSocket. In each
Harbor's settings:

| Harbor setting | Value |
|---|---|
| `ServerLinkUrl` | `wss://admiral.<your domain>/v1.0/harbor/connect` |
| `AccessKey` | the credential from `armada token create --kind harbor --harbor <HarborId>`, created by the user whose missions the Harbor runs |

Captains on the Harbor call the Admiral's MCP server at `ARMADA_MCP_PUBLIC_URL`
(`https://mcp.<your domain>/mcp`), which the Admiral sends to the Harbor as `harbor.advertisedMcpBaseUrl`.

## Long-lived connections

Traefik passes WebSocket upgrades on its own. Two settings keep idle connections open: `traefik.yaml` (a
`ServersTransport` named on every Armada Service, Traefik to the pods) and `traefik-config.yaml` (entrypoint
timeouts, clients to Traefik). If you already have a `HelmChartConfig` named `traefik` in `kube-system`, merge the
arguments from `traefik-config.yaml` into it instead of applying it.

## Upgrade

```bash
./upgrade.sh v2.0.1
```

It stops when the Secret `armada-admiral-master-key` is missing, which an installation from before 2.0.0 does not have. Then
it runs backup.sh, sets `newTag` for the four images in `kustomization.yaml`, applies and waits. The Admiral stops
before its replacement starts; the new Admiral copies its SQLite database under `/app/data/backups` and runs the
schema migrations at startup, which can take a few minutes on a large database. Commit the changed
`kustomization.yaml` in your copy. `--skip-backup` skips the backup.

## Back up

```bash
ARMADA_ADMIN_TOKEN=<admin bearer token> ./backup.sh            # to k3s/backups/<UTC time>
./backup.sh /srv/backups/armada
```

With `ARMADA_ADMIN_TOKEN` the Admiral backup is its own consistent snapshot (`GET /api/v1/backup`: the database and
`settings.json`); without it, a tar of the live `db/` folder and `settings.json`. The onboarding database is dumped
with `pg_dump` (a tar of its data folder when it runs on SQLite). Restoring is described in docs/KUBERNETES.md.
Backups hold password hashes, settings and encrypted secrets: keep them as secrets, off the node. They do not hold the master
key, which you keep elsewhere.
