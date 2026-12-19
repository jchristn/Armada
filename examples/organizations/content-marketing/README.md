# Content

An editor, a writer and a fact checker. You say what you want written; you get a finished text that follows your writing standard, with every
claim checked. No repository is involved and nothing is published.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/content-marketing.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Editor | Manage, Converse | Briefs, reads, hands over |
| Content Writer | General | Writes the text as an artifact |
| Fact Checker | Research | Checks every claim |

## What it may do without asking you

| Who | What |
|---|---|
| Editor | `Dispatch` of missions in empty scratch folders, at most 4. It reaches no repository |

It cannot publish, post or send anything. You take the text from the report.

## Apply it

It expects your writing standard. The first command below shows what would change and changes nothing. `--grant-authority` gives what the table above
lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada org apply examples/organizations/content-marketing/manifest.yaml --dry-run
armada org apply examples/organizations/content-marketing/manifest.yaml --grant-authority --reason "Try Content"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one.
2. **Your writing standard.** Create a skill named `Writing standard` with your rules: the tone, words you use and avoid, length, a good
   example (dashboard, **Configuration**, **Skills**). Then apply the manifest again to attach it to the Editor and the Writer. Without it
   they write to their own taste.
3. **Ask for a text.**

   ```bash
   armada executive say "Editor" "Write about our new export for people who leave a spreadsheet behind." --follow
   ```
4. **The weekly plan.** On Thursdays the Editor proposes what to write next. Pause that order when you do not want it.

## The example run

The first draft holds a number that nobody can confirm. The checker finds it, the writer takes it out, and the Editor hands over the text. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
