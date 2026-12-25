# Content: from an empty Admiral to its first work

The first draft holds a number that nobody can confirm. The checker finds it, the writer takes it out, and the Editor hands over the text.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/content-marketing/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada org apply examples/organizations/content-marketing/manifest.yaml --dry-run
armada org apply examples/organizations/content-marketing/manifest.yaml --grant-authority --reason "Try Content"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. You ask for an article

```bash
armada executive say "Editor" "Write about our new export for people who leave a spreadsheet behind." --follow
```

The Editor writes a brief, and the writer stores a draft.

**What you see.** **Missions**: the draft. Its artifact opens as text, with its author and version.

## 3. The facts

Each claim is true, false or not confirmed, with its source.

**What you see.** The mission of Fact Checker, with its report.

## 4. The finished text

The report names the artifact and what was taken out.

**What you see.** The office of Editor, **Reports**. Download the artifact from its page.
