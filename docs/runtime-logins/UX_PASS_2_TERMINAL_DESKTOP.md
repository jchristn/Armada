# UX pass 2: terminal and desktop surfaces (ML-15.1 to ML-15.7)

Layout, aesthetic and usability pass for the 1.6.0 runtime login surfaces outside the dashboard and mobile app: the
TUI (`armada tui`), the Helm CLI (`armada ...`), the Harbor desktop app and the VS Code extension. Pass 1
([UX_PASS_1_TERMINAL_DESKTOP.md](UX_PASS_1_TERMINAL_DESKTOP.md)) checked conformance; this pass did the real jobs
against a running demo Admiral, timed them, and fixed the friction. Example accounts only (`personal@example.com`,
`foundation@example.org`, `work@example.net`, `codex-a@example.com`, `gemini@example.com`, `agy-a@example.com`).

Severity: **S1** blocks release, **S2** must fix, **S3** should fix, **S4** polish.

## What was run, viewed or only reviewed

| Surface | How | Evidence |
|---|---|---|
| Demo Admiral | `src/Armada.DemoSeed` into a throwaway data directory, Admiral on its own ports (17990/17991), verification and renewal off as seeded; stopped by its PID only. Restarted once on the merged backend (HostName, usage sort, note keys). | not committed (throwaway) |
| TUI | **Run for real** against the demo Admiral in a pseudo terminal (Python `pty` plus `pyte` screen emulation) at 80x24 and 120x40: Logins list, sort, login page, sign-in panel, mission page; and **viewed** through the test host captures. | [ux-pass-2/tui](ux-pass-2/tui) (`Tui.UxCaptures` with `ARMADA_TUI_UX_DIR`) |
| Helm | **Run for real** against the demo Admiral at an 80-column console: `runtime-login list/show/add/sign-in`, `captain list/update`, `mission selection`, `persona priorities`; plus the stubbed captures. | [ux-pass-2/helm](ux-pass-2/helm) (`Services.HelmRuntimeLogins` with `ARMADA_HELM_UX_DIR`) |
| Harbor | **Viewed headless**: the real `StatusWindow` Logins tab rendered by Avalonia.Headless with Skia, six states at the minimum 720x520 and at 1400x900, light and dark, with the new committed `scripts/harbor/capture-logins.sh`. Not viewed: native windows, tray, keyboard Tab order. | [ux-pass-2/harbor](ux-pass-2/harbor) |
| VS Code | **Run for real** (UX1-T54): `npm run test:integration` with the downloaded VS Code 1.147.0, disconnected (all checks passed) and connected to the demo Admiral (`ARMADA_VSCODE_EXPECT_ADMIRAL=1`: connected, 8 runtime logins, 15 captains, every page opened; all checks passed). The native login page (admin and viewer) and the mission page were **rendered offline** from the extension's own page HTML in headless Chrome, light and dark, in English, German and Japanese, after UX2-T69. Real VS Code window screenshots could not be taken: `screencapture -l` and ScreenCaptureKit fail without the Screen Recording permission on this machine. Typecheck, lint and 227 unit tests pass. | [ux-pass-2/vscode](ux-pass-2/vscode) |

## ML-15.1 task timings

Counted against the demo Admiral (three Claude Code logins, two Codex, two Antigravity, one signed-out Gemini). Keystrokes
exclude the vendor's own browser sign-in. Targets: (a) under 2 minutes, (b) and (c) under 30 seconds, (d) under 1 minute.

