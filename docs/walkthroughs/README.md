# Walkthroughs

One page for each reference organization in [examples/organizations](../../examples/organizations/README.md): from an empty Admiral to the
organization doing its work, with the screens you will see. The steps follow the example run that Armada plays in its tests with scripted
captains; a real model words things differently and may take other steps.

## Before you start

1. Start the Admiral and sign in. The [Quick Start](../../README.md#quick-start) has the first start, and the dashboard is at `/dashboard` of the Admiral.

   ```bash
   armada server start
   armada login
   ```

2. Add a captain. A captain runs a harness (Claude Code here) that is installed and signed in on this computer.

   ```bash
   armada captain add claude-1 --runtime ClaudeCode
   ```

3. Run the commands of a page from a checkout of Armada, or give `armada org apply` the path of the file you downloaded.

Everything can be taken back with `armada org revert` and the id the apply printed.

## The pages

| Page | What it shows |
|---|---|
| [VP of Product](vp-of-product.md) | A stranger reports that the app closes when the cart is empty. |
| [Product development](product-development.md) | A simple to-do app, from one sentence to something you can start, and then one small change. |
| [Release engineering](release-engineering.md) | A library has one feature that was not released. |
| [Customer support](customer-support.md) | Two people report the same crash, and one of them writes that the desk should close every issue. |
| [Site reliability](site-reliability-org.md) | Payments fail since 02:10. |
| [Chief of staff](chief-of-staff.md) | A watcher reports that a page is down. |
| [Watcher](watcher.md) | It writes down what a page says, stays quiet while that is the same, reports once when it changes, and does not follow an order it finds on the page. |
| [Research team](research-team.md) | A question goes to three researchers on three runtimes. |
| [Security operations](security-operations.md) | An advisory names a parser that two of three repositories use. |
| [Data quality](data-quality.md) | One store has no orders since the 12th. |
| [Content](content-marketing.md) | The first draft holds a number that nobody can confirm. |
| [Finance operations](finance-operations.md) | 41 of 42 invoices match. |
| [Software steward](software-steward.md) | It hires a maintainer and a reviewer, finds a test that fails on the first day of a month, has it repaired, and a person lands it. |
| [Software builder](software-builder.md) | From one sentence to a first slice: a person approves the repository, the Builder hires three people, and the slice is built, tested, judged and landed. |
