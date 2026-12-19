# VP of Product

A product organization for the repositories of one fleet. The VP reads new issues, decides what is worth doing, starts the work
and reports once a week. A change goes through specification, plan, build, usability review, test, lint, judge and record, each
done by its own employee on the runtime that suits it. You land the change.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/vp-of-product.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| VP of Product | Manage, Converse | Decides, starts work, reports to you |
| Product Lead | Specify | Writes what a change must do |
| Triage Lead | Triage | Sorts issues and pull requests |
| Engineering Director | Manage | Gives single tasks to the engineers |
| Software Architect | Plan | Cuts a change into slices |
| Senior Engineer | Build | Hard and risky work, on Claude Code |
| Engineer | Build | Well described work, on Codex |
| Local Engineer | Build | Small work, on a local model through Mux |
| Technical Writer | Build | The documentation of a change |
| QA Lead | Manage | Looks at what comes back, and why |
| QA Engineer, Lint Engineer | Test, Lint | Tests and style |
| Usability Reviewer | ReviewUsability | Reads a change as a user, on Antigravity |
| Quality Judge | Judge | Passes or sends back, on another login than the engineers |
| Release Engineer | Release | Publishes what you approved, once you let it |

## What it may do without asking you

| Who | What |
|---|---|
| VP of Product | `Dispatch` on the fleet Product, at most 12 unfinished missions |
| VP of Product | `ChoosePipeline`: Reviewed, Tested or FullPipeline |
| VP of Product | `ChooseCaptain`: the runtimes Claude Code, Codex, Mux and Antigravity |
| VP of Product | `Hire` for Build, Test and Judge, at most 4 people |
| VP of Product | `Retune` below it, twice a week at most and only after a trial |
| VP of Product | `OpenPullRequest` on the fleet Product |
| VP of Product | `Land` on the fleet Product by pull request only |
| Engineering Director | `Dispatch` on the fleet Product, at most 4 |

It does not merge past your branch rules, publish, post where strangers read, read other organizations or create
repositories. In a repository that lands by local merge, landing waits for you.

## Apply it

It expects a fleet named Product with your repositories. The first command below shows what would change and changes nothing. `--grant-authority` gives what the table above
lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada fleet add Product
armada vessel add storefront https://github.com/OWNER/storefront.git --fleet Product
armada org apply examples/organizations/vp-of-product/manifest.yaml --dry-run
armada org apply examples/organizations/vp-of-product/manifest.yaml --grant-authority --reason "Try VP of Product"
```

## What you do after applying it, in order

1. **Captains.** The routing asks for Claude Code, Codex, a local model through Mux, and Antigravity. With Claude Code alone, take the
   `routing` out of Engineer, Local Engineer and Usability Reviewer; they wait for their runtime otherwise.

   ```bash
   armada captain add claude-1 --runtime ClaudeCode
   armada captain add codex-1 --runtime Codex
   armada captain add local-1 --runtime Mux --mux-endpoint ENDPOINT
   armada captain add agy-1 --runtime Antigravity
   ```
2. **A second login for the Judge.** It is called `reviews`, so that the one who judges does not use up the allowance of the ones who
   build. Without it, the Judge runs on any captain.

   ```bash
   armada runtime-login add reviews --runtime ClaudeCode
   armada runtime-login sign-in reviews
   armada captain add judge-1 --runtime ClaudeCode --login reviews
   ```
3. **Skills.** Create the skills `Code style`, `Testing standard` and `Documentation standard` with your own rules (dashboard,
   **Configuration**, **Skills**), then apply the manifest again to attach them.
4. **Issues.** Let issues reach it. Create the trigger, then add the address and the secret it prints as a webhook of the repository
   on GitHub (**Settings**, **Webhooks**, content type `application/json`, the events Issues and Pull requests). GitHub must be
   able to reach your Admiral.

   ```bash
   armada order list
   armada trigger create --name storefront-issues --kind GitHub --target StandingOrder --standing-order ORDER_ID --filter OWNER/storefront --events issues,pull_request --authority Dispatch
   ```

   `--authority Dispatch` lets what a stranger wrote lead to a mission without asking you. Leave it out, and each one waits in Needs You.
5. **Publishing, when you want it.** Nobody here may publish. Set up a registry and its key as in
   [PUBLISHING.md](../../../docs/PUBLISHING.md#the-first-release-of-a-repository), then let the Release Engineer publish one package:

   ```bash
   armada authority grant "Release Engineer" Publish --scope Registry=nuget --scope Vessel=storefront
   ```

   To build and publish on your own computer, keep the key on its Harbor; the release then runs there.
6. **Approvals.** Answer what waits in Needs You (`armada inbox`): changes to land, and what it may not do alone.

## The example run

A stranger reports that the app closes when the cart is empty. The issue is sorted, fixed through all eight stages and landed by a person; then three small changes go to Codex, to the local model and to the writer. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
