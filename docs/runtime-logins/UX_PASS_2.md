# UX pass 2 (layout, aesthetic and usability) for runtime logins, 1.6.0

Phase 15 (ML-15.1 to ML-15.4, ML-15.6 and ML-15.7) of `MULTIPLE_HARNESS_LOGINS_PLAN.md` for the web surfaces (dashboard and mobile), run on 2026-11-28 from commit ad538e229. Findings are `UX2-<n>`. Severity: S1 blocks release, S2 must fix, S3 should fix, S4 polish. All data was mocked with example.com, example.org and example.net accounts.

Screenshots are in `benchmarks/results/1.6.0/ux-pass-2/` (git-ignored): `before/` (the pass 1 build), `after/` and `matrix/` (the fixed build) and `timing/` (the end of each timed task). This committed copy leaves them out.

## Summary

No S1 findings. 8 S2, 13 S3 and 6 S4. Every S2 is fixed. 12 of the 13 S3 are fixed (UX2-16 needs a change to existing catalog keys; UX2-21 was fixed by the follow-up summary route); 5 of the 6 S4 are fixed and 1 partly (UX2-17). The pass 1 leftovers that are UI (UX1-25 to UX1-31, UX1-M18 to UX1-M20) are fixed, and after merging the backend support (feature/v1.6.0 at 25786c86a) so are UX1-23, UX1-24 and UX1-M17 (see "Backend support consumed").

| Task (ML-15.1) | Target | Before | After |
|---|---|---|---|
| (a) Add a second Claude login and bind a captain | under 2 min, vendor sign-in excluded | 14 clicks and 1 field, about 110 to 130 s. The wizard ended on "Signed in." with only Close, so the operator had to find the new row, open its menu, View, then Bind captains (UX2-2) | 10 clicks and 1 field, about 50 to 60 s. Next: bind captains on the verified step; one bindable captain is preselected |
| (b) Dispatch to Lowest usage Claude Code, then see why on the mission page | under 30 s (reading the mission page) | about 30 to 45 s. The card said "Most remaining allowance" in its header and "Lowest usage" below it, and "Selected by the configured strategy"; the reason had to be pieced together from Strategy, Runs as, band and percent, or from Compare captains (UX2-6) | about 5 to 8 s. The first line says "Runs as personal@example.com because that login had the most allowance left (59%) of the captains that matched." Dispatching itself is 3 clicks in the target picker (mode, runtime, Dispatch) |
| (c) Which login is closest to its weekly limit | under 30 s | 15 to 20 s with 7 logins, 40 s or more with a page of 25: the Usage left sort ranks by whichever window is tighter, so the weekly column had to be scanned (UX2-1) | 3 to 5 s, no click: the "Closest to its weekly limit" card names the login, how much is left and when it resets |
| (d) Recover after a login signs out | under 1 min, vendor sign-in excluded | 8 to 9 clicks, about 60 to 75 s. Home's alert opened the unfiltered tab; clicking the red row opened Edit; the login page showed the command, then "Sign in and verify" opened a dialog with the same command (UX2-3, UX2-4, UX2-5) | 4 clicks, about 20 to 25 s: Home alert View (tab opens filtered to signed out), Sign in again, Open sign-in terminal (or copy), I have signed in: verify |

Seconds are estimated at about 2.5 s a click, 4 s a typed field and 3 to 8 s for each screen that needs reading or a decision; the click counts and the paths come from a Playwright walk of each task against the mocked API (`timing-*.png`). The UI itself never took more than 4 s across a whole task.

## How it was checked

