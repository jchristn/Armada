# Research team: from an empty Admiral to its first work

A question goes to three researchers on three runtimes. Two agree, one does not; the lead asks about the point and answers with one report.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/research-team/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada org apply examples/organizations/research-team/manifest.yaml --dry-run
armada org apply examples/organizations/research-team/manifest.yaml --grant-authority --reason "Try Research team"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. You ask

```bash
armada executive say "Research Lead" "How many requests a minute does the Example API allow on the free plan?" --follow
```

The lead says back how it reads the question and starts three missions.

**What you see.** The office of Research Lead: the conversation. **Missions**: three research missions on three captains.

## 3. They disagree

The lead asks one of them about the point in question.

**What you see.** The conversation shows the consult, with the question and the answer.

## 4. The answer

Ask the lead for it once the three are done.

One report: the answer, the reasons, the sources with addresses, and what stayed open.

**What you see.** The office of Research Lead, **Reports**. Each researcher's own report is on its mission.
