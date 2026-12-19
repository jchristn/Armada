# Reference organizations

Each directory holds one organization you can apply to your Admiral: `manifest.yaml`, a README that says what it may do and what you do
after applying it, and `scenario.json`, an example run that Armada plays in its tests from an empty Admiral to the end. How a manifest works is
in [ORG_MANIFESTS.md](../../docs/ORG_MANIFESTS.md).

Read the README before you apply one. A manifest asks for the least that does the job, and nobody in it may land, publish, post or create a
repository without you, except the VP of Product, which may land by pull request under your branch rules.

| Organization | What it does | Asks for |
|---|---|---|
| [VP of Product](vp-of-product/README.md) | A product organization for the repositories of one fleet. | Dispatch, ChoosePipeline, ChooseCaptain, Hire, Retune, OpenPullRequest, Land |
| [Product development](product-development/README.md) | A VP of Product and a team of four who build one simple app, a to-do list, from your first sentence to something you can start. | Dispatch, ChoosePipeline |
| [Release engineering](release-engineering/README.md) | A release desk that tells you each working day what has landed and was not released, and which keys end soon. | nothing |
| [Customer support](customer-support/README.md) | A support desk for issues that strangers write. | Dispatch |
| [Site reliability](site-reliability-org/README.md) | An alert wakes the On-call Engineer. | Dispatch, ChoosePipeline |
| [Chief of staff](chief-of-staff/README.md) | One executive that reads what your organizations report and files one brief each working morning: at most three things that need you, what went well, what is late. | ReadAcross |
| [Watcher](watcher/README.md) | One agent that looks at one thing on a schedule: a page, a price, a build, a new version. | nothing |
| [Research team](research-team/README.md) | Ask a question, get one answer with its sources. | Dispatch |
| [Security operations](security-operations/README.md) | An advisory, or the weekly scan, wakes the Security Lead. | Dispatch, ChoosePipeline |
| [Data quality](data-quality/README.md) | Two teams that keep your data right. | Dispatch |
| [Content](content-marketing/README.md) | An editor, a writer and a fact checker. | Dispatch |
| [Finance operations](finance-operations/README.md) | A finance desk that matches invoices, orders and payments every week, explains the differences and asks you for every act. | Dispatch |
| [Software steward](software-steward/README.md) | One executive that starts alone and hires the people it needs to look after repositories you already have: a maintainer, a reviewer and, if work waits, one or two more. | Dispatch, ChoosePipeline, Hire |
| [Software builder](software-builder/README.md) | One executive that starts with a sentence from you. | Dispatch, ChoosePipeline, Hire |

[platform-team.yaml](platform-team.yaml) is a small manifest that shows most fields of the format.

Seven of the executives are also [templates](../../docs/EXECUTIVES.md#creating-an-executive): `armada executive create "Support" --template SupportDesk`
makes the executive alone, with its instructions and without its team or authority.

Product development is an example of Armada's own, and the simplest one to try. For people who know Garrison: its example `gerbil` has no
counterpart here, and only the name of its `product-development` is the same.