- Dashboard: the production build served by `vite preview`, every `/api/v1` call answered by a Playwright route mock (pass 1's capture script, extended in a scratch folder, not committed). It adds a planning session (for the Dispatch From Session card), the drain dialog, the wizard's verified and bind steps, the login page's inline verify, the status filter from the URL, and a stage target dialog path that works at 390 px (through Edit stages).
- Before: 34 screens at 1280 and 390 px in light and dark, English (136 captures). After: the 15 login screens in English, German and Japanese, light and dark, at 1280 and 390 px (180 captures), plus the changed screens at 1280 and 390 px in English. Each capture checks page overflow, clipped labels, modal overflow, unnamed buttons and console errors. The after matrix flagged nothing in the UI: no page overflow, clipped label, modal overflow, unnamed button or console error. Its only 4 flags are the capture script failing to open the row menu for the drain dialog at 390 px in German and Japanese (a selector limitation; the same dialog is captured at 1280 px in every locale and at 390 px in English).
- Pass 1 gaps closed: the stage target dialog at 390 px (`matrix/stage-target-dialog_*_390.png`; focus lands on the stage's current mode) and the planning dispatch card with a mocked planning session (`matrix/planning-dispatch-card_*`).
- Mobile: Jest and React Native Testing Library (new `loginsPass2.test.tsx` and the updated login suites). No screenshots: the store screenshot script needs a Release native build and a demo Admiral, and Maestro needs a Java runtime, which this machine does not have (`java -version` finds none).
- Copy: a scan of the 503 catalog keys the login, target and selection surfaces render, in all nine locales, for em-dashes, implementation names, mixed terms and German formality.

## Comparison review (ML-15.6)

Reference: Hydra's capacity and quota views (`admin-dashboard/src/components/OverviewCapacityCard.jsx` and `views/QuotaQosView.jsx`), the "capacity and distribution visuals" entry of the Pattern Reference Map. They open with a strip of labelled metric cards (label, value, one-line note), then list each pool with a status dot, its name and a bar on one shared track. Compared with them, and with Armada's Captains, Model Profiles and Reliability tabs:

- The Logins tab had no strip; every question needed a scan of the table. Fixed: the summary strip (UX2-1).
- The bars filled with what was used while the text said what was left, so a nearly empty green bar meant "plenty". Hydra and the Captains tab both fill with the quantity they name. Fixed: the bars fill with what is left (UX2-10).
- Login status badges were round pills; the Captains tab, Model Profiles and Reliability use the square `.tag`. On the Captains tab the two shapes sat side by side. Fixed (UX2-11).
- Spacing, page header, table toolbar and typography already come from the shared `PageHeader` and `DataTable`, as on the neighbouring tabs. The dark theme uses the same tokens; the attention card's red edge and the usage level colors read on both backgrounds (`matrix/*_dark_*`).
- The Captains tab showed usage as "% used" chips while Logins said "% left". Fixed: both say "% left" (UX2-26).

## Findings

| ID | Sev | Finding | Steps | Expected | Actual | Screenshot | Status |
|---|---|---|---|---|---|---|---|
| UX2-1 | S2 | No at-a-glance answer for "which login is closest to its weekly limit" (task c) | Open Captains, Logins | The answer without scanning rows | Scan the weekly bar of every row; the usage sort ranks by the tighter window | before/logins-tab_en_light_1280.png | Fixed: summary strip (signed in, needs attention, closest to the weekly and the 5-hour limit), each account a link |
| UX2-2 | S2 | The Add login wizard strands the operator after a successful sign-in (task a) | + Add login, sign in, verify | A clear next action: bind captains | "Signed in." with only Close | before/wizard-verify_en_light_1280.png | Fixed: Next: bind captains; a single bindable captain is preselected |
| UX2-3 | S2 | Home's signed-out alert opens the unfiltered Logins tab (task d) | Home, signed-out alert, View | The logins that need signing in | Every login | before/home-attention_en_light_1280.png | Fixed: `?status=SignedOut` (or Expired) when the logins share one status |
| UX2-4 | S2 | No fix next to a signed-out status; the row click opens Edit (task d) | Logins tab, a signed-out row | One click to the sign-in command | Edit modal; the page was behind the menu's View | before/logins-tab_en_light_1280.png | Fixed: Sign in again link under the status (admins) |
| UX2-5 | S2 | Recovery split across the page and a dialog with the same command; two primary Verify buttons (task d) | Login page of a signed-out login | Command, terminal and verify in one place | Banner with the command, then Sign in and verify opened a dialog repeating it | before/login-detail_en_light_1280.png | Fixed: I have signed in: verify polls inline in the banner; the header Verify is secondary while it shows |
| UX2-6 | S2 | The mission page does not say why that login was chosen (task b) | Mission dispatched to Lowest usage Claude Code | One plain sentence | Facts only, "Selected by the configured strategy", and "Most remaining allowance" next to "Lowest usage" | before/mission-selection_en_light_1280.png | Fixed: the why sentence leads the explanation (Lowest usage, Drain one login first, First available) |
| UX2-7 | S3 | Strategy names differ by surface | Settings, persona strategy, mission card | "Lowest usage", "Drain one login first" everywhere | "Most remaining allowance", "Most used allowance", "Use one login up first" | before/mission-selection_en_light_1280.png | Fixed in the dashboard and mobile (shared maps); the server's own English text waits on the backend wording change |
| UX2-8 | S2 | Drain runs at once and never says which captains stop taking work (dashboard and mobile) | Logins row menu or login page, Drain | A confirmation naming the affected captains | Immediate drain, then a toast | before/logins-tab-menu_en_light_1280.png | Fixed: Drain dialog (dashboard) and confirmation (mobile) listing the captains |
| UX2-9 | S3 | The target preview grows from one line to three as it loads | Dispatch, choose Lowest usage of a runtime | No layout shift | The form below moved down | before/dispatch-target-lowest_en_light_1280.png | Fixed: the preview reserves three lines |
| UX2-10 | S3 | Usage bars filled with what was used while the text said what was left | Logins tab | Bar and text say the same thing | 88% left drawn as a short bar | before/logins-tab_en_dark_1280.png | Fixed on dashboard and mobile |
| UX2-11 | S3 | Login status badges were round pills; the Captains tab uses square tags | Captains tab, Login column next to State | One badge shape | Two shapes side by side | before/captains-list_en_light_1280.png | Fixed |
| UX2-12 | S3 | Accounts broke at the hyphen ("agy-" / "personal@example.com") | Logins tab or Captains tab at 1280 px | The account on one line | Two lines | before/logins-tab_en_light_1280.png | Fixed: one line, ellipsis past 17rem with the full account as the tooltip; phone cards wrap it whole |
| UX2-13 | S4 | "Checked N minutes ago" under every row's bars | Logins tab | Short rows; freshness when it matters | One more line on every row | before/logins-tab_en_light_1280.png | Fixed: shown only when stale |
| UX2-14 | S3 | Login page repeats the account under the title | Login page | Title once, then status and plan | The account twice | before/login-detail_en_light_1280.png | Fixed: the row under the title carries copy, status, plan and the login name when it differs |
| UX2-15 | S3 | Sign-in hints rendered in the danger banner's red | Login page of a signed-out login | Readable body text | Red bullet text | before/login-detail_en_light_1280.png | Fixed |
| UX2-16 | S3 | German mixes "Laufzeit-Anmeldung" with "Runtime-Anmeldung" and the informal "du" with the catalog's "Sie" in the shared reason keys | Mission waiting on a login, German | One term ("Runtime-Anmeldung"), "Sie" | "Die Laufzeit-Anmeldung ... Melde dich ... an" in 7 `usageSelection.reason.*` keys | n/a (catalog scan) | Not fixed: existing catalog keys, which this pass may not change |
| UX2-17 | S4 | Spanish translates the term "Runtime" as "Entorno" while login strings say "runtime" | Persona priorities, Spanish | One term | Both | n/a (catalog scan) | Partly fixed: the target picker now uses "Captain runtime" (UX1-29); the shared "Runtime" key is unchanged |
| UX2-18 | S4 | Some failures fall back to "Save failed." when the server sends no message | Login edit or drain against a server error without a message | What to do next | "Save failed." | n/a | Fixed: the shared `loginFailureText` keeps a server reason, else adds the HTTP status and points at the Admiral log, or, with no answer, at the connection; both end with "try again" (dashboard login dialogs, row actions, captain login field, discovery; mobile login page and API key sheet) |
| UX2-19 | S2 | Mobile had no way to see the login closest to a limit without scrolling every row (task c on mobile) | Mobile, Captains, Logins | The same answer as the dashboard | Rows only; no usage sort | n/a (no mobile screenshots) | Fixed: KPI summary from the shared helper |
| UX2-20 | S4 | Drain dialog's confirm button uses the primary accent, not a warning tone | Drain dialog | A warning tone | Primary blue | after/logins-drain-dialog_en_light_1280.png | Fixed: `btn-danger` on the dashboard and the ConfirmDialog `danger` tone on mobile, like the other destructive confirms |
| UX2-21 | S3 | The Logins summary reads every login (pages of 1000) while the table pages on the server | Logins tab | One aggregate request | One extra unfiltered read on open and refresh (not on filter, sort or page changes) | n/a | Fixed: `GET /api/v1/runtime-logins/summary` (MCP `get_runtime_logins_summary`, SDK `RuntimeLogins.GetSummaryAsync`) returns the counts, the logins that need attention and the closest login per window; the dashboard strip and the mobile summary make that one request |
| UX2-22 | S3 | Persona priority "matches now" counted in the browser (UX1-24, UX1-M17) | Persona priorities | The router's preview | Configured captains counted, whether or not free or eligible | n/a | Fixed: `persona-priorities/preview` for the unsaved list; each row shows matched, can take work and free (dashboard and mobile) |
| UX2-23 | S4 | Dashboard keeps "{{count}} captain(s)" style plurals in the bind button and toasts | Bind captains | "Bind 1 captain" | "Bind 1 captain(s)" | after/wizard-bind-after-verify_en_light_1280.png | Fixed: ICU plurals in the bind button, the bind and delete toasts and the delete dialog, as mobile does |
| UX2-24 | S3 | Stage target dialog could not be reached at 390 px by the capture (pass 1 gap) | Pipeline, stage menu at 390 px | Captured | Not captured | matrix/stage-target-dialog_en_light_390.png | Fixed in the capture (through Edit stages); the dialog fits and focuses the current mode |
| UX2-25 | S3 | Planning dispatch card never captured (pass 1 gap) | Dispatch, Planning, a session with a reply | Captured with the target picker | Not captured | matrix/planning-dispatch-card_en_light_1280.png | Fixed in the capture (mocked session); the picker and preview match Dispatch |
| UX2-26 | S4 | Captains tab says "% used", Logins says "% left" | Captains tab next to Logins | One direction | Two | after/captains-list_en_light_1280.png | Fixed: the Captains tab chip says "% left" (dashboard usage cell and mobile captain rows) |
| UX2-27 | S3 | Logins table scrolled sideways at 390 px (UX1-25) | Logins tab at 390 px | Cards | Inside-table horizontal scroll | before/logins-tab_en_light_390.png | Fixed: cards with labelled fields and labelled filters |

## Pass 1 leftovers (UI)

| ID | Status |
|---|---|
| UX1-25 | Fixed (UX2-27) |
| UX1-26 | Fixed: the stage target dialog focuses the checked mode |
| UX1-27 | Fixed in the UI: plan names are marked not translatable (login page, discovery cards); sign-in notes are shown by catalog key (`noteKeys`, `noteValues`) when the server sends them, else the English note |
| UX1-28 | Fixed: elapsed time counts every second while polling |
| UX1-29 | Fixed: the picker's field is "Captain runtime" (Runtime des Captains) |
| UX1-30 | Fixed: a login wait offers only the Logins fix, not Captain Usage |
| UX1-31 | Fixed: `loginsCompat.ts` is gone; `loginsMobile.ts` re-exports the shared helpers and keeps only the session-scoped open-terminal call and the mobile's extra bind step |
| UX1-M18 | Fixed: busy buttons show a still hourglass under Reduce Motion |
| UX1-M19 | Fixed: ICU plural "1 captain", "3 captains" |
| UX1-M20 | Fixed: the login page's action error can be dismissed |

## Copy review (ML-15.4)

- English: plain operator sentences ("62% of the 5-hour limit left", "Runs as foundation@example.org because ..."), "Lowest usage" and "Drain one login first" everywhere the dashboard and mobile name a strategy, no implementation names and no em-dashes in any of the 503 keys or the 27 added ones (the catalog test checks every locale).
- Spanish, German and Japanese were reviewed by the agent with a fluent-level reading; no native speaker was available in this session, so a native check is still recommended before release. German additions use "Sie", like 352 of the 390 German strings that address the reader. The German shared reason keys use "du" and "Laufzeit-Anmeldung" (UX2-16). Japanese keeps vendor plan names untranslated. Spanish keeps "runtime" in the new strings (UX2-17).
- French, Italian and the three Chinese locales follow the conventions already in the login strings (for example "captain" left untranslated in zh, fr and it, as in "Bind captains").

## Backend support consumed

The backend support was merged from feature/v1.6.0 (25786c86a) into this branch and is used as follows:

1. `sortBy=Usage` and `sortBy=LoginExpiresUtc`: the Logins tab sorts on the server, one page per request; the client fetch-all sort and its helpers are gone. Mobile gains Usage left and Expires in its sort sheet.
2. `POST /api/v1/captain-selection/persona-priorities/preview`: the shared `usePersonaPriorityPreview` hook sends the unsaved list (debounced) and both persona editors show the router's MatchCount, EligibleCount and FreeCount per row, plus a note on rows that are not tried while an earlier priority has a free captain. The browser count (`countPriorityMatches`) is removed.
3. `HostName`: login hosts are labelled from it when the Harbor list does not have the Harbor (dashboard tab, login page, target picker; mobile tab, login page, target picker).
4. `apiKey` no longer in responses: nothing to change; the UI never read it.
5. `NoteDetails`: each note's `Template` (a catalog phrase) is translated and filled with `Parameters`; a note without a template shows its `Text`; an older server's `Notes` show as they are.
6. Strategy labels: `UsageSelectionMessages.json` now matches the terms the UI already uses. The settings panel test expects "Lowest usage" and "Drain one login first". The non-English `usageSelection.mostRemaining`, `usageSelection.mostUsed` and `usageSelection.strategyHint` are left for the coordinator.

The Logins strip's summary route (UX2-21) followed: `GET /api/v1/runtime-logins/summary`.

## Recommendations (remaining)

- UX2-16: change the seven German `usageSelection.reason.*` translations to "Runtime-Anmeldung" and "Sie" (owner of the shared reason catalog).
- UX2-17: one Spanish term for runtime (UX2-23 and UX2-26 are fixed).
- Mobile screenshots: run `scripts/mobile/capture-store-screenshots.sh` on a machine with a Release build, a demo Admiral and a Java runtime for Maestro.
