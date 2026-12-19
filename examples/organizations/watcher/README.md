# Watcher

One agent that looks at one thing on a schedule: a page, a price, a build, a new version. It stays quiet while nothing changes and files a
report when something does.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/watcher.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Watcher | Converse | Looks, compares, reports |

## What it may do without asking you

| Who | What |
|---|---|
| Watcher | Nothing. It reads, keeps its own notes and files reports, which needs no authority |

It starts no missions, writes to nobody else and changes nothing outside its own notes.

## Apply it

It expects nothing else. `--dry-run` shows what would change and changes nothing.

```bash
armada org apply examples/organizations/watcher/manifest.yaml --dry-run
armada org apply examples/organizations/watcher/manifest.yaml --reason "Try Watcher"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one. A small model is enough: its routing accepts the Economy tier.
2. **Tell it what to watch.** It asks until it knows. `--shared` lets it keep a note of what you say; from a private conversation it keeps none.

   ```bash
   armada executive say "Watcher" "Watch https://example.com/status. The line that says All systems operational." --shared --follow
   ```
3. **Let it read the page without you.** Its first look waits in Needs You, because reading a web page is a command of the captain. Allow it
   and remember it for this employee, with the rule `WebFetch(domain:example.com)`. Without a saved rule each look waits for you, and
   a wake in the night ends as Failed.
4. **A page that needs a sign-in, or a system without a page.** Grant it the tools it reads with: the system it should look at. The command and its arguments are those of the server you use. Probe it
   before you grant it.

   ```bash
   armada toolserver add NAME --command COMMAND --effect ReadOnly
   armada toolserver probe NAME
   armada toolserver grant NAME "Watcher"
   ```
5. **The rhythm.** It looks every hour to every day, and chooses in between. Change it under **Standing Orders**.

## The example run

It writes down what a page says, stays quiet while that is the same, reports once when it changes, and does not follow an order it finds on the page. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
