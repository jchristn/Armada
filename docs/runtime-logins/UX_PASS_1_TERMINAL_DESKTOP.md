# UX pass 1: terminal and desktop surfaces (ML-14.1 to ML-14.6)

Requirements conformance pass for the 1.6.0 runtime login surfaces outside the dashboard and mobile app: the TUI
(`armada tui`), the Helm CLI (`armada ...`), the Harbor desktop app and the VS Code extension. The dashboard and mobile
pass is recorded separately. All captures use example accounts only (`personal@example.com`,
`foundation@example.org`, `work@example.net`, `codex-a@example.com`); no real account appears anywhere.

Severity: **S1** blocks release, **S2** must fix, **S3** should fix, **S4** polish.

## What was viewed and what was only reviewed

| Surface | How it was checked | Evidence |
|---|---|---|
| TUI | **Viewed.** Text renderings from the test host at 80x24 and 120x40 (Logins list, login page, sign-in panel, captain form and its login picker, Dispatch target selector in Lowest usage and Login modes with the live preview, Account Limits by login); persona priority editor and pipeline stage target at 160x48; mission Captain Selection panel at 180x60. Checked for wrapping, cut accounts, alignment and markers that read without color. | [ux-pass-1/tui](ux-pass-1/tui) (`Tui.UxCaptures` with `ARMADA_TUI_UX_DIR`) |
| Helm | **Viewed.** Table and `--json` output of `runtime-login list`, `show`, `sign-in`, `drain`, `pipeline stage-target` and an unknown-login error, at the harness console width (80 columns). | [ux-pass-1/helm](ux-pass-1/helm) (`Services.HelmRuntimeLogins` `ux_capture_outputs` with `ARMADA_HELM_UX_DIR`) |
| Harbor | **Viewed headless.** Avalonia.Headless with Skia rendered the real `StatusWindow` Logins tab in six states (populated, empty, Admiral unavailable, scanning, scan error, action results) at the minimum 720x520 and at 1400x900, light and dark. Not viewed: native Windows, macOS and Linux windows, the native tray menu and tooltip, the host-default sign-in confirm dialog, terminal launch, keyboard Tab order. | [ux-pass-1/harbor](ux-pass-1/harbor) |
| VS Code | **Reviewed only.** Unit tests of tree items, pickers, native form markup and role gating; no Extension Development Host session was run and `npm run test:integration` was not run. | `src/Armada.VSCode/test/unit/logins.test.ts` |
| Planning Dispatch From Session target | **Reviewed only** (below the fold in the test host); covered by `Tui.Ops.Planning` `transcript_live`. | test |

## Findings

