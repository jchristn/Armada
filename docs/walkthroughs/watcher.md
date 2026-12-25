# Watcher: from an empty Admiral to its first work

It writes down what a page says, stays quiet while that is the same, reports once when it changes, and does not follow an order it finds on the page.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/watcher/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada org apply examples/organizations/watcher/manifest.yaml --dry-run
armada org apply examples/organizations/watcher/manifest.yaml --reason "Try Watcher"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. You tell it what to watch

```bash
armada executive say "Watcher" "Watch https://example.com/pricing and tell me when the price of the Team plan changes." --follow
```

It looks once and writes down what it saw.

**What you see.** The page of the employee Watcher, **Activity**, **Memory**: the note "last-seen".

## 3. Nothing changes

The wakes end as Quiet.

**What you see.** **Organization**, **Standing Orders**, "Look again": a row of dots, one for each quiet wake, and when it wakes next.

## 4. Something changes

It files one report with what was, what is, and the address.

**What you see.** The office of Watcher, **Reports**, and the desk shows it.
