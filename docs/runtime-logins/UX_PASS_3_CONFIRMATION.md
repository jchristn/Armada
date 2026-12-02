# UX pass 3 (confirmation) for runtime logins, 1.6.0

ML-15.8 of `archive/MULTIPLE_HARNESS_LOGINS_PLAN.md`: rerun the ML-14.2 capture matrix and the ML-15.1 task timings on the final
build, to show that the pass 2 fixes and the follow-ups after it did not break pass 1 conformance. Run on 2026-11-28,
starting from feature/v1.6.0 at 3cc05566d. The final matrix, checks and timings ran on bb65e1de8, which includes the
fixes below. Findings are `UX3-<n>`. Severity: S1 blocks release, S2 must fix, S3 should fix, S4 polish. All data was
mocked with example.com, example.org and example.net accounts.

Screenshots and reports are in `benchmarks/results/1.6.0/ux-pass-3/` (git-ignored): `matrix/`, `checks/`, `timing/`,
`tui/`, `helm/` and `harbor/`. This committed copy leaves them out.

## Summary

No S1 or S2 findings. Pass 1 conformance holds: the final matrix of 738 captures flags nothing. All four ML-15.1 tasks
take the same clicks as at the end of pass 2 and are inside their targets. The pass found 6 regressions or gaps, 3 S3
and 3 S4, and all 6 are fixed with tests (UX3-1 to UX3-6).

## What was run

| Surface | Command or method | Result |
|---|---|---|
| Dashboard build | `npm ci && npm run build` in `src/Armada.Dashboard`, served by `vite preview` | Built |
| Dashboard matrix | Pass 2's Playwright script (from pass 1's `ux-dev/qa.mjs`), extended in a scratch folder and not committed. Every `/api/v1` call is answered by a route mock. Added for this pass: `GET /api/v1/runtime-logins/summary` (built like `RuntimeLoginOverviewBuilder`); `loginId` on usage rows, plus one row from claude-3's previous login at 99% used; a drain answered by a 500 with no body; and the persona priority preview | 738 captures, 0 flagged |
| Content checks | Playwright, English and German at 1280 px: strip, chips, Drain confirm, failure text, bind button | All as expected (below) |
| Timings | The same Playwright walk as pass 2 (`timing-*.png`), English, 1280 px | (a) to (d) inside target |
| Dashboard unit tests | `npm run test:run` | 297 files, 2271 tests pass |
| TUI | `ARMADA_TUI_UX_DIR=... dotnet run --project src/Test.Automated --framework net10.0 -- --suites Tui.UxCaptures,Tui.RuntimeLogins,Tui.CaptainSelection,Tui.Widgets` | 50 of 50 pass; captures compared with `ux-pass-2/tui` |
| Helm | `ARMADA_HELM_UX_DIR=... ... --suites Services.HelmRuntimeLogins` | 24 of 24 pass; captures match pass 2 except the `CreatedUtc` timestamps in `--json` |
| Harbor | `scripts/harbor/capture-logins.sh benchmarks/results/1.6.0/ux-pass-3/harbor` | 24 captures; only the "Checked" timestamps differ from pass 2 |
| Mobile | `npm ci`, `npm run routes:check`, `npm run parity:check`, `npm run typecheck`, `npx jest --ci` | Route screen check passes: 92 dashboard routes, 8 mobile-only. Parity: 760 entries, none planned. Jest: 94 suites, 1536 tests pass |
| Mobile screenshots | Maestro | Not run. `maestro` is installed, but this machine has no Java runtime (`java -version` finds none), and the store screenshot script also needs a Release build and a demo Admiral |

## Matrix result

The same 32 pass 1 screens, plus the 6 added in pass 2: planning dispatch card, signed-out filter, drain dialog,
wizard verified and bind steps, login page inline verify. This pass adds 3: the summary strip, the drain failure and
the 390 px sort. Each of the 41 screens was captured at 1280, 768 and 390 px, in light and dark, in English, German and
Japanese.