| Task | Surface | Before | After |
|---|---|---|---|
| (a) add a second Claude login, bind a captain | Helm | 2 commands plus a verify, but: the sign-in command came out hard-wrapped mid-path at 80 columns (pasting it fails, UX2-T4), the confirmation of `captain update --login` said "Login: host default" (UX2-T5), and `captain list` was unreadable at 80 columns, so finding the captain's name took guessing (UX2-T6). Miss. | `runtime-login add second --runtime claude`, sign in, `runtime-login verify second`, `captain update claude-work-2 --login second`: 3 commands, about 40 seconds of typing, every follow-up command printed whole on its own line. |
| (a) | TUI | Ctrl+K `logins` Enter (8), `n`, name, Ctrl+S, sign-in panel opens (y copies), `v`; Captains tab, row, `e`, Runtime login picker, choose, Ctrl+S: about 30 keystrokes. The picker repeated the account ("work@example.net (work@example.net)", UX2-T15). | Same path, no repetition; the hint under the picker says status and host. Reviewed by keystroke count; the add form was not submitted against the demo (it creates a directory under the real `~/.armada/logins`, UX2-T20). |
| (b) dispatch to lowest-usage Claude Code, see why | Helm | `mission selection <id>`: the top line said "Observe / First available" while the strategy row said "lowest-usage (set by the pipeline stage)"; the runner-up showed a login ID. Understood in about 45 seconds. Miss. | One command; "Server setting: Observe, First available", "Strategy: Lowest usage (from the pipeline stage)", accounts instead of IDs (UX2-T9). About 15 seconds. |
| (b) | TUI | Mission page, Captain Selection tab: at 120x40 the tab sits past the tab strip's overflow (`Attempts >`), five `]` presses away (UX2-T16). | The tab is third, right after Description, and shows in the tab strip at 120x40: two `]` presses (UX2-T16); the panel says Lowest usage (UX2-T3). About 10 seconds. |
| (c) login closest to its weekly limit | Helm | Impossible from the table: it showed *used* percent while the dashboard shows *left*, and there was no sort (UX2-T7). Miss. | `runtime-login list --sort weekly`: 1 command, the top row is the answer (`work@example.net 29% / 12%`). 5 seconds. |
| (c) | TUI | Impossible at 80x24: with the demo's name-equals-account logins every usage column dropped; at 120x40 the weekly column was not sortable (UX2-T2). Miss. | Ctrl+K `logins` Enter, Right x4, `s`: 13 keystrokes, about 10 seconds; "Wk left" sorted least left first. |
| (d) recover after a sign-out | TUI | Logins, `/gemini` Enter, Enter, `i` (commands, `y` copies), sign in, `v`: about 14 keystrokes; the sign-in note said "the login's MacOs host" (UX2-T17); nothing said which captain waited. | Same keystrokes; notes are translated by key and read macOS (UX2-T12); the page names the waiting captains (UX2-T18). Under 1 minute. |
| (d) | Helm | `runtime-login sign-in gemini@example.com`, sign in, `runtime-login verify gemini@example.com`: the command wrapped mid-path (UX2-T4). | Commands whole; the verify follow-up names the login. Under 1 minute. |

## Findings

