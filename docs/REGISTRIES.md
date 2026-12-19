# Registries

A registry says where packages go. Adding one, and every change to one, takes a tenant admin. The key itself is a secret in the
[vault](VAULT.md); the registry only names it.

```bash
armada secret add nuget-key --kind RegistryKey --expires 30d
armada registry add nuget --kind NuGet --url https://api.nuget.org/v3/index.json --secret nuget-key \
  --vessel my-library --package My.Library --artifact '*.nupkg' --key-reach 'push My.Library only'
armada registry probe nuget --package My.Library --version 1.4.0

armada registry add images --kind Oci --url registry.example.com --secret image-key \
  --vessel my-service --package team/my-service --artifact '*.oci.tar' --brokered true
```

## Kinds

| Kind | The key reaches the tool as | What can be undone |
|---|---|---|
| `NuGet` | `NUGET_API_KEY` | Unlist. The version number is used for good. A key lives at most 30 days |
| `Npm` | `NPM_TOKEN` | Deprecate. The version number is used for good |
| `PyPi` | `TWINE_PASSWORD` | Yank, by hand on PyPI. A file name is used for good |
| `Oci` | `REGISTRY_AUTH` (`user:password`) | Delete the tag. A tag can be moved, so Armada compares the digest |
| `GitHubReleases` | `GH_TOKEN` | Delete the release |
| `VsCodeMarketplace`, `OpenVsx` | `VSCE_PAT`, `OVSX_PAT` | Unpublish, or ask the registry |

An image is pushed for every platform at once from an OCI archive, for example one that
`docker buildx build --platform linux/amd64,linux/arm64 --output type=oci,dest=dist/my-service.oci.tar .` made. The index
goes last, so nobody pulls a half-pushed image. Let the key do no more than push the packages of the registry, and write that in
`--key-reach`: Armada cannot read the reach of a key, and the approval card shows your words.

## When a key expires

A key that nears its end is one `key_expiry` item in Needs You: a notice in the last quarter of its life, and a decision
with a push in its last three days. Replace the value with `armada secret replace`; the grants stay. A key the registry
refused is marked `Suspect` and no release uses it until its value is replaced. Registries that share a secret give one item.

## Asking a registry

`armada registry probe <registry> --package <name> --version <version>` asks what the registry holds, without a key where it can. An employee asks with
`check_published`. Neither changes anything. On a hosted Admiral the address must be a public one.

A registry that answers only with a key is asked by whoever holds it. When the secret lives on a Harbor, that Harbor asks and the
Admiral hears only what the registry said, so the Harbor must be connected and up to date. A hosted Admiral uses no key of its own
here: keep the key on a Harbor. That Harbor then also builds and publishes the release.

How a release uses a registry is in [PUBLISHING.md](PUBLISHING.md).
