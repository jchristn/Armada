# Software steward: from an empty Admiral to its first work

It hires a maintainer and a reviewer, finds a test that fails on the first day of a month, has it repaired, and a person lands it. The next wake is quiet.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/software-steward/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada fleet add Maintained
armada vessel add importer https://github.com/OWNER/importer.git --fleet Maintained
armada org apply examples/organizations/software-steward/manifest.yaml --dry-run
armada org apply examples/organizations/software-steward/manifest.yaml --grant-authority --reason "Try Software steward"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. It hires its team

```bash
armada executive say "Steward" "Look after the importer." --follow
```

**What you see.** **Organization**, **Org Chart**: two new people below the Steward, "Hired by Steward".

## 3. It finds something to repair

At its next wake, or at once with `armada order wake ORDER_ID`.

**What you see.** **Missions**: a voyage with a build and a judge stage.

## 4. You land it

**What you see.** **Needs You**: the change. The next wake of "Upkeep" is quiet, and the office of Steward, **Reports**, has one line for each repository.

`armada order list` shows the id to use for `ORDER_ID`.
