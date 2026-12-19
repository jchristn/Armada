# Product development

A VP of Product who manages one simple app from start to end, with four people who plan, build, test and review. You talk to the VP
alone. The example app is a to-do list where people sign in with an email and a password. You land each piece.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with, [start](start) is what the repository begins with, and [work](work) is what the captains commit in that run. [The walkthrough](../../../docs/walkthroughs/product-development.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| To-do VP | Manage, Converse | Writes down what will be built, starts the work, tells you how to start the result |
| To-do Planner | Manage, Plan | Cuts the app into two or three small pieces |
| To-do Builder | Build | Builds one piece at a time |
| To-do Tester | Test | Tests it, also for what must not happen |
| To-do Reviewer | Judge | Passes a piece or sends it back |

## What it may do without asking you

| Who | What |
|---|---|
| To-do VP | `Dispatch` on the fleet To-do, at most 3 unfinished missions |
| To-do VP | `ChoosePipeline`: Tested, so every piece is tested and reviewed |

It may not land, publish, hire or create a repository.

## Apply it

It expects a fleet named To-do with a repository for the app. These commands make a new one on this computer. `--dry-run` shows what would
change and changes nothing. `--grant-authority` gives what the table above lists and asks for your password; leave it out, and each item
waits on the checklist with its own command.

```bash
cp -R examples/organizations/product-development/start ~/todo-start
git -C ~/todo-start init -b main
git -C ~/todo-start add -A
git -C ~/todo-start commit -m "What I want"
git clone --bare ~/todo-start ~/todo-app.git
armada fleet add To-do
armada vessel add todo-app ~/todo-app.git --fleet To-do
armada org apply examples/organizations/product-development/manifest.yaml --dry-run
armada org apply examples/organizations/product-development/manifest.yaml --grant-authority --reason "Try Product development"
```

## What you do after applying it, in order

1. **Have a captain.** `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one. The
   computer it runs on needs [Node.js](https://nodejs.org) 20 or later.
2. **Say what you want.** What the app should do is in `REQUEST.md` of the repository. Change it first if you want something else.

   ```bash
   armada executive say "To-do VP" "Build the to-do app that REQUEST.md describes." --follow
   ```
3. **Land each piece** from Needs You (`armada inbox`). The next one starts after it.
4. **Start the app.** It prints the address to open.

   ```bash
   git clone ~/todo-app.git ~/todo-app
   cd ~/todo-app
   npm start
   ```
5. **Ask for a change**, for example "Let me press Enter to save an edit." It goes the same way.

## The example run

The VP has the app planned as two pieces, accounts and the list, each built, tested, reviewed and landed by a person before the next starts; then one small change goes the same way. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations` with the real files of the app, which also checks that no guard trips, that the app's own tests pass and that nobody reaches the to-do of somebody else.

A real model writes an app of its own. To try the one of the example without Armada, copy its pieces over each other:

```bash
mkdir ~/todo-example
for piece in 1-accounts 2-todos 3-enter; do
  cp -R examples/organizations/product-development/work/$piece/build/. examples/organizations/product-development/work/$piece/test/. ~/todo-example
done
cd ~/todo-example
npm start
```

To take it all back: `armada org revert` with the id the apply printed.