| Check | First run (3cc05566d) | Final run (bb65e1de8) |
|---|---|---|
| Captures | 738 | 738 |
| Page overflow | 0 | 0 |
| Clipped labels | 0 | 0 |
| Modal overflow | 0 | 0 |
| Unnamed buttons | 0 | 0 |
| Console or page errors | 18 (persona priority editor, UX3-4) | 0 |
| Capture actions that could not run | 6 (Usage left sort at 390 px, UX3-5) | 0 |

Pass 2 left two capture gaps, and both are gone: the drain dialog now opens at 390 px in every locale, and the stage
target dialog opens at 390 px.

## Changes since pass 2, checked

| Change | Check | Result |
|---|---|---|
| Logins summary strip from `GET /api/v1/runtime-logins/summary` | Requests on opening the tab | One summary request. The list is read in pages of 25, with no read of every login in pages of 1000 |
| | Strip text (en) | "4 of 7"; needs attention lists work@example.net and gemini@example.com (signed out) and foundation@example.org (sign-in expires soon); closest weekly is work@example.net, "4% of the weekly limit left", resets in 4 days; closest 5-hour is the same login at 7% |
| "% left" on the Captains tab chip | Chip text | "59% left" (claude-1), "4% left" (claude-3), and so on; German "übrig" |
| Usage rows carrying `loginId` | claude-3 also has a 99% row from its previous login | The chip shows its current login's 4%, not 1% |
| ICU plurals on Bind captains | Button text | "Bind 0 captains" with nothing chosen, "Bind 1 captain" after ticking one; German "0 Captains binden" |
| Danger-styled Drain confirm | Button class | `btn btn-danger` in English and German |
| `loginFailureText` | Drain answered 500 with no body | "Drain failed. The Admiral answered 500 without a reason. Check the Admiral log, then try again." (after UX3-2; the first run said "Save failed.") |
| German "Runtime-Anmeldung" and "Sie" | Catalog scan of the German strings | No "Laufzeit-Anmeldung" left. The informal "du" in 6 strings outside the login surfaces (Signals, Ask, setup and Fleet Actions copy) and the dashboard's own sign-in page are older text outside this scope |
| TUI Captain Selection tab third | `mission-selection-panel-180x60` | Overview, Description, [Captain Selection], Linked Checks and Deployments, ... (pass 2's committed capture still shows the old order) |
| TUI multi-row hints | `dispatch-target-lowest-usage-80x24` | The Target hint wraps to three rows; the preview reads in full |
| TUI "Signed out, inactive", "No usage yet" | `Tui.RuntimeLogins` (`inactive_keeps_sign_in_status`, login page cases) | Pass. At 80x24 and 120x40 the Status column is narrow, so the grid shows "! Inactive", as pass 2 specified |
| TUI 80x24 and 120x40 | 14 logins, login page, sign-in, captain picker and dispatch target captures | Same frames as pass 2, byte for byte. No line wider than the terminal; no wrapped or cut account (`WholeAccounts`) |

## Timings (ML-15.1) versus pass 2

The method and the estimate are the same as pass 2: the Playwright walk counts the clicks and typed fields. Seconds are
estimated at about 2.5 s a click, 4 s a typed field, and 3 to 8 s for each screen that needs reading or a decision.

| Task | Target | Pass 2 (after) | Pass 3 | UI time (pass 3) |
|---|---|---|---|---|
| (a) Add a second Claude login and bind a captain | under 2 min, vendor sign-in excluded | 10 clicks and 1 field, about 50 to 60 s | 10 clicks and 1 field, about 50 to 60 s: + Add login, Next, Claude Code, Next, name, Create login, Copy command, I have signed in: verify, Next: bind captains, tick claude-1, Bind 1 captain | 4.0 s |
| (b) Dispatch to Lowest usage Claude Code, then see why on the mission page | under 30 s | about 5 to 8 s to read; dispatch is 3 clicks | Same: "Runs as personal@example.com because that login had the most allowance left (59%) of the captains that matched." is the first line of Captain selection | under 0.1 s |
| (c) Which login is closest to its weekly limit | under 30 s | 3 to 5 s, no click | Same, no click: the "Closest to its weekly limit" card, now filled by the summary route, names work@example.net, 4% left and the reset | under 0.1 s |
| (d) Recover after a login signs out | under 1 min, vendor sign-in excluded | 4 clicks, about 20 to 25 s | 4 clicks, about 20 to 25 s: Home alert View (opens Logins filtered to signed out), Sign in again, Open sign-in terminal, I have signed in: verify | 2.8 s |

In task (a), the bind step leaves the captains unticked when more than one can take the login, as in pass 2. claude-1
and claude-2 can both take it, so one tick is counted.

## Findings

| ID | Sev | Finding | Steps | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| UX3-1 | S3 | The TUI Account Limits capture no longer showed login groups | `Tui.UxCaptures`, `usage_limits_by_login_*` | "Login: personal (personal@example.com), Admiral", then "Host default login" | After UX2-T19, rows are grouped by their own `LoginId`. The fixture's rows had none, so the frame showed one group with no heading. The case still passed after a silent 3 s wait | Fixed (fbe2cc592): the fixture sends `LoginId`, as a 1.6.0 Admiral does, and the case fails unless the frame is grouped by login with the host default last. The regenerated frames match pass 2 |
| UX3-2 | S4 | A failed drain said "Save failed." | Drain a login; the Admiral answers 500 without a reason | "Drain failed." followed by the `loginFailureText` advice | "Save failed. The Admiral answered 500 ..." (dashboard dialog, mobile login page) | Fixed (513abce8b): new catalog key in all 8 translated locales; dashboard and mobile tests |
| UX3-3 | S4 | Bind captains named a Harbor by its id | Bind captains on an Admiral login when a captain launches on a Harbor | "Launches on another host (studio-mac)" | "(hbr_studio)" | Fixed (928b749ff): the Logins tab and login page pass their Harbor list; test |
| UX3-4 | S3 | A persona priority preview answer without rows blanked the persona page | Persona page, Edit, with a preview answer that has no `priorities` (seen with the mock) | The editor stays; rows show no count | Uncaught `TypeError` and an empty page, in all 18 captures of the screen | Fixed (c567b753f): the dashboard editor and mobile sheet read the rows optionally; test. The final matrix mocks the preview properly |
| UX3-5 | S3 | The Logins tab could not be sorted on a phone | Logins tab at 390 px | A way to sort by Usage left or Expires | The card layout (UX2-27) hides the header row, which held the only sort buttons | Fixed (fa64884d5): below 640 px a Sort picker (Account, Usage left, Expires) sends the same server sorts; test |
| UX3-6 | S4 | Fake plural in persona "Matches now" | Persona priorities with a row that matches one captain | "Matches now: 1 captain" | "Matches now: 1 captains" (dashboard and mobile; the mobile test asserted the wrong text) | Fixed (bb65e1de8): ICU plural; the key is renamed in all 8 translated locales |

Noted, not fixed (outside the login surfaces, existing before 1.6.0): the catalog's translation of "Merge and Push --
verify and push to the remote" contains an em-dash in 7 locales. The TUI cannot tell a usage row from a pre-1.6.0
Admiral (no `LoginId`) from a row for the host default login, so against an older Admiral, Account Limits shows one
group. The dashboard can tell them apart, because the field is absent rather than null.

## Conclusion

On the final build the pass 1 and pass 2 conformance holds: 738 captures with no flags, and the four timed tasks are
within their targets. The 6 issues found were fixed, so ML-15.8 is complete and Phase 16 can start.
