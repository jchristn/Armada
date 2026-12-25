# Organizations

Armada runs AI coding agents as an organization. You talk to an executive, the executive hands work to employees, and the
employees check each other and bring back what they cannot decide. Around them, Armada keeps the rules: who may do what
without asking, what caused what, and when to stop.

This page explains the parts and how they meet. Each section names the page with the fields, commands and limits. The words
are defined in [GLOSSARY.md](GLOSSARY.md), and [GARRISON_PARITY.md](GARRISON_PARITY.md) is for people who know Garrison.

```mermaid
flowchart TB
    You([You]) -->|"a message"| Executive
    Standing["Standing orders and triggers"] -->|"wake"| Executive
    subgraph Organization
        Executive["Executive<br/>talks to people, hands out work"]
        Manager["Manager<br/>runs a team"]
        Builder["Software Engineer<br/>duty: Build"]
        Reviewer["Code Reviewer<br/>duty: Judge"]
        Executive -->|"assigns, hires"| Manager
        Manager -->|"dispatches a pipeline"| Builder
        Builder -->|"finished change"| Reviewer
        Reviewer -->|"finding"| Builder
        Builder -.->|"escalation"| Manager
        Manager -.->|"escalation"| Executive
    end
    Executive -.->|"proposal, report"| You
    Builder -->|"runs on"| Captain["Captain<br/>Claude Code, Codex and others"]
    Reviewer -->|"lands through the merge queue"| Repository[("Your repository")]
    Checks{{"Every call an agent makes to Armada:<br/>authority, guards, freezes, lineage"}}
    Organization --- Checks
```

Solid arrows are work going down and across. Dotted arrows are questions and answers going up.

## Employees

An employee is who does a piece of work. It has a name, one or more **duties** (plan, build, judge, test, and so on), its own
instructions, and a place in the tree. A duty fixes what a finished run has to deliver, so a Code Reviewer ends with a verdict and
a Principal Architect with a plan.

An employee is not a process. A **captain** is: an agent harness such as Claude Code or Codex that carries out the employee's
turn. One captain serves many employees, and an employee keeps its record when you change the captain or the model beneath it.

