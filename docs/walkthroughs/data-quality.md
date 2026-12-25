# Data quality: from an empty Admiral to its first work

One store has no orders since the 12th. The finding goes to the other team, the job is repaired and landed, and the next check is quiet.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/data-quality/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada fleet add Data
armada vessel add warehouse https://github.com/OWNER/warehouse.git --fleet Data
armada org apply examples/organizations/data-quality/manifest.yaml --dry-run
armada org apply examples/organizations/data-quality/manifest.yaml --grant-authority --reason "Try Data quality"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. The check fails

Each day at 05:30 UTC (the order "Daily checks"), or at once with `armada order wake ORDER_ID`.

**What you see.** **Missions**: "Checks of the day", with each check, its number and its query.

## 3. The other team takes it

The Data Quality Lead writes to the Data Platform Lead, who gives the repair to the Data Engineer.

**What you see.** **Organization**, **Employees**, Data Platform Lead, **Activity**, **Incoming**: the message. **Missions**: the repair it gave out.

## 4. You land the repair

**What you see.** **Needs You**: the change. The next morning the order "Daily checks" shows a quiet wake.

`armada order list` shows the id to use for `ORDER_ID`.