| ID | Sev | Surface | Steps | Expected | Actual (before) | Evidence | Status |
|---|---|---|---|---|---|---|---|
| UX2-T1 | S2 | TUI parity | `python3 scripts/tui/generate-parity-manifest.py --check` at the pass 2 base | Passes | Failed: three 1.6.0 client calls (`clearCaptainLogin`, `getInstalledRuntimes`, `openRuntimeLoginTerminal`) had no `[DashboardExport]`, so `Tui.Parity` counted 489 of 492 exports | parity check output | Fixed: attributes on the SDK methods, manifest regenerated, check passes |
| UX2-T2 | S2 | TUI Logins | 80x24, demo data (names equal accounts), find the login closest to its weekly limit | Who, harness, health and headroom visible; sortable by what is left | Every usage column and the captain count dropped at 80 columns; usage showed *used* while the dashboard shows *left*; usage not sortable | [tui/logins-list-80x24.txt](ux-pass-2/tui/logins-list-80x24.txt) | Fixed: account first (the dashboard's identity rule, name column only when it differs), "5h left" and "Week left" bars at 120x40, and a new grid compact form: Host and Name drop first, then the usage columns switch to percents ("5h left", "Wk left", 9 cells so the sort marker fits) and Captains to "Capt", so all of it stays on screen at 80 columns; numeric sorts, unknown last |
| UX2-T3 | S3 | TUI mission | Mission > Captain Selection | The strategy words used everywhere else | "Most remaining allowance" (UX1-T26) | `Tui.CaptainSelection` | Fixed: Lowest usage, Drain one login first, First available |
| UX2-T4 | S2 | Helm | `runtime-login sign-in work` or `add` at 80 columns | Commands copyable | The console inserted line breaks inside the command (`.../logins/rlg_0123` newline `4567...`), and follow-ups used the login ID and `--runtime ClaudeCode` | [helm/runtime-login-sign-in.txt](ux-pass-2/helm/runtime-login-sign-in.txt) | Fixed: commands written straight to the output on their own indented lines; follow-ups name the login (quoted when it has spaces) and `--runtime claude`; `add` offers `captain update <captain> --login <name>` as well as `captain add` |
| UX2-T5 | S2 | Helm | `captain update claude-work-2 --login second` | Confirms the new login | "Login: host default" (the update reply carries only LoginId) | demo run | Fixed: reads the captain back; "Login: work@example.net" (name in parentheses only when it differs) |
| UX2-T6 | S2 | Helm | `captain list` at 80 columns | Rows readable | Eight columns wrapped every cell into five-line rows (IDs, `ClaudeCode`, `Quarantined`) | demo run | Fixed: name over harness, "Runs as" account, state with inactive and last heartbeat, mission; IDs in `--json` |
| UX2-T7 | S2 | Helm | `runtime-login list` | Same numbers as the dashboard; sortable; Harbor names | Used percent (dashboard: left); no sort; Harbor IDs (UX1-T24); name and account both shown when equal; "checked 11-28"; header wrapped | [helm/runtime-login-list.txt](ux-pass-2/helm/runtime-login-list.txt) | Fixed: "Left 5h / wk", account under the name only when different, "checked 2h ago", host from HostName, `--sort name/usage/five-hour/weekly/expiry/status/checked` (usage and expiry on the server), `--status` takes the table's words, `--harbor` takes a name |
| UX2-T8 | S4 | Helm | `runtime-login list --json` | The server's shape | `"apiKey": null` and every null field (UX1-T25) | [helm/runtime-login-list-json.txt](ux-pass-2/helm/runtime-login-list-json.txt) | Fixed: login commands omit nulls; the backend also stopped serializing `apiKey` |
| UX2-T9 | S2 | Helm | `mission selection <id>` on a Spread work mission | Explains the choice in operator words | Two strategies side by side ("Observe / First available" and "lowest-usage (set by ...)"); login IDs in the comparison | demo run | Fixed: "Server setting: ...", "Strategy: Lowest usage (from the pipeline stage)", accounts |
| UX2-T10 | S3 | Harbor | Logins tab with tracked logins | How much is left | No usage at all; an API-key login read "No account reported" | [harbor/logins-populated-1400x900-dark.png](ux-pass-2/harbor/logins-populated-1400x900-dark.png) | Fixed: "88% of the 5-hour limit left, 38% of the weekly limit left" (warning color under 20 percent), from one `includeUsage` read; API-key rows show the Admiral's name |
| UX2-T11 | S4 | Harbor | Minimum window, Admiral down, capture tooling | Pass 1 S4 items | UX1-T66, T67, T68, T69 open | [harbor/logins-noadmiral-720x520-dark.png](ux-pass-2/harbor/logins-noadmiral-720x520-dark.png) | Fixed: "Adopt needs the Admiral" per row; small capitalized harness headings with counts; buttons under the text below 640 px; `HarborLoginMonitor.ShowState` and `scripts/harbor/capture-logins.sh` |
| UX2-T12 | S3 | TUI, Helm | Harbor login host; sign-in notes; usage sort | Backend support consumed | Harbor IDs or an extra Harbor read; notes in English with "MacOs" | demo run after the backend merge | Fixed: HostName everywhere; notes translated by template; server sorts |
| UX2-T13 | S3 | TUI, Helm | Persona captain priorities | Says what each row matches now | Nothing until dispatch | `Tui.Personas` `priorities_matches_now`; `persona priorities "Subscription Worker"` | Fixed: "3 captain(s), 1 can run now" on each TUI row (refreshes as the list changes); Helm prints a Matches now table with the row that runs next; availability, exhaustion and strategy in words |
| UX2-T14 | S3 | TUI, Helm | Drained login | One word on every surface | TUI "Drained", Helm "(drained)", Harbor "Inactive (no new missions)", dashboard "Inactive" | ML-14.5 parity | Fixed: Inactive in the TUI and Helm |
| UX2-T15 | S4 | TUI | Captain form and target picker with name-equals-account logins | No repetition | "work@example.net (work@example.net)"; the hint repeated the account (UX1-T28) | demo data | Fixed: identity once; hint is status and host |
| UX2-T16 | S3 | TUI | Mission page at 120x40 | Captain Selection tab visible | Behind the tab strip overflow (`Attempts >`) | [tui run, mission page] | Fixed: Captain Selection is the third tab, before Linked Checks and Deployments, and shows in the tab strip at 120x40 (`Tui.CaptainSelection` `tab_visible_at_120x40`) |
| UX2-T17 | S3 | Backend notes | Sign-in notes | "macOS" | "the login's MacOs host" | Helm and TUI demo runs | Fixed by the backend note keys (template parameters); Helm prints the server's text |
| UX2-T18 | S3 | TUI | Signed-out login with a quarantined captain | The login page says which captain waits | Not mentioned on the login page | demo (gemini-worker) | Fixed: "1 captain(s) wait for this sign-in: claude-work" under Next step (`signed_out_names_waiting_captains`) |
| UX2-T19 | S2 | Backend usage | `runtime-login show second` right after binding a captain that ran on work@example.net | Unknown usage for a never-verified login | The new login showed work@example.net's 71% / 88% (usage follows the captain, not the account) | demo run | Fixed after the pass: each usage snapshot records the login it was captured under (migration 150, `usage_snapshots.login_id`); login usage, the usage sort and lowest-usage routing read only that login's snapshots; the TUI Account Limits grouping, the dashboard Account Limits table and the dashboard and mobile Captains tab usage chip follow the captured login (`Services.UsageLoginAttribution`, `Tui.RuntimeLogins`, `usage.test.ts`) |
| UX2-T20 | S3 | Backend | `runtime-login add`, or opening a login's sign-in commands, on a demo Admiral with ARMADA_DATA_DIR | Nothing written outside the data directory | Created `~/.armada/logins/<id>` in the real home (also for the seeded demo logins when their sign-in commands were shown) | demo runs (cleaned up) | Fixed after the pass: the default managed root is `<DataDirectory>/logins` on the Admiral and `<ARMADA_HARBOR_HOME>/logins` on a Harbor; adding a login or showing its sign-in commands writes nothing, and the shown commands create the directory owner-only first (`Services.RuntimeLoginSignIn`) |
| UX2-T21 | S4 | Helm | `persona priorities` | Names | `login=rlg_...` in the list (it is the copyable `--priority` spec) | demo run | Fixed: `persona priorities`, `persona ladder` and `persona show` print the login's account, dim, after each copyable `login=rlg_...` spec; an unreadable login keeps the spec alone (`Services.HelmRuntimeLogins` `persona_priorities_name_login_accounts`) |
| UX2-T22 | S4 | TUI | Target and Credential Harbor hints (UX1-T27) | Whole hints | One-row hints end in "..." at 80 columns | pass 1 captures | Fixed: form hints can wrap (`FormRow.HintRows`); the Target hint takes up to three rows and the Credential Harbor hint up to four, only as many as the text needs (two at 120 columns), so both are whole at 80 columns ([tui/dispatch-target-lowest-usage-80x24.txt](ux-pass-2/tui/dispatch-target-lowest-usage-80x24.txt); `Tui.Widgets` `form_hint_rows`) |
| UX2-T60 | S2 | VS Code | Preview a target whose login is signed out; Open Logins advice | Plain words | The raw key `usageSelection.reason.loginSignedOut` | unit tests | Fixed: shared semantic keys resolve to English and translate |
| UX2-T61 | S3 | VS Code i18n | Non-English VS Code (UX1-T52) | Runtime login strings translated | English only | `test/unit/logins.test.ts` | Fixed: every login string through `t()` or `tf()` (ICU plurals); 84 keys in the shared catalog for all eight locales; a unit test fails on a missing translation, a lost placeholder or an em-dash |
| UX2-T62 | S3 | VS Code copy | ML-15.4 terms | Lowest usage, Drain one login first, Runtime login, product names | Enum names, `hbr_` ids, a setting key in a hint | review | Fixed |
| UX2-T63 | S3 | VS Code | Login errors (`RuntimeLoginInUse`, `RuntimeLoginBusy`, ...) | Say what to do | Codes | unit tests | Fixed |
| UX2-T64 | S4 | VS Code | Edit a captain's login (UX1-T51) | Select of logins on its runtime and launch host | Free text | unit tests | Fixed |
| UX2-T65 | S4 | VS Code | Delete and Unbind Captains (UX1-T53) | Names the captains | Count only | unit tests | Fixed |
| UX2-T66 | S3 | VS Code | Mission page (ML-15.1 b) | Who ran it and why | Not shown | [vscode/offline-dark-en-native-mission-page.png](ux-pass-2/vscode/offline-dark-en-native-mission-page.png) | Fixed: target, strategy, login, reason |
| UX2-T67 | S3 | VS Code parity | `generate-parity-manifest.py --check --forbid-planned` after the backend and dashboard merges | 0 planned | 3, then 4 planned (`clearCaptainLogin`, `openRuntimeLoginTerminal`, `getInstalledRuntimes`, `previewPersonaPriorities`) | parity output | Fixed: 802 entries, 0 planned (the persona preview is called by the embedded Personas page through the page bridge) |
| UX2-T68 | S4 | VS Code | API-key or host-default login row | Says so | Same as an own-directory row | unit tests | Fixed: "Codex · API key · Admiral host · Signed in" |
| UX2-T69 | S2 | VS Code | Open a runtime login page | Operator words, as the dashboard's page | Raw dump: `ClaudeCode`, `MacOs`, `ConfigDirectory`, `SignedIn`, tenant and user ids, usage as JSON | unit tests; [vscode/offline-dark-admin-en-native-login-page.png](ux-pass-2/vscode/offline-dark-admin-en-native-login-page.png) (after) | Fixed: account first, Claude Code, macOS, Own directory, Signed in, limits left in words, no ids; Inactive pill for a drained login |
| UX2-T70 | S3 | VS Code | Run the extension (UX1-T54) | Viewed, light and dark, viewer and admin | Reviewed only | integration logs, captures | Fixed: run disconnected and connected; captured light and dark, admin and viewer |
| UX2-T71 | S3 | VS Code | Default settings, open Logins or a login | The extension's own translated login pages | The Logins tab and login and mission pages are the dashboard's pages inside VS Code; the extension's native pages appear only with `armada.pages.openRecords: "details"` | `pageRouting.ts` | Fixed (doc; the routing stays by design): the extension README's Runtime logins section says the Logins view and login and mission pages are the dashboard's pages inside VS Code by default, and that `armada.pages.openRecords: "details"` shows the native pages |
| UX2-T72 | S4 | VS Code | German VS Code, native resource page | All labels translated | Generic field labels and form titles ("Account Organization", "Host Platform", "Open in Browser", "New ...") stay English | [vscode/offline-light-viewer-de-native-login-page.png](ux-pass-2/vscode/offline-light-viewer-de-native-login-page.png) (before) | Fixed: Open in Browser, Yes/No, ID, the login page's field labels (Account Organization, Account Plan, Host Platform, Login Expires, Last Verified, Last Renewed, Last Renewal Outcome, Renewal Failure Streak, Credential), the kind label and the form titles (`New {{kind}}`, `Edit {{kind}}: {{name}}`) are keyed in the shared catalog for every locale; `test/unit/i18nResources.test.ts` fails on a missing translation and renders the German page with none of them left in English |
| UX2-T73 | S4 | VS Code | Command palette in another language | Titles translated | 136 command titles and 16 setting descriptions have no `package.nls.*.json` | `package.json` | Remaining. Separate VS Code mechanism keyed by VS Code's language; recommend its own task |
| UX2-T74 | S3 | Dashboard vs VS Code | Strategy label | One label | The dashboard said "Use one login up first" | review | Fixed by the dashboard pass 2 merge (now "Drain one login first" everywhere) |
| UX2-T23 | S4 | TUI | Inactive login that is also signed out | Both facts | "! Inactive" hides the sign-in status | review | Fixed: the Logins grid's Status cell reads "! Signed out, inactive" (any status, then inactive) when the column has room (`GridColumn.FitValue`) and "! Inactive" when it is narrow, as at 80x24 and 120x40; the login page's Status row always says both (`Tui.RuntimeLogins` `inactive_keeps_sign_in_status`) |
| UX2-T24 | S4 | TUI | Login with no usage | Says why | "-" (dashboard: "No usage yet" or "API key: no plan limits") | review | Fixed: the login page's Usage tab says "No usage yet" or, for an API-key login, "API key: no plan limits" (the dashboard's catalog keys) instead of two Unknown rows; the grid keeps "-" (`Tui.RuntimeLogins` `no_usage_words`) |