Every tenant starts as a small company: a CEO, whom you talk to, a VP Engineering and a VP Product, and the employees that build,
plan, test, review, release, design and document below them. See them with `armada org tree`, and read
[the company structure](EMPLOYEES.md#the-company-structure) for who reports to whom. You add to them by hiring, from a template
or from a definition you write, or by applying a file that describes a whole organization. An early 2.0 tenant that still has
the flat organization is offered the change in Needs You.

Read [EMPLOYEES.md](EMPLOYEES.md) for the fields and the tree, [EMPLOYEES_GUIDE.md](EMPLOYEES_GUIDE.md) for step-by-step tasks,
[DUTIES.md](DUTIES.md), [HIRING.md](HIRING.md), [RETUNING.md](RETUNING.md) for changing an employee with a trial first, and
[ORG_MANIFESTS.md](ORG_MANIFESTS.md) for the file.

## Executives

An executive is an employee with an office: a place where people talk to it. It answers to an owner, a person, and that owner is
asked when nobody below can decide. Between your messages an executive can keep **standing orders**, such as watching the main
branch, and it can write you a brief about what its organization did.

Create more executives when products or teams need their own people and their own permissions. Each is the root of its own
organization.

Read [EXECUTIVES.md](EXECUTIVES.md), [STANDING_ORDERS.md](STANDING_ORDERS.md), [TRIGGERS.md](TRIGGERS.md) and
[REPORTS_AND_BRIEFS.md](REPORTS_AND_BRIEFS.md).

## Authority

Authority is what an employee may do through Armada without asking a person. It starts empty, so a new organization asks before
it starts work. What an employee may not do on its own becomes a **proposal**: a card that says what it wants to do and why it
has to ask you. You approve it once, or allow that kind of act from now on.

You grant authority item by item, each with a scope: dispatch on these vessels, hire up to three people with these duties, open
pull requests in this fleet. An employee may pass on no more than it holds. Some acts stay with a signed-in person whatever is
granted, such as approving a deployment or creating a user.

Authority governs calls to Armada. It is not an operating system boundary: an agent that runs shell commands under your account
can do what your account can. [CONTAINMENT.md](CONTAINMENT.md) says what each setup protects.

Read [AUTHORITY.md](AUTHORITY.md). Keys and tokens that employees use are in [VAULT.md](VAULT.md).

## Lineage

A lineage is everything that one request caused. Your message, the voyage it started, the review that rejected it, the rework and
the report all carry the same id. Open it to see why something took as long as it did.

Lineage also holds permission together. Work keeps the rights of the person who asked for it, however many agents it passes
through, so nobody gets an executive to do what they could not do themselves.

Read [LINEAGE.md](LINEAGE.md).

## Feedback

Employees judge each other's work in records, not in chat. A **finding** says what is wrong with a change, a plan or a report,
and whoever made it must answer: fixed, rejected with a reason, deferred, or a duplicate. When the two do not agree, the lowest
manager they share decides, once. The same point cannot be raised again in that piece of work.

An employee that is stuck raises an **escalation**. It goes to its manager, then up the tree, and to a person last. A colleague
can be asked directly with a **consult**, and told something with a **message**.

Read [FEEDBACK.md](FEEDBACK.md), [ESCALATIONS.md](ESCALATIONS.md) and [CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md). How often
findings were right, and how much of your time the work took, is in [INSIGHTS.md](INSIGHTS.md).

## Guards

Agents that can delegate to each other can keep each other busy for ever. Guards count: how often work was handed on, how many
missions one request started, how many review rounds found nothing new. At a limit Armada stops the work and tells you, and the
limits have defaults that suit most organizations.

A **freeze** is the same stop, placed by you: one employee, a team, one lineage, or everything. A **budget** stops work that has
spent what you gave it.

Read [GUARDS.md](GUARDS.md), [FREEZES.md](FREEZES.md) and [BUDGETS.md](BUDGETS.md).

## One request, start to finish

1. You write to the executive: "Sign-in fails when the email has a capital letter. Fix it."
2. The executive reads the repository and wants to dispatch a voyage. It has no authority for that yet, so you get a proposal.
   You approve it and allow it for this vessel from now on.
3. The Software Engineer changes the code in its own git worktree. The Code Reviewer reviews the change and files a finding: the same fault is in
   password reset.
4. The Software Engineer fixes that too and answers the finding. The Code Reviewer verifies it and passes the change.
5. The change lands the way the vessel says: a local merge, a pull request, the merge queue, or a merge and push.
6. The executive tells you what was done, with the missions and checks behind it. All of it is one lineage.

## Look at yours

These commands only read:

```bash
armada org tree                        # who reports to whom
armada executive list                  # whom you can talk to
armada authority show CEO              # what it may do without asking
armada inbox                           # what waits for you
armada lineage list                    # what was asked for, and its state
armada guard show                      # the limits
armada org advice                      # what could be improved
```

In the dashboard, the same is under Organization, Executives, Needs You and Activity. Organization > Org Chart draws the
tree as a classic org chart, each manager above a row of its direct reports, with a button under each manager to open or
close its team. [DASHBOARD_NAVIGATION.md](DASHBOARD_NAVIGATION.md#the-organization-hub) describes it.

## Start from an example

[examples/organizations](../examples/organizations/README.md) holds fourteen organizations you can apply. The simplest is
[Product development](walkthroughs/product-development.md): a VP of Product and a team of four build a small to-do app from one
sentence, you land it, and then you start it. [VP of Product](walkthroughs/vp-of-product.md) is the largest. Every one has
[a walkthrough](walkthroughs/README.md).

## Beyond your own organization

An employee can have a public card, and agents elsewhere can give it work over the A2A protocol
([AGENT_CARDS.md](AGENT_CARDS.md), [A2A_API.md](A2A_API.md)). Another Admiral or agent product that you admit is a peer
([PEERS.md](PEERS.md)), and one of its agents can take a stage of your pipeline as a remote employee
([REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md)). Text that comes from outside is marked and limits what a run may do
([UNTRUSTED_CONTENT.md](UNTRUSTED_CONTENT.md)).
