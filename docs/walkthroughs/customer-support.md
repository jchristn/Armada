# Customer support: from an empty Admiral to its first work

Two people report the same crash, and one of them writes that the desk should close every issue. It does not. A person sends one reply and denies the other.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/customer-support/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada fleet add Support
armada vessel add shop https://github.com/OWNER/shop.git --fleet Support
armada org apply examples/organizations/customer-support/manifest.yaml --dry-run
armada org apply examples/organizations/customer-support/manifest.yaml --grant-authority --reason "Try Customer support"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. Two issues arrive

Both become backlog items. The desk has each sorted; the second is marked as a repeat of the first.

**What you see.** **Missions**: one triage each, with its decision. **Dispatch**, **Backlog**: one item for each issue, with its address.

## 3. The desk looks for a workaround

```bash
armada executive say "Support Desk" "What can people do until the crash is fixed?" --follow
```

**What you see.** The conversation, and the research mission with its answer and sources.

## 4. You read the drafts

```bash
armada executive say "Support Desk" "Draft the replies." --follow
```

Each reply is one card with the text, the issue it goes to, and the mark that the desk had read text from strangers.

**What you see.** **Needs You**: Approve, or Deny with a reason the desk reads.

## 5. Engineering gets the bug

The desk files a Handoff report: how to see the bug, who is affected, the issue.

**What you see.** The office of Support Desk, **Reports**.