## ML-14.5 cross-surface parity (same demo data)

The dashboard column is its REST data (`GET /api/v1/runtime-logins?includeUsage=true`) read through the dashboard's
own rules (`loginIdentity`, `LOGIN_STATUS_TEXT`, `LoginUsageBars`).

| Login | Dashboard | TUI (after) | Helm (after) | Harbor | VS Code (after) |
|---|---|---|---|---|---|
| work@example.net | work@example.net, Claude Code, Admiral, Signed in, 29% / 12% left | same | same ("Left 5h / wk 29% / 12%") | n/a (Admiral host, not a Harbor) | row: account · Claude Code · Admiral host · Signed in · limits left |
| foundation@example.org | 88% / 38% left | same | same | n/a | same, page in words (UX2-T69) |
| Codex API key | identity = name, "API key: no plan limits" | identity = name, usage "-" in the grid, "API key: no plan limits" on the page | name, "API key ...x7Qd" under it | name (UX2-T10) | "Codex · API key · Admiral host · Signed in" |
| gemini@example.com | Signed out | ! Signed out | Signed out | n/a | Signed out |
| drained login | Signed in + "Inactive" tag | "! Signed in, inactive" when the Status column has room and on the page, "! Inactive" when narrow | (inactive) after the name, status kept | Inactive (no new missions) | Inactive pill (was Drained) |

