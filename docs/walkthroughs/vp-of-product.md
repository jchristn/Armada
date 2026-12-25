# VP of Product: from an empty Admiral to its first work

A stranger reports that the app closes when the cart is empty. The issue is sorted, fixed through all eight stages and landed by a person; then three small changes go to Codex, to the local model and to the writer.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/vp-of-product/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada fleet add Product
armada vessel add storefront https://github.com/OWNER/storefront.git --fleet Product
armada org apply examples/organizations/vp-of-product/manifest.yaml --dry-run
armada org apply examples/organizations/vp-of-product/manifest.yaml --grant-authority --reason "Try VP of Product"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. An issue arrives

The VP wakes, and the Triage Lead sorts the issue.

**What you see.** **Organization**, **Standing Orders**: the order "Issues and pull requests" shows a wake that acted. **Missions**: "Sort issue 7", with its classification and priority.

## 3. You ask for the fix

```bash
armada executive say "VP of Product" "Fix issue 7 properly." --follow
```

**What you see.** **Executives**, VP of Product: the conversation, and under it the voyage it started. Open the voyage to see the stages go by, each with its employee and captain.

## 4. You land it

The Judge stage passed the change, and landing it is yours.

**What you see.** **Needs You**: one card with the change, what the Judge stage said and the choice to land it.

## 5. The director gives out small work

```bash
armada executive say "VP of Product" "Have the small things done as well." --follow
```

The Engineering Director gives one to each engineer. Tasks that could touch the same files wait for each other.

**What you see.** The office of the VP, **Desk**: the team and what each is doing. **Missions**: one mission each on Codex, Mux and Claude Code.

## 6. The weekly brief

On Friday at 15:00 UTC, or at once with `armada order wake ORDER_ID`.

**What you see.** The office of the VP, **Reports**: the brief, with the figures Armada counted itself marked as counted.

`armada order list` shows the id to use for `ORDER_ID`.
