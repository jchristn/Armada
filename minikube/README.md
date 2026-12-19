# Armada on minikube

A local copy of the Armada hosted platform (Admiral, dashboard, proxy, onboarding service) for development and
testing. This overlay uses the [`../k8s`](../k8s/README.md) base with one onboarding replica on SQLite, smaller
resource requests, plain HTTP hosts under `armada.test`, and `imagePullPolicy: Never` so the images built from this
checkout are used. Background is in [docs/KUBERNETES.md](../docs/KUBERNETES.md).

## Requirements

- [minikube](https://minikube.sigs.k8s.io/docs/start/) and `kubectl` on PATH.
- About 6 GB of memory and 4 CPUs for the minikube node (`MINIKUBE_MEMORY`, `MINIKUBE_CPUS` change them). With the
  docker driver, Docker itself must have at least that much memory.

## Start

```bash
cd minikube
./start.sh            # first run: creates secrets.yaml from secrets.example.yaml and stops
# edit secrets.yaml: set ARMADA_INITIAL_ADMIN_PASSWORD, ARMADA_PROXY_PASSWORD, and ARMADA_MASTER_KEY (openssl rand -base64 32)
./start.sh            # starts minikube, builds the images into it, applies, waits, prints the URLs
```

On Windows run `start.bat`, `stop.bat`, `reset.bat` and `urls.bat` the same way.

start.sh uses the minikube profile `armada` (`MINIKUBE_PROFILE`), enables the `ingress` addon, and starts the node
with the Calico CNI so the NetworkPolicies are enforced (`MINIKUBE_CNI` changes it). It builds the four images with
`minikube image build`, tagged with the release tag of the base manifests. `--load` loads images you already built in
Docker instead, and `--skip-images` uses what is in minikube. With less than 6 GB for the node, build the images in
Docker and use `--load`: a build inside a 4 GB node filled its memory and did not finish in our run.

| Script | Does |
|---|---|
| `start.sh` / `start.bat` | Start or reuse the profile, build images, create the Secrets, apply, wait, print URLs |
| `stop.sh` / `stop.bat` | Stop the profile; data is kept |
| `reset.sh` / `reset.bat` | Delete the `armada` namespace with its volumes (`--yes` skips the question, `--delete-cluster` also deletes the profile) |
| `urls.sh` / `urls.bat` | Print the URLs, the hosts-file line, and the Harbor settings |

## Reach it

Add the line urls.sh prints to your hosts file (`/etc/hosts`, or `C:\Windows\System32\drivers\etc\hosts`):

```
<minikube ip> admiral.armada.test mcp.armada.test dashboard.armada.test proxy.armada.test portal.armada.test
```

With the docker driver on macOS or Windows the node IP is not reachable from the host. Run `minikube -p armada tunnel`
in another terminal (it asks for your password to bind port 80) and use `127.0.0.1` in the hosts line instead.

| | URL |
|---|---|
| Admiral and its dashboard | `http://admiral.armada.test/dashboard` |
| MCP | `http://mcp.armada.test/mcp` |
| Standalone dashboard | `http://dashboard.armada.test/dashboard/` |
| Onboarding portal | `http://portal.armada.test/` |
| Proxy | `http://proxy.armada.test/` |

Sign in to the Admiral as `admin@armada` with the password from `secrets.yaml`.

To check all of it at once, run `scripts/common/smoke-deployment.sh`
([how](../docs/KUBERNETES.md#check-a-deployment)).

## Connect the onboarding service

The onboarding service calls the Admiral with a sysadmin bearer token, which exists only after the Admiral's first
start. Sign in to the Admiral, create a user for the onboarding service with sysadmin rights, sign in as it, run
`armada token create --kind provisioning`, and put the token in `ARMADA_ONBOARDING_ADMIRAL_TOKEN` in `secrets.yaml`. Then:

```bash
kubectl --context armada apply -f secrets.yaml
kubectl --context armada -n armada rollout restart deployment/armada-onboarding
```

## Connect a Harbor on this machine

The Admiral runs in hosted mode, so missions run only on Harbors. In the Harbor app's settings:

| Harbor setting | Value |
|---|---|
| `ServerLinkUrl` | `ws://admiral.armada.test/v1.0/harbor/connect` |
| `AccessKey` | the credential from `armada token create --kind harbor --harbor <HarborId>`, created by the user whose missions the Harbor runs |

The Admiral tells the Harbor to give captains `http://mcp.armada.test/mcp` as the MCP URL (the overlay sets
`ARMADA_MCP_PUBLIC_URL`), which works because the hosts-file line is on the same machine.

Without the ingress (for example when `minikube tunnel` is not an option), forward the ports and use loopback:

```bash
kubectl --context armada -n armada port-forward svc/armada-admiral 7890:7890 7891:7891
```

Then set `ServerLinkUrl` to `ws://127.0.0.1:7890/v1.0/harbor/connect`, change `ARMADA_MCP_PUBLIC_URL` in
`kustomization.yaml` to `http://127.0.0.1:7891/mcp`, and run start.sh again.

## Point the mobile app at it

A phone cannot resolve `armada.test`. Forward the Admiral's port on all interfaces of this machine:

```bash
kubectl --context armada -n armada port-forward --address 0.0.0.0 svc/armada-admiral 7890:7890
```

In the app, set the server to `http://<this machine's LAN address>:7890` and sign in. The phone and this machine must
be on the same network, and the machine's firewall must allow port 7890. Plain HTTP is for local testing only; the
app may require you to allow it.

## Reset

`./reset.sh` deletes the namespace and its volumes (Admiral database, onboarding database, logs). `./start.sh`
starts fresh afterwards. `./reset.sh --delete-cluster` removes the minikube profile too.
