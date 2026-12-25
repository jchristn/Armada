# Chief of staff: from an empty Admiral to its first work

A watcher reports that a page is down. The morning brief names it. Asked to have it fixed, the Chief of Staff says who could, and starts nothing.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/chief-of-staff/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada org apply examples/organizations/watcher/manifest.yaml --reason "Something to read"
armada org apply examples/organizations/chief-of-staff/manifest.yaml --dry-run
armada org apply examples/organizations/chief-of-staff/manifest.yaml --grant-authority --reason "Try Chief of staff"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. Another organization reports

The Watcher files a report that a page is down.

**What you see.** The office of Watcher, **Reports**.

## 3. The brief is there

Each working day at 06:00 UTC (the order "Morning brief"), or at once with `armada order wake ORDER_ID`. Then run `armada brief show`.

**What you see.** The office of Chief of Staff, **Reports**: the brief. The figures Armada counted itself are marked as counted and link to what they count.

## 4. You ask it to act

```bash
armada executive say "Chief of Staff" "Have somebody fix the status page." --follow
```

**What you see.** The conversation: it names who could do it. **Missions** stays empty.

`armada order list` shows the id to use for `ORDER_ID`.
