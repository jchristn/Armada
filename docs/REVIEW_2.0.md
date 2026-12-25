# Review Armada 2.0

A tour of every 2.0 feature in a made-up company, in about an hour. One command starts a complete Armada of its own: a
small shop called Larkspur, run by a **VP of Product** and its team, with six weeks of history. It never reads or changes
`~/.armada`, and it does not touch an Admiral that already runs.

## Start, stop and start over

```bash
scripts/common/start-review.sh
```

It builds what is missing (the first time takes a few minutes), fills a folder of its own, starts an Admiral and prints
the address, the sign-in and the folder. It needs the .NET 10 SDK, Node.js and git.

| To | Run |
|---|---|
| See the address and the sign-in again | `scripts/common/start-review.sh` |
| Stop it; everything stays | `scripts/common/stop-review.sh` |
| Throw it away and start with fresh data | `scripts/common/reset-review.sh` |

- **Its folder** is `~/armada-review`. Set `ARMADA_REVIEW_DIR` to use another one, with the same value each time.
- **Its ports** are free ones, never 7890 or 7891.
- **Nothing spends tokens.** Stand-ins play the agents: real programs that use Armada's tools like Claude Code or Codex
  do, with prepared answers. Say something they do not know and they list what they understand.
- **To use real models**, run `scripts/common/reset-review.sh --real-captains`. New work then runs on the agent CLIs of
  this computer and the accounts they are signed in to. **This spends tokens.** It holds until the next reset.

Two people can sign in, with the same password: `admin@armada`, who owns the company, and `reviewer@example.com`, a member
without administrator rights. Work the tour as `admin@armada`. It changes data on the way; a reset brings everything back.

### The other clients

- **CLI and terminal UI.** `~/armada-review/armada` is the `armada` command, already signed in to this copy, with its
  settings inside the folder. `~/armada-review/armada status` prints the state, `~/armada-review/armada tui` opens the
  terminal UI. In the steps below, `armada` stands for that command. Do not use your own `armada`: it talks to your own
  Admiral.
- **VS Code.** Build the extension with `./build-vscode.sh`, and install it into a VS Code with folders of its own so that
  yours stays as it is. VS Code opens the checkout in Restricted Mode, where Armada does not run: click **Manage**
  in the bar at the top, then **Trust**. Then run **Armada: Connect** and enter the printed address and sign-in.

  ```bash
  code --user-data-dir ~/armada-review/vscode --extensions-dir ~/armada-review/vscode-ext --install-extension vsix/armada-vscode-2.0.0.vsix
  code --user-data-dir ~/armada-review/vscode --extensions-dir ~/armada-review/vscode-ext ~/armada-review/data/git/checkouts/storefront
  ```

- **Phone.** Run the app in the iOS simulator (see [its README](../src/Armada.Mobile/README.md)) and add the printed
  address as a server. The review Admiral listens on this computer only, so a phone in your hand cannot reach it.

## The tour

Each step names the page by its place in the menu.

### 1. The first look: Dashboard

Open the address and sign in. **Latest briefs** shows what the VP of Product wrote yesterday, and the tiles below say what
the week took from you, how the organization does and which keys expire. A line above every page says that work is frozen;
you get to it in step 3.

Elsewhere: `armada status`. The terminal UI and the phone open on Executives.

### 2. Talk to an executive: Executives

The page opens on the executive you talked to last on this device, and on a first visit on the CEO, the built-in
executive. Choose **VP of Product** at the top left and open **Partial refunds**: a request from support, the proposal,
your yes, and the result. **Who is missing in the team** ends in a proposal to hire somebody, which waits for you.

Click **+ New** and send `Fix issue 7 properly.` The VP starts eight stages: specification, plan, build, usability, tests,
lint, review and notes. They show in the conversation and take about a minute. Then it asks whether the change may land.
Click **Approve**. The last update says that the work is done, and the change is on `main` in
`~/armada-review/data/git/checkouts/storefront`.

Try `Hire somebody for accessibility.` and `Have the small things done.` too.

Elsewhere: in the terminal UI the same conversation is under Executives (`Alt+E` chooses the executive). On the phone it is
the first tab. `armada executive conversations "VP of Product"` lists the conversations. In VS Code they are in the Armada
view.

### 3. What waits for you: Needs You

