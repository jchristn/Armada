# Finance operations: from an empty Admiral to its first work

41 of 42 invoices match. One names a new bank account. The desk asks, a person decides to call the supplier first, and the report says so.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/finance-operations/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada org apply examples/organizations/finance-operations/manifest.yaml --dry-run
armada org apply examples/organizations/finance-operations/manifest.yaml --grant-authority --reason "Try Finance operations"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. The week is matched

On Monday at 05:00 UTC (the order "Weekly match"), or at once with `armada order wake ORDER_ID`.

**What you see.** **Missions**: "Match week 50", with what matched and what is left over.

## 3. It asks you

The question has the options, the one it recommends, the amount and the record.

**What you see.** **Needs You**: the question. Your answer goes back to the desk.

## 4. The decision is on record

**What you see.** The office of Finance Lead, **Reports**. **Activity**, **Agent Acts**: every act and who allowed it.

`armada order list` shows the id to use for `ORDER_ID`.
