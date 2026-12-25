# Usage Cost (Weathertop)

Armada can show what recorded token usage would cost at each provider's published API rates. The rates come from
[Weathertop](https://weathertop.info), an MIT open source service that publishes AI provider rate cards. The
integration is **on by default** against the public instance at `https://weathertop.info`. Turn it off
(`Weathertop.Enabled` false) for an Admiral that must make no outbound request; while it is off, Armada makes no
request to Weathertop and the usage responses carry no cost (the cost fields are null).

## What is sent, and what is not

- Armada downloads rate cards with **GET** requests only: `GET /v1/rates?include_deprecated=true` on start and then every
  `RefreshIntervalMinutes`, and `GET /v1/providers/{provider}/models/{model}/history` the first time a record older
  than a model's current rate needs pricing.
- Armada **never** sends usage, token counts, timestamps, or the model ids from your records to Weathertop. Weathertop
  also offers `POST /v1/estimates`; Armada does not use it. Cost is computed on the Admiral, in `decimal`, from the
  cached rate cards.
- The request carries a generic `User-Agent: Armada-Admiral` and nothing that identifies the installation.

## Turning it off or pointing it elsewhere

Dashboard: **Settings > Server**, section **Usage Cost (Weathertop)**: clear **Show usage cost** to turn it off, or keep
it checked and change the URL (for example to a local Weathertop container), **Save Weathertop Settings**, then
**Test connection**. The change applies immediately, without a restart. An Admiral upgraded from an earlier release, or a settings
file without a `weathertop` block, gets the default: on, against the public instance.

Settings file (`settings.json`, or `docker/armada/armada.json` in Docker):

```json
"weathertop": {
  "enabled": true,
  "baseUrl": "https://weathertop.info",
  "refreshIntervalMinutes": 60,
  "requestTimeoutSeconds": 15
}
```

| Setting | Default | Rules |
|---|---|---|
| `Weathertop.Enabled` | `true` | Off makes no request and holds no rates. |
| `Weathertop.BaseUrl` | `https://weathertop.info` | Absolute http or https URL without a query; a trailing slash is removed; blank restores the default. An invalid value is a 400 on `PUT /api/v1/settings`. |
| `Weathertop.RefreshIntervalMinutes` | `60` | Clamped to 5..10080. |
| `Weathertop.RequestTimeoutSeconds` | `15` | Clamped to 1..120. |

REST: `PUT /api/v1/settings` with `{"Weathertop":{"Enabled":true}}` (the group is replaced; omitted members take their
defaults). Enabling starts fetching, disabling stops and clears the cached rates, and a `BaseUrl` change drops the cache
and refetches from the new URL.

A failed refresh keeps the last good rates (state `Stale`) and is retried after at most five minutes. Before the first
successful refresh the state is `Pending` (or `Error` when the first attempt failed) and nothing is priced.

To run Weathertop yourself, see [DOCKER.md](DOCKER.md#optional-weathertop-rate-cards).

## How a record is priced

Each `TokenUsageRecord` is priced on its own, at the rate in effect on its UTC day, before any aggregation. So the
`(other)` model bucket, a time bucket and a provider total are each the sum of their records at each record's own rate.

### Token counts to Weathertop dimensions

The runtimes record counts this way (see `TokenUsageCapture` and `ChatTurnTelemetryRecorder`): `InputTokens` includes
cache reads (Claude Code reports input as input plus cache read plus cache creation; Codex's `cached_input_tokens` is
part of `input_tokens`), `CachedTokens` is the cache-read part of the input, and `OutputTokens` is the output
(reasoning included).

| Armada count | Weathertop dimension |
|---|---|
| `InputTokens - CachedTokens` (uncached input) | `input_tokens` |
| `CachedTokens`, capped at `InputTokens` (cache reads) | `cache_read_tokens`; a model with no cache-read price bills cached input at `input_tokens` |
| `OutputTokens` | `output_tokens` |

Known approximations, documented rather than guessed around:

- Claude Code's cache-creation (cache write) tokens are not recorded separately, so they are priced at the base input
  rate rather than the higher `cache_write_tokens` rate. Costs for cache-heavy Claude sessions are slightly low.
- Standard prices only: long-context tiers (`tiers[].above_input_tokens`) and batch or regional variants are not
  applied, because a record is a whole mission or turn, not one request.
- A count that needs a price the model's rate card lacks (for example output on an embedding model) leaves the record
  unpriced.

### Provider

The record's `Provider` wins, with aliases (`claude` is anthropic, `chatgpt` and `codex` are openai, `gemini` is
google). A recorded provider Weathertop does not list (a local model server, for example) stays unpriced. Without a
recorded provider, the provider is inferred from the model family (`ModelFamily.FromModel`: claude, opus, sonnet and
haiku are anthropic; gpt, o-series, codex and chatgpt are openai; gemini is google; grok is xai), then from the vendor
runtime (ClaudeCode is anthropic, Codex is openai, Gemini is google). An Ollama-style `name:tag` model id is never
inferred.

### Model id matching

Recorded ids are harness ids such as `claude-sonnet-4-5-20250929`, `opus`, `claude-opus-5-5[1m]` or `gpt-5-codex`.
Rules, in order (first match wins):

1. **Exact**: equal ignoring case.
2. **Normalized**: lower case, trimmed, a provider prefix (`anthropic/`) removed, a trailing bracketed suffix (`[1m]`)
   removed, a trailing `@...` suffix removed, a trailing date suffix (`-20250929` or `-2025-09-29`) removed; then
   compared again with dots between digits written as dashes (`claude-sonnet-4.5` is `claude-sonnet-4-5`).
3. **Alias**: a bare Claude family word (`opus`, `sonnet`, `haiku`, or any `w` with catalog ids `claude-w-N`) is the
   newest non-deprecated `claude-w-N` model (versions compared number by number). This is what the alias names today,
   so an older record that ran an older model of the family is priced at today's model.
4. **Prefix**: the longest catalog id the normalized id extends with `-`, when no extra segment names a price tier
   (`mini`, `nano`, `lite`, `pro`, `max`, `flash`, `fast`, `turbo`, `plus`, `ultra`, `large`, `medium`, `small`,
   `light`). So `gpt-5-codex` is priced as `gpt-5`, but `gpt-5-codex-mini` is not priced.

Anything else is unpriced. A price is never guessed, and an unpriced record is never counted as zero.

### Rate in effect on the record's day

A rate version applies from `effective_from` (inclusive; null means no lower bound) to `effective_to` (exclusive;
null means still in effect). When a record's day is before the current version, the model's history is fetched once
and cached; until it is available the record is unpriced (`NoRateForDate`), never priced at today's rate.

### Reported cost versus the estimate

When a harness reported its own cost in USD (`ReportedCost` with `CostCurrency` USD), that cost is the displayed cost
of the record; the estimate is still computed and summed into `EstimatedCost`. `ReportedCost` is never overwritten. A
cost reported in another currency is not converted; the record then displays the estimate.

### Subscription logins

A captain on a subscription runtime login (for example Claude Max or ChatGPT Plus) does not pay per token. The UI
therefore labels the estimate **API-equivalent cost** everywhere, with a tooltip that says it is what the usage would
cost at the provider's published API rates, a comparison rather than a bill, instead of guessing per row.

## JSON contract

REST bodies are PascalCase (the dashboard camelizes them). Every field below is null while pricing is off.

`UsageCost` (the `Cost` object):

| Field | Type | Meaning |
|---|---|---|
| `Amount` | decimal? | Displayed USD cost: reported USD where present, otherwise the estimate. Null when nothing was priced. |
| `ReportedAmount` | decimal? | Sum of harness-reported USD costs, or null. |
| `Currency` | string | Always `USD`. |
| `Basis` | string? | `Reported`, `Estimated`, `Mixed`, or null when `Amount` is null. |
| `RecordCount`, `PricedRecordCount`, `UnpricedRecordCount`, `ReportedRecordCount` | int | Record counts. |
| `PricedTokens`, `UnpricedTokens` | long | Total tokens of priced and unpriced records. |
| `Coverage` | double | Priced tokens over all tokens, 0 to 1. |
| `Partial` | bool | True when any record is unpriced (the amount is a lower bound). |
| `UnpricedModels` | string[]? | Window totals only: unpriced model ids, most tokens first, at most 20. |

Where the fields appear:

| Response | Cost fields |
|---|---|
| `GET /api/v1/token-usage/summary` (`TokenUsageSummaryResult`) and `token_usage_summary` | `EstimatedCost`, `Cost`, `CostByProvider` (`UsageProviderCost[]`: `Provider`, token counts, `EstimatedCost`, `Cost`; unresolved providers are `unknown`), `Pricing` |
| Each `Buckets[]` item and its `Models[]` / `OtherModels`, each `ByModel[]` item and `OtherModels` | `EstimatedCost`, `Cost` |
| `GET /api/v1/usage/series` (`UsageSeriesResult`) | `Pricing`; each `Series[]` item and each `Points[]` item: `EstimatedCost`, `Cost` (series totals also set `UnpricedModels`) |
| `GET /api/v1/usage/missions` (`UsageMissionResult`) | `Pricing`; each row: `EstimatedCost`, `Cost`. With pricing on, `sortBy=cost` sorts by `Cost.Amount`. |

`EstimatedCost` is the API-equivalent estimate of every record that could be priced from the rate cards (including
records that also reported a cost). `Pricing` (`UsagePricingAttribution`) is `Source` (`Weathertop`), `SourceUrl`
(the base URL), `State` (`Pending`, `Ready`, `Stale`, `Error`), `RetrievedUtc` and `AsOf`.

Amounts are rounded to 6 decimal places.

## Status

`GET /api/v1/usage/pricing` (authenticated), the `get_usage_pricing_status` MCP tool, and
`ArmadaClient.Usage.GetPricingStatusAsync()` return `UsagePricingStatus`: `Enabled`, `BaseUrl`, `State` (`Disabled`,
`Pending`, `Ready`, `Stale`, `Error`), `RefreshIntervalMinutes`, `LastAttemptUtc`, `LastSuccessUtc`, `LastError`,
`AsOf`, `ProviderCount`, `ModelCount`, `HistoryModelCount`.

`POST /api/v1/usage/pricing/refresh` (administrators only; `ArmadaClient.Usage.RefreshPricingAsync()`) fetches the rate
cards now when enabled and returns the status. It is the dashboard's **Test connection**. While disabled it makes no
request and returns the `Disabled` status.

## Dashboard

- **Activity, Token Usage**: a cost tile next to the token totals (flagged **Partial** when some usage could not be
  priced), and an **API-equivalent cost** card with cost by provider and by model, the unpriced models, and
  "Prices from Weathertop, refreshed ..." with a link to the rate source. While off, a one-line note points
  administrators to the server settings.
- **Activity, Captain Usage**, mission drilldown: the Cost column shows the displayed cost, tagged **Reported** or
  **API-equivalent**, with the page total.
- **Settings > Server**: the **Usage Cost (Weathertop)** section with the status readout and **Test connection**.

## Other clients

All clients read the same fields and use the same labels and catalog strings. None of them prices anything itself.

- **TUI** (`armada tui`): Activity, **Token Usage** adds an **API-equivalent cost** totals card (flagged **Partial**)
  and a cost panel with "Prices from Weathertop ... refreshed ..." (flagged **[Stale]**), the basis and partial notes
  with the unpriced models, and cost by provider and by model. While off, a one-line note points administrators to
  Server settings. **Server settings** has the **Usage Cost (Weathertop)** section (show usage cost, URL, refresh
  interval, timeout, status, **Test connection**). Administrators can edit it; it is read-only through Armada.Proxy.
  The TUI has no mission usage list, so it has no per-mission cost column.
- **Mobile**: Activity, **Token Usage** shows the same cost tile and card. While off, it shows the one-line hint, with
  a link to Server settings for administrators. **Server settings** has the **Usage Cost (Weathertop)** section for
  global administrators. The app has no mission usage drilldown.
- **VS Code extension**: embedded dashboard pages (Token Usage, the Captain Usage drilldown, Server settings) render
  the dashboard views above. With native pages, **Activity Charts** shows the window cost, attribution, notes and cost
  by provider and by model, and the 7-day **Token Usage** list shows each model's cost. **Server Settings** has the
  **Usage Cost (Weathertop)** form and **Test connection** (administrators) and **Weathertop status**, which Captain
  Usage also offers.
- **SDK** (`Armada.Client`): the cost fields on the usage results, `SettingsData.Weathertop`, and
  `client.Usage.GetPricingStatusAsync()` / `RefreshPricingAsync()`.

## By employee, subtree, lineage and login

[Insights](INSIGHTS.md) adds the same cost up by who spent it:

```bash
armada usage --by employee --range 30d
armada usage --by subtree
armada usage --by lineage --csv usage.csv
```

`--by` is `employee`, `subtree`, `executive`, `lineage` or `login`. The rollup prices a day with the rate cards of that day. Tokens with
no known price are never counted as free: they are listed as unpriced tokens, and a row with nothing but such tokens shows its cost
as unavailable. Cost is always marked as an estimate, because a subscription does not bill it.
