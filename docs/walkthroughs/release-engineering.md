# Release engineering: from an empty Admiral to its first work

A library has one feature that was not released. A person starts release 1.1.0 and approves it; it goes to two local registries once each, and the repository that uses it gets its update.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/release-engineering/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada fleet add Product
armada vessel add my-library https://github.com/OWNER/my-library.git --fleet Product
armada vessel add my-app https://github.com/OWNER/my-app.git --fleet Product
armada org apply examples/organizations/release-engineering/manifest.yaml --dry-run
armada org apply examples/organizations/release-engineering/manifest.yaml --reason "Try Release engineering"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. The desk says what waits

Each working day at 07:00 UTC (the order "What waits to ship"), or at once with `armada order wake ORDER_ID`.

**What you see.** The office of Release Desk, **Reports**: what landed since the last version, the number it would choose, and the command.

## 3. You start the release

```bash
armada release start my-library
armada release status RELEASE_ID
```

**What you see.** **Delivery**, **Releases**, the release: its stages, and a wait for you at the version.

## 4. You approve the number

The card says what changed and what will be published where. Approving it asks for your password again.

**What you see.** **Needs You**: the version card. After it, the release shows build, verify and publish, and each package with its hash.

## 5. The others follow

Repositories that use the package get a change with the new version. Nothing of theirs is released.

**What you see.** The release names each repository that uses it and how far its update is. A repository that lands by pull request has one to review.

`armada order list` shows the id to use for `ORDER_ID`.