Nine things wait. Every card says who asks, why it is you, and what happens next.

- **Work is frozen.** One request caused 201 missions and answers, and the limit is 200. Click **Release Freeze**, write
  why and confirm. The line above every page goes away.
- **The hire.** Read the employee that would be hired, then **Approve**. The Accessibility Tester is in the org chart.
- **The dispute.** The Quality Judge and the Engineer disagree about the ledger export. Open it, read both sides, choose
  who is right, say why and click **Decide**. Your decision is final for both.
- **The question.** The Senior Engineer asks whether a refund is possible after 90 days. Choose an answer and send it.

Leave the release for step 10.

Elsewhere: `armada inbox`. In the terminal UI, each card shows the key of each answer. The phone has a tab for it.

### 4. The people: Organization > Org Chart

The VP of Product leads an Engineering Director, a QA Lead and their teams. Each team is a row of cards below its
manager; open the Engineering Director's team with the **+5** under its card, or click **Expand all**. **Needs attention**
marks employees without work in thirty days. Drag the background to pan and use **Fit to window** to see everyone; switch
to **Outline** for an indented list. Click a card to open that employee. Or press the arrow keys to select one and **M**
to see what a move would change; cancel it.

**Export** writes the organization as a file; **Apply a manifest** reads one and shows the difference first. The files of
this one and of thirteen others are in [examples/organizations](../examples/organizations).

Elsewhere: `armada org tree`, and `armada org advice` for what could be better.

### 5. One employee: Organization > Employees > Local Engineer

- **Overview** has the track record: how often its work passed the first review, with the likely range.
- **History** has two revisions and a finished trial that compared them. The new instructions did better, so they stayed.
- **Permissions** says what it may do alone and what it has to ask for.

Open the **Product Lead** next. **Agent Card** is what agents outside Armada see of it.

Elsewhere: `armada employee show "Local Engineer"`. Changing instructions needs the dashboard, the CLI or an executive.

### 6. Who can do what: Organization > Directory and Templates

Search the **Directory** for the duty Judge. **Templates** are the descriptions that a hire can start from.

Elsewhere: `armada directory search --duty Judge`, `armada employee-template list`.

### 7. Work that starts by itself: Organization > Standing Orders

Open **Issues and pull requests** of the VP of Product. It says when the VP wakes next, what woke it before and what came of each wake. Quiet
wakes, where nothing had to be done, are the dots under **Recent wakes**. Click **Wake now**: a wake starts and ends after a few
seconds.

**One-time wakes**, beside Orders, lists what wakes an employee only once. About five minutes after the first start the VP
looks at issue 7 again, because it was asked to in the conversation **Is anybody on issue 7?**, and answers there. Click
**+ One-time wake** to set one yourself, and cancel it while it waits. In any conversation with the VP,
`Look at issue 7 again in 2 minutes.` does the same.

The **Org Chart** says when each employee wakes next. Most are woken by nothing: they work when somebody gives them work. At
**Executives > New**, choose a template to see the standing order it brings, and tick the box to start it.
Left off, the order is a draft on the executive's **Standing Orders** tab: open it and click **Start**.

Elsewhere: `armada order list`, `armada wake list`, `armada employee show "VP of Product"`. The terminal UI and the phone can
pause, resume and wake, and set and cancel a one-time wake.

### 8. Something outside starts work: Organization > Standing Orders > Triggers

Open **storefront issues**, which GitHub would call for each new issue. Click **Test**. **Preview** says what the sample
event would do and does nothing. **Fire it for real** wakes the VP, which wants to have the issue sorted. It may not start work by
itself, so its request waits in **Needs You**.

Elsewhere: `armada trigger list`.

### 9. Everything one request caused: Activity > Lineages

Set **Show** to **Open** and open the lineage with 8 missions and 14 answers. It shows who worked when, who handed what to whom,
how close it is to its limits, three findings of the reviewers and the question that went up. Click a finding to see what
was wrong, the answer and the check.

Elsewhere: `armada lineage list` and `armada finding list`. On the phone the findings open inside the lineage. In VS Code,
findings about the open folder are in the **Problems** panel: open `~/armada-review/data/git/checkouts/checkout-api` for the
one in dispute.

### 10. A release: Delivery > Releases

