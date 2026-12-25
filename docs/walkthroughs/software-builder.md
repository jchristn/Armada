# Software builder: from an empty Admiral to its first work

From one sentence to a first slice: a person approves the repository, the Builder hires three people, and the slice is built, tested, judged and landed.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/software-builder/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada fleet add Projects
armada org apply examples/organizations/software-builder/manifest.yaml --dry-run
armada org apply examples/organizations/software-builder/manifest.yaml --grant-authority --reason "Try Software builder"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. You say what you want

```bash
armada executive say "Builder" "Build a command that turns a folder of photos into a contact sheet. One page is enough." --follow
```

It answers with what it would build and leave out.

**What you see.** The office of Builder: the conversation.

## 3. You approve the repository

**What you see.** **Needs You**: the card with the account, the name and "private". Afterwards **Vessels** has the repository. Tell the Builder to go on.

## 4. It hires and builds

**What you see.** **Organization**, **Org Chart**: three people below the Builder. **Missions**: the first slice with its three stages.

## 5. You land the slice

**What you see.** **Needs You**: the change. Ask the Builder how to run it.