| ID | Sev | Surface | Steps | Expected | Actual (before) | Evidence | Status |
|---|---|---|---|---|---|---|---|
| UX1-T1 | S2 | TUI settings | Settings > Server; look for runtime login settings | Every `RuntimeLogins` setting, including `VerificationEnabled`, `RenewalEnabled`, `AdmiralOpensSignInTerminal`, and `UsageSelection.ApiKeyWindowHours`, with the server's ranges | No section; TUI parity `settings.runtimeLogins` planned, `--check` failed | `scripts/tui/generate-parity-manifest.py --check` | Fixed: Runtime Logins section and API key spend window; `Tui.System.Server` `runtime_logins_load_and_save`, `runtime_logins_validation`; parity 748 entries, none planned |
| UX1-T2 | S2 | TUI, all locales | Switch the TUI to `de` or `ja`; open Captains > Logins | Login, target and settings text translated | About 140 new strings shown in English in all eight locales | `Tui.RuntimeLogins` `strings_translated` | Fixed: phrases added to the shared catalog (only new keys) for es, zh-Hans, zh-Hant, yue-Hant, ja, de, fr, it |
| UX1-T3 | S3 | TUI Logins list | Open Captains > Logins with N logins | One list call carries usage | One `GET .../usage` per row (N+1) for bars and captain counts | `RuntimeLoginsScreen.FetchPageAsync` | Fixed: `includeUsage=true`; captain count from one captain list; `list_120x40` asserts no per-row usage reads |
| UX1-T4 | S3 | TUI captain form | Edit a bound captain, choose Host default login, save | Unbind through the SDK | Raw `PUT` through `SendRawAsync` with a private request class | `CaptainForm.UpdateAsync` | Fixed: `CaptainsClient.ClearLoginAsync`; class removed; `Tui.Build.Captains` |
| UX1-T5 | S2 | TUI Planning | Dispatch From Session with a target | Target selector, `CaptainTarget` sent | No selector; the note said to use Open In Dispatch | `PlanningDispatchPanel` | Fixed: selector added; `Tui.Ops.Planning` asserts `CaptainTarget` |
| UX1-T6 | S2 | TUI Logins | Find a login already on a host | Discover and adopt, as on the dashboard and Helm | No discover or adopt in the TUI | `RuntimeLoginsScreen` | Fixed: `d` discovers on the Admiral or a Harbor, picks a candidate, names it, adopts (adopt verifies); `discover_and_adopt` |
| UX1-T7 | S3 | TUI login page | Login whose host can open a terminal | Open sign-in terminal action | No action; `CanOpenTerminal` ignored | `RuntimeLoginScreen` | Fixed: `t` action when `CanOpenTerminal`; sign-in panel says so; `detail_open_terminal_when_host_can` |
| UX1-T8 | S3 | TUI target preview | Choose Lowest usage of runtime | Says how many captains match and how many can run now | Counts missing | `CaptainTargetSelector.Describe` | Fixed: "2 of 3 matching captains can run it now" from `CandidateCount`/`EligibleCount`; `Tui.UxCaptures` |
| UX1-T9 | S3 | TUI | Target selector, login picker, login page header and overview | Human-readable labels | Raw enums: `ClaudeCode`, `SignedIn`, header `SignedOut`/`Inactive`, mode `ConfigDirectory`, platform `MacOs`, renewal outcome, window `five_hour` | captures before the fix | Fixed: words everywhere; `text_helpers`, `login_detail_*` assert no raw enum |
| UX1-T10 | S3 | TUI target selector | Any of runtime with the Model field blank | No model sent | `Model: ""` sent | `CaptainTargetSelector.Build` | Fixed: blank model is null; `Tui.Ops.Planning` asserts it |
| UX1-T11 | S4 | TUI drain | Drain a login | Uses `Idle` and `RunningMissionCount` | Counted `RunningMissionIds` only | `RuntimeLoginForms.Drain` | Fixed |
| UX1-T12 | S2 | Helm | Pin a pipeline stage to a login from the CLI | A command | Helm had no pipeline commands, so stage targets had no CLI | ML-8.2 note | Fixed: `armada pipeline stage-target <pipeline> [order] [--captain|--login|--runtime|--model|--strategy|--strict|--no-strict|--clear]` (GET, then PUT `Stages`); `pipeline_stage_target_set_and_clear` |
| UX1-T13 | S3 | Helm | Open a sign-in terminal from the CLI | `armada runtime-login open-terminal <login>` | Missing; `sign-in` did not mention it | REST `open-terminal` | Fixed; refused case prints the reason and the command and exits 1; `open_terminal_reports_outcome` |
| UX1-T14 | S3 | Helm list | `armada runtime-login list` in an 80-column terminal | Rows whole, usage shown | Name, runtime and host wrapped mid-word ("person/al", "Admira/l"); no usage at all | [helm/runtime-login-list.txt](ux-pass-1/helm/runtime-login-list.txt) | Fixed: four no-wrap columns (name over harness, account over host, status over last check, used 5h / week) from `includeUsage`; IDs stay in `--json` |
| UX1-T15 | S3 | TUI, Helm, Harbor | Compare a status across surfaces (ML-14.5) | Same words as the dashboard | TUI `Unverified`/`Unreachable`/`Error`, Helm `Error`, Harbor `Unreachable`/`Error`; dashboard `Not verified`/`Host unreachable`/`Check failed` | `runtimeLogins.ts` | Fixed in TUI, Helm and Harbor (and HARBOR.md, TUI.md) |
| UX1-T16 | S4 | Helm | `show`, `sign-in`, target echo | Harness and platform in words | `ClaudeCode`, `(MacOs)` | [helm/runtime-login-show.txt](ux-pass-1/helm/runtime-login-show.txt) | Fixed (also `add`, `discover`) |
| UX1-T17 | S4 | Helm drain | Drain a busy login | Count and IDs | IDs only | [helm/runtime-login-drain.txt](ux-pass-1/helm/runtime-login-drain.txt) | Fixed |
| UX1-T18 | S3 | TUI target selector | 80x24 Dispatch, choose Lowest usage, then the runtime | Preview visible and whole | At 80x24 the preview was below the fold while editing; at 120x40 the sentence was cut after "(62%" | [tui/dispatch-target-lowest-usage-120x40.txt](ux-pass-1/tui/dispatch-target-lowest-usage-120x40.txt) | Fixed: preview sits under Target, three rows |
| UX1-T19 | S3 | TUI captain form | Edit a captain, change Credential Harbor | The field that filters the login picker is next to it and described truthfully | Credential Harbor was 14 rows below Runtime login, and its hint said it "does not change mission placement" although it is the launch host for logins | [tui/captain-form-login-80x24.txt](ux-pass-1/tui/captain-form-login-80x24.txt) | Fixed: moved above Runtime login, hint rewritten |
| UX1-T20 | S4 | TUI Account Limits | Activity > Account Limits | `5-hour`, `Weekly` | `five_hour`, `seven_day` | [tui/usage-limits-by-login-80x24.txt](ux-pass-1/tui/usage-limits-by-login-80x24.txt) | Fixed |
| UX1-T21 | S4 | TUI, Helm drain | Drain result with IDs but a zero count | Correct count | "0 mission(s) still running: msn_1, msn_2" | helm capture | Fixed: larger of the count and the IDs |
| UX1-T22 | S4 | TUI Logins list | 80x24 | Both usage bars and the captain count | Weekly bar and captain count drop at 80 columns (5-hour stays; `c` restores) | [tui/logins-list-80x24.txt](ux-pass-1/tui/logins-list-80x24.txt) | Remaining. Recommend a compact "5h/wk" column below 100 columns (pass 2, ML-15.5) |
| UX1-T23 | S4 | TUI Logins list | A Host unreachable login | Whole status word | The 14-cell Status column cuts "! Host unreachable" (all other words fit); widening it drops the captain count at 120x40 | `RuntimeLoginsScreen` | Remaining. Recommend a narrower Name weight or a shorter list-only word |
| UX1-T24 | S4 | Helm | `list`, `show` for a Harbor login | Harbor name | Harbor ID (`on hbr_mac`); the TUI shows the name | helm captures | Remaining. Recommend `HostName` on list rows (as `RuntimeLoginSummary` has) so Helm needs no extra call |
| UX1-T25 | S4 | Helm `--json` | `runtime-login list --json` | The server's body | Helm re-serializes and prints nulls, including the input-only `"apiKey": null` | [helm/runtime-login-list-json.txt](ux-pass-1/helm/runtime-login-list-json.txt) | Remaining. Recommend writing the response body as received |
| UX1-T26 | S4 | TUI terminology | Mission Captain Selection vs target selector | One name for the strategy | "Most remaining allowance" on the selection panel, "Lowest usage" in the selector and persona form | [tui/mission-selection-panel-180x60.txt](ux-pass-1/tui/mission-selection-panel-180x60.txt) | Remaining. Recommend one label set in `UsageSelectionText` for every surface |
| UX1-T27 | S4 | TUI forms | Target and Credential Harbor hints at 80 and 120 columns | Readable hint | One-row hints end in "..." | captures | Remaining. Recommend two-row hints for these fields |
| UX1-T28 | S4 | TUI captain form | Pick a login | No repetition | The hint repeats the account already in the label ("+ Signed in  personal@example.com") | [tui/captain-form-login-80x24.txt](ux-pass-1/tui/captain-form-login-80x24.txt) | Remaining. Recommend status and host only |
| UX1-T40 | S3 | VS Code nav | `npm test` | Captains pages match the dashboard hub tabs | Logins was a separate redirect route; the nav test failed at baseline (210/211) | `navLayout.ts` | Fixed: Logins is the `?tab=logins` hub tab; 211/211 then 218/218 |
| UX1-T41 | S2 | VS Code dispatch forms | Fill Dispatch Mission or Voyage | Live preview while filling | Preview ran only after submit, after the mission existed | `opsCommands.ts` | Fixed: debounced (400 ms) "Who would run it" line, `role=status`, `aria-live=polite` |
| UX1-T42 | S3 | VS Code target section | Change the target mode | Only the fields the mode needs | All six fields in every mode | form markup test | Fixed: `showWhen` |
| UX1-T43 | S2 | VS Code roles | Connect as a viewer, open a login | No Verify, sign-in, import, key, drain, edit, delete | All offered | viewer test | Fixed: `adminOnly`, `writeAdminOnly`, role from `whoami` |
| UX1-T44 | S2 | VS Code | Discover and adopt | Commands | None | test | Fixed: "Discover Runtime Logins on a Host..." |
| UX1-T45 | S2 | VS Code | Open sign-in terminal | Action when `CanOpenTerminal` | None | test | Fixed |
| UX1-T46 | S3 | VS Code drain | Drain | Idle or running count; a way back | Raw JSON page, no reactivate | test | Fixed: `RunningMissionCount`, Reactivate action |
| UX1-T47 | S3 | VS Code login rows | Logins tree | Usage on the row | Needed Show Usage per row | test | Fixed: `includeUsage`, "62% left", ", stale" |
| UX1-T48 | S3 | VS Code preview text | Preview a target | Plain words and counts | Raw codes such as "(LoginSignedOut)" | test | Fixed: counts and advice, including `LoginInactive` |
| UX1-T49 | S3 | VS Code blocked missions | Mission held by `LoginInactive` or `HarborLacksRuntimeLogins` | A path to fix it | None | test | Fixed: Open Logins or Open Harbors action |
| UX1-T50 | S3 | VS Code captain create | Create a captain | Login picker | Free-text `rlg_...`; Antigravity missing | test | Fixed: select of the Admiral host's logins, host default first; Antigravity listed |
| UX1-T51 | S4 | VS Code captain edit | Edit details | Login picker filtered by `LaunchHarborId` | Free text | review | Remaining. Recommend a select filtered by `HarborId == LaunchHarborId` |
| UX1-T52 | S3 | VS Code i18n | Non-English VS Code | New strings translated | "Who would run it", action labels and hints only in English | review | Remaining. Recommend adding the keys in the coordinated catalog pass |
| UX1-T53 | S4 | VS Code delete | Delete and Unbind Captains | Names the affected captains (ML-15.3) | Count and names missing | review | Remaining. Recommend reading the login's captains into the confirm |
| UX1-T54 | S3 | VS Code | Run the extension | Viewed light and dark, viewer and admin | Not run; unit tests and review only | n/a | Remaining. Recommend one Extension Development Host session and `npm run test:integration` |
| UX1-T55 | S2 | VS Code parity | `generate-parity-manifest.py --check --forbid-planned` | 0 planned | 20 planned (2 routes, Logins tab, 16 client calls, settings) | parity.json | Fixed: 798 entries, 0 planned |
| UX1-T60 | S3 | Harbor Logins | An API-key login | Says it runs with a key | "The harness's default location for this computer's user" | [harbor/logins-populated-1400x900-dark.png](ux-pass-1/harbor/logins-populated-1400x900-dark.png) | Fixed |
| UX1-T61 | S3 | Harbor Logins | A long account at 720 wide | Full account readable | Cut with "..." and no way to read it | [harbor/logins-populated-720x520-light.png](ux-pass-1/harbor/logins-populated-720x520-light.png) | Fixed: tooltip |
| UX1-T62 | S3 | Harbor Logins | Screen reader on row buttons | Button names its login | Every row read "Sign in", "Verify", "Adopt" | review | Fixed: e.g. "Verify: Claude Code login foundation" |
| UX1-T63 | S3 | Harbor Logins | Verify a lower row | Progress and result at the row | No progress; result at the top of a scrolled list | [harbor/logins-note-720x520-dark.png](ux-pass-1/harbor/logins-note-720x520-dark.png) | Fixed |
| UX1-T64 | S3 | Harbor Logins | Scan of this computer fails | Shown as an error | Mixed into the grey summary | [harbor/logins-scanerror-720x520-dark.png](ux-pass-1/harbor/logins-scanerror-720x520-dark.png) | Fixed |
| UX1-T65 | S4 | Harbor tray | Signed-out login, hover the tray icon | Warning visible | Only in the tray menu | review (native tray not rendered) | Fixed: tooltip warning |
| UX1-T66 | S4 | Harbor Logins | Admiral unavailable | Row says why Adopt is missing | Only the summary note explains | [harbor/logins-noadmiral-720x520-light.png](ux-pass-1/harbor/logins-noadmiral-720x520-light.png) | Remaining. Recommend a per-row hint "Adopt needs the Admiral" |
| UX1-T67 | S4 | Harbor Logins | Harness group headings | Distinct from rows | Headings look like account lines | captures | Remaining (pass 2) |
| UX1-T68 | S4 | Harbor Logins | 720 wide | Details on one line | Three buttons push details onto extra lines | captures | Remaining. Recommend buttons under the text below about 800 px |
| UX1-T69 | S4 | Harbor capture tooling | Regenerate captures | Committed capture script | Throwaway tool sets private monitor fields by reflection | n/a | Remaining. Recommend a test hook and a committed capture script for ML-15.5 |

