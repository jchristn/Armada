# Site reliability: from an empty Admiral to its first work

Payments fail since 02:10. The cause is a setting in the last release; the lead chooses to raise it again, a reviewed fix is landed by a person, and the incident is written up.

What the organization may do, and what you set up for real use, is in [its README](../../examples/organizations/site-reliability-org/README.md). Start with
[a running Admiral and one captain](README.md#before-you-start).

## 1. Apply it

```bash
armada fleet add Production
armada vessel add payments https://github.com/OWNER/payments.git --fleet Production
armada org apply examples/organizations/site-reliability-org/manifest.yaml --dry-run
armada org apply examples/organizations/site-reliability-org/manifest.yaml --grant-authority --reason "Try Site reliability"
armada org tree
```

**What you see.** The preview lists each hire and, at the end, the setup checklist. After the apply, **Organization**, **Org Chart** shows
the people and who reports to whom. The same works from the Org Chart with **Apply a manifest**.

Then work through the checklist and the steps under "What you do after applying it" in the README. The steps below need them.

## 2. An alert arrives

`armada trigger test alerts --payload-file alert.json --fire` sends one by hand.

**What you see.** **Organization**, **Standing Orders**: the order "Answer alerts" with a wake that acted. Open the wake to read what it did.

## 3. A choice goes up

The On-call Engineer asks which way to go, with options and a recommendation. The lead answers.

**What you see.** **Missions**, **Feedback**: the escalation, with who asked, the options, who answered and when it would have gone up by itself.

## 4. The fix is prepared

The Reliability Engineer builds it and the Reliability Reviewer judges it.

**What you see.** **Missions**: the voyage with its two stages. **Needs You**: the change to land.

## 5. The incident is written up

Ask the lead for it once the fix is landed.

```bash
armada executive say "Reliability Lead" "It is landed. Write it up." --follow
```

**What you see.** The office of Reliability Lead, **Reports**: what users saw, the cause, and what prevents it.
