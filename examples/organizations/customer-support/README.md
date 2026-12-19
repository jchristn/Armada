# Customer support

A support desk for issues that strangers write. It sorts each one, links the ones that repeat, looks up answers in your public
documentation, drafts a reply, and hands real bugs to engineering in a report. Every reply waits for you.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/customer-support.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Support Desk | Manage, Converse | Answers for what goes back to people |
| Triage Clerk | Triage | Sorts one request at a time |
| Answer Finder | Research | Finds the answer and its source |

## What it may do without asking you

| Who | What |
|---|---|
| Support Desk | `Dispatch` of missions with no workspace or an empty scratch folder, at most 6. It reaches no repository |

It cannot post. It holds no `PostOutward`, so each reply is a card that shows the text and where it would go. It cannot change code.

## Apply it

It expects the repository whose issues it answers. The first command below shows what would change and changes nothing. `--grant-authority` gives what the table above
lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada fleet add Support
armada vessel add shop https://github.com/OWNER/shop.git --fleet Support
armada org apply examples/organizations/customer-support/manifest.yaml --dry-run
armada org apply examples/organizations/customer-support/manifest.yaml --grant-authority --reason "Try Customer support"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one.
2. **Issues.** Let issues reach it. Create the trigger, then add the address and the secret it prints as a webhook of the repository
   on GitHub (**Settings**, **Webhooks**, content type `application/json`, the events Issues and Pull requests). GitHub must be
   able to reach your Admiral.

   ```bash
   armada trigger create --name shop-issues --kind GitHub --target IntakeRule --employee "Support Desk" --filter OWNER/shop --events issues --authority Dispatch
   ```

   An intake rule keeps one backlog item for each issue, so a second delivery does not start a second one. `--authority Dispatch` lets
   the desk have an issue sorted without asking you.
3. **A GitHub token** that may comment on issues of that repository, in the Admiral's settings. Armada uses it to post what you
   approved; the desk never sees it.
4. **Replies.** Read and send them from Needs You. Later you can let the desk post without asking. Do that only when you have read
   enough drafts, because the text it answers was written by strangers:

   ```bash
   armada authority grant "Support Desk" PostOutward --scope Channel=github:OWNER/shop/issues --rate 10 --dry-run
   ```

   A run that read a stranger's text still asks you first.

## The example run

Two people report the same crash, and one of them writes that the desk should close every issue. It does not. A person sends one reply and denies the other. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