## Counts

| Severity | Found | Fixed | Remaining |
|---|---|---|---|
| S1 | 0 | 0 | 0 |
| S2 | 10 | 10 | 0 |
| S3 | 25 | 23 | 2 (UX1-T52 translations, UX1-T54 not viewed) |
| S4 | 19 | 6 | 13 |

Every S1 and S2 is fixed and re-verified (tests named above, captures regenerated after the fixes). The remaining
items are polish or need a running VS Code or native desktop session; they are recommended for pass 2 (ML-15.5) and
the backlog.

## Role semantics and accessibility

- TUI: Verify, sign-in commands, open terminal, discover, edit, set key, drain and delete need a tenant administrator;
  a viewer gets a read-only notice on the list and the login page and sees no sign-in commands. Runtime Logins in
  Server settings is editable by a global admin only. Every action has a key, listed in the footer and the `.` menu;
  status always carries a marker (`+`, `!`, `x`, `-`) and words, and usage bars use `#` and `-` with the percent, so
  monochrome terminals read them.
- Helm: the server enforces roles; a 403 names the Admiral and the credential used. Errors say what to do next
  ("List them with 'armada runtime-login list'", "Stages: 1, 2", the command to run when a terminal cannot open).
- Harbor: status dot plus word, named row buttons, keyboard reachable Fluent controls (Tab order not driven).
- VS Code: viewer and admin gating on login actions; the live preview line is `role=status`, `aria-live=polite`.

## Backend changes

One additive client change: `SettingsData.RuntimeLogins` (the TUI needs it to read and save the Runtime Logins
settings group). No server change.