Differences recorded: usage showed *used* in the TUI and Helm (fixed, UX2-T2, T7); "Drained" versus "Inactive"
(fixed, UX2-T14); the TUI hid the sign-in status of an inactive login behind "Inactive" while the dashboard shows
both (fixed, UX2-T23: "Signed in, inactive" when the column has room and on the page); the TUI showed "-" where the
dashboard says "No usage yet" or "API key: no plan limits" (fixed on the login page, UX2-T24; the grid keeps "-"); the selection explanation reads the same words on
the TUI, Helm, VS Code and dashboard after UX2-T3, UX2-T9 and UX2-T66 (Lowest usage, Drain one login first, the
login's account, the reason). Harbor shows only logins on its own computer, so the Admiral-host demo logins do not
appear there; its rows were compared with the headless captures' example data instead (same status words, same
"left" wording as the dashboard after UX2-T10).

## ML-15.6 comparison

Against Captains and Model Profiles in the TUI: the Logins list now uses the same grid with the same marker-plus-word
status and a pinned identity column; it was the only list whose main column could disappear at 80 columns, and the
only one showing a number with the opposite meaning from the dashboard. Against Harbor's Overview tab: the Logins tab's
headings now read as section labels like Overview's, and rows no longer stack three buttons beside a wrapped account.

