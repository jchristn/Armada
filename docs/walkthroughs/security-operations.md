# Security operations: from an empty Admiral to its first work

An advisory names a parser that two of three repositories use. Both get the same fix, and the third gets none.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/security-operations/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada fleet add Product
armada vessel add api https://github.com/OWNER/api.git --fleet Product
armada vessel add web https://github.com/OWNER/web.git --fleet Product
armada org apply examples/organizations/security-operations/manifest.yaml --dry-run
armada org apply examples/organizations/security-operations/manifest.yaml --grant-authority --reason "Try Security operations"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. An advisory arrives

The analyst reads which repositories use the version.

**What you see.** **Missions**: the analysis, with its answer and the advisory as source.

## 3. The same fix in each

One voyage for each affected repository, built and reviewed.

**What you see.** **Missions**: two voyages with the same title and two repositories.

## 4. You land each one

**What you see.** **Needs You**: one card for each repository.

## 5. The scan is quiet

The weekly scan (Tuesday at 04:00 UTC) finds nothing new and ends as Quiet.

**What you see.** **Organization**, **Standing Orders**, "Weekly scan". The office of Security Lead, **Reports**: the advisory, closed.
