# Armada on Kubernetes: the base

This folder is a Kustomize base for the Armada hosted platform on any cluster: the Admiral, the standalone
dashboard, the proxy and the onboarding service, an ingress-nginx `Ingress`, and `NetworkPolicy` objects, all in the
`armada` namespace. [`../minikube`](../minikube/README.md) and [`../k3s`](../k3s/README.md) are overlays of it. The
design (one Admiral replica, storage, WebSockets, secrets, upgrades, backups) is in
[docs/KUBERNETES.md](../docs/KUBERNETES.md).

| Path | What it is |
|---|---|
| `kustomization.yaml` | The base: resources and the generated ConfigMaps (Admiral settings, proxy settings, public URLs, onboarding settings) |
| `namespace.yaml` | The `armada` namespace |
| `admiral/` | StatefulSet (exactly one replica), Services for 7890 (REST, WebSocket, Harbor link) and 7891 (MCP), `settings.json` |
| `dashboard/` | Deployment and Service for `jchristn77/armada-dashboard` (port 8080) |
| `proxy/` | Deployment, Service and `proxysettings.json` for `jchristn77/armada-proxy` (port 7893) |
| `onboarding/` | Deployment, Service, PersistentVolumeClaim and PodDisruptionBudget for `jchristn77/armada-onboarding` (port 7895) |
| `ingress.yaml` | One Ingress, a host per service, WebSocket and one-hour timeouts for ingress-nginx |
| `networkpolicy.yaml` | Who may reach whom (see docs/KUBERNETES.md) |
| `components/postgres/` | Optional: PostgreSQL for the onboarding service, 2 onboarding replicas, autoscaler |
| `components/admiral-postgres/` | Optional: PostgreSQL for the Admiral instead of SQLite |
| `secrets.example.yaml` | Every Secret the manifests reference, with placeholders only |
| `apply.sh`, `apply.bat` | Create the namespace and Secrets, apply, wait for the rollout |

## Use it

1. Write an overlay for your cluster (copy `../k3s/kustomization.yaml` as a start) that sets your hosts in the
   Ingress and your URLs in the `armada-public-urls` ConfigMap. The Admiral
   sends `ARMADA_MCP_PUBLIC_URL` to Harbors as `harbor.advertisedMcpBaseUrl`, so it must be the MCP URL a Harbor can reach,
   and writes `ARMADA_ADMIRAL_PUBLIC_URL` into the Agent Cards of published employees.
2. Copy `secrets.example.yaml` to `secrets.yaml` (git ignores it) and replace every `REPLACE_ME` value. Drop the
   database Secrets for components you do not use, and the payment keys when billing is off. Make `ARMADA_MASTER_KEY` with
   `openssl rand -base64 32` and keep a copy of it apart from your backups
   ([why](../docs/KUBERNETES.md#the-master-key)).
3. Provide the `armada-tls` certificate Secret, or let cert-manager create it (uncomment the annotation in
   `ingress.yaml` or set it in your overlay).
4. Apply:

   ```bash
   ./apply.sh                  # this base
   ./apply.sh ../my-overlay    # or your overlay
   ```

   ```bat
   apply.bat
   ```

5. Sign in to the Admiral (`https://admiral.<your domain>/dashboard`) as `admin@armada` with
   `ARMADA_INITIAL_ADMIN_PASSWORD`. Create a dedicated sysadmin user for the onboarding service and, as that
   user, run `armada token create --kind provisioning`. Put the token in `ARMADA_ONBOARDING_ADMIRAL_TOKEN` in `secrets.yaml`, apply the
   Secret again and restart onboarding: `kubectl -n armada rollout restart deployment/armada-onboarding`.

To see what would be applied: `kubectl kustomize k8s` (or the overlay folder).

## Settings

The Admiral's `settings.json` lives on its volume at `/app/data/settings.json`. An init container writes it from
`admiral/settings.json` on every start (`ARMADA_SETTINGS_SEED_MODE=Always`), filling in the MCP URL and the Admiral's public URL (and, with the
admiral-postgres component, the database password). The ConfigMap is the source of truth: a setting changed in the
dashboard lasts until the next restart. To keep dashboard changes instead, set `ARMADA_SETTINGS_SEED_MODE` to
`IfMissing` on the `seed-settings` init container in your overlay.

The onboarding service takes its settings from `ARMADA_ONBOARDING_*` environment variables: the non-secret ones from
the `armada-onboarding-config` ConfigMap, the secret ones from the `armada-onboarding-secrets` Secret.