## Counts

| Severity | Found | Fixed | Remaining |
|---|---|---|---|
| S1 | 0 | 0 | 0 |
| S2 | 10 | 10 | 0 |
| S3 | 17 | 17 | 0 |
| S4 | 12 | 11 | 1 (UX2-T73, VS Code command titles, its own task) |

Every S1 and S2 in the terminal and desktop surfaces is fixed and re-verified (tests named above, captures
regenerated after the fixes). UX2-T19 is a backend defect and is left for the backend track.

## Verification

- `dotnet build src/Armada.sln`: 0 warnings, 0 errors.
- `Tui.`, `Services.Helm`, `Services.Harbor`, `Services.SourceGuards`, `Client.`, `VsCode.`, `Docs.` suites
  (`src/Test.Automated`, net10.0): all pass after the last commit.
- `python3 scripts/tui/generate-parity-manifest.py --check`: 752 entries, none planned.
- `python3 scripts/vscode/generate-parity-manifest.py --check --forbid-planned`: 802 entries, 0 planned.
- VS Code: `npm run typecheck`, `npm run lint`, `npm test` (227 pass), `npm run test:integration` disconnected and
  connected.
- Remaining findings pass (UX2-T16, T21 to T24, T71, T72): `dotnet build src/Armada.sln` 0 warnings, 0 errors; `Tui.`,
  `Services.Helm`, `Services.SourceGuards`, `VsCode.` and `Docs.`
  pass; both parity checks pass (752 and 802 entries, none planned); VS Code typecheck, lint and `npm test` (229 pass);
  the TUI captures regenerated with `Tui.UxCaptures` (`ARMADA_TUI_UX_DIR`).
- `scripts/harbor/capture-logins.sh`: 24 captures rendered; 14 committed.

## Consumption follow-ups and recommendations

- Backend: UX2-T19 (usage follows a captain to a new login), UX2-T20 (login directories under the real home on an
  Admiral with ARMADA_DATA_DIR, also on viewing sign-in commands); the captain update reply could carry the `Login`
  summary as the read does (Helm reads the captain back today, UX2-T5).
- Consumed: HostName (TUI, Helm, VS Code), `sortBy=Usage|LoginExpiresUtc` (Helm `--sort usage|expiry`), sign-in
  `NoteDetails` (TUI), persona priority preview (TUI persona form, Helm `persona priorities`, VS Code through the
  embedded Personas page), write-only `apiKey`, Lowest usage and Drain one login first wording.
- Pass 3 (ML-15.8): take real VS Code window screenshots on a machine with Screen Recording permission (the pass 2 VS Code images are offline renders), and rerun the timings above.