Open **Release of design-kit**. The Release Lead proposes 2.4.0 and says why, what changed, where it goes and what
cannot be undone. Click **Approve 2.4.0 and publish**, then enter the password. In about a minute the steps turn green: the
package is built, tested, published to a feed in the review folder, and tagged. Then the two repositories that use it,
**storefront** and **help-center**, get the new version. The page follows along by itself.

The release of 2.3.0 below it is what a finished one looks like.

Elsewhere: `armada release list`. In the terminal UI and on the phone, approve it in Needs You.

### 11. Where packages go: Delivery > Registries

**Team feed** is a folder on this computer. No step of the tour publishes anywhere else.

Elsewhere: `armada registry list`.

### 12. Keys without showing them: Settings > Security > Vault

Everybody sees the names, and only an administrator sees a value. **design-kit-feed** expires soon. Click **Show** on
**payments-sandbox**, give a reason and the password: the value is there for 30 seconds, and Armada notes who looked and
why. **Who receives a secret** says that the Senior Engineer gets this one, until when, and what does not protect it.

Elsewhere: `armada secret list`. The editor never shows a value.

### 13. Agents outside Armada: Organization > Peers

**Northlight Logistics** is a company whose agents may ask the Product Lead. Open it for its limits. Below is
**Translator**, an employee that runs at another company. Its address is made up, so sending it a task fails with a clear
message.

To play an outside agent yourself, open **Directory** and click **Try it** on the Product Lead. Ask
`When does the design kit 2.4.0 ship?` The answer comes back over the same address that others use.

Elsewhere: `armada a2a tasks`. The server side is in Settings > Integrations > Outside Agents.

### 14. What it costs you and what you get: Insights

Walk the tabs. **Overview** answers five questions in words. **Attention** counts what people had to do for each shipped
change, **People** compares employees, **Wakes** says whether standing orders are worth it, and **Capacity** where
the allowance went. A number comes with its count and its likely range, and Insights says so when a difference means nothing.

Elsewhere: the terminal UI has all tabs. The phone shows the week on Needs You and Organization.

### 15. What stops a runaway: Settings > Security > Guards

**Freezes** has the one that you released. **Limits** says how far one request may go, **Limits reached** lists what
happened, and **Budgets** holds one for a month. Click **Freeze work**, freeze everything, look at any page, then release it.

Elsewhere: `armada guard show`, `armada freeze list`.

### 16. What agents did: Activity > Agent Acts

Every act, and whether a permission allowed it, a person approved it or it was refused.

Elsewhere: `armada audit agents`.

### 17. What they learned and made: an employee's notes, and artifacts

On the page of the **VP of Product**, **Activity > Memory** has the notes that it keeps from one conversation to the next. The
lineage of step 9 has `partial-refunds.md` under **Artifacts**: a result that is not code. Click it to read it here.

Elsewhere: `armada employee memory list "VP of Product"`, `armada artifact list`.

### 18. What reaches you: Settings > Integrations > Notifications

Decisions are pushed at once and notices wait for the next brief. The sample address that Armada tells is made up.

### 19. The same company as a member

Sign out, and sign in as `reviewer@example.com`. The setup wizard opens, as for anybody who starts with nothing of their
own; look through it and click **Skip Setup**. The member sees the organization and the names in the Vault. The work, the
requests and the values are not theirs, and they cannot release a freeze.

### 20. In the terminal

Run `armada tui`. `Ctrl+K` goes anywhere, `?` explains the keys of a screen, and `Ctrl+Q` leaves. Answer something in Needs
You and see it change in the browser at the same moment. Some answers, the first one for example, ask for the password.

## After the tour: have an app built

This needs real models, so it spends tokens, and the stand-ins cannot do it. Start over with
`scripts/common/reset-review.sh --real-captains`, run `~/armada-review/armada login`, apply
[Product development](../examples/organizations/product-development/README.md#apply-it) with the commands of its page, and tell
the **To-do VP**: `Build the to-do app that REQUEST.md describes.`

## When something is wrong

- **The address does not open.** Run `scripts/common/start-review.sh` again: it says whether it runs. Its log is
  `~/armada-review/admiral.log`.
- **A stand-in says that it does not understand.** It knows only the requests that it lists.
- **You changed too much.** `scripts/common/reset-review.sh`, about a minute.
