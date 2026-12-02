# UX pass 1 (requirements conformance) for runtime logins, 1.6.0

Phase 14 (ML-14.1 to ML-14.6) of `archive/MULTIPLE_HARNESS_LOGINS_PLAN.md`, run on 2026-11-28 from commit 8c47d06ec on branch `worktree-agent-a14c42ea2b4a8e7c9`. Dashboard findings are `UX1-<n>`, mobile findings `UX1-M<n>`. Severity: S1 blocks release, S2 must fix, S3 should fix, S4 polish. All data was mocked with example.com, example.org and example.net accounts.

Screenshots are in `benchmarks/results/1.6.0/ux-pass-1/` (git-ignored); this committed copy leaves them out.

## Summary

No S1 findings. Dashboard: 8 S2, 12 S3 and 13 S4. Every S2 is fixed, 10 of the 12 S3 are fixed (the two left need backend work) and 5 of the 13 S4 are fixed. Mobile: 8 S2, 9 S3 and 4 S4. Every S2 is fixed, 8 of the 9 S3 are fixed (the one left needs the same backend work) and 1 of the 4 S4 is fixed.

## How it was checked

- Dashboard: the production build served by `vite preview`, with every `/api/v1` call answered by a Playwright route mock (a throwaway script based on `ux-dev/qa.mjs`, not committed). 32 screens: every route in the route inventory; each Add login wizard step, plus the create and verify failures; the captain modal with a login; the target picker in the captain, login, runtime and lowest-usage modes, plus a blocked preview; the stage target dialog; the persona priorities; the three open-terminal outcomes; and the empty and error states. Each was captured at 1280, 768 and 390 px, in light and dark, in English, German and Japanese: 576 captures. Every capture also checked page overflow, clipped labels, modal overflow, unnamed buttons and console errors. The fixed screens were then captured again at 1280 and 390 px.
- Roles: admin, tenant admin and a plain user, nine screens each.
- Accessibility: keyboard-only through the wizard and target picker, the focus ring, usage bar names, status badges and reduced motion.
- Mobile: Jest and React Native Testing Library only. No screenshots: the store screenshot script needs a Release native build and a running demo Admiral, and Maestro needs Java, which is not installed.
- Not captured: the stage target dialog at 390 px (the capture script could not reach the row menu at that width; it was captured at 1280 and 768 px). The planning dispatch card was not captured either, because it needs a live planning session; it is covered by unit tests. Proxy, TUI, Helm, VS Code and Harbor were not part of this pass (ML-14.5 parity is only partly done: dashboard and mobile share terms and reason keys).

The automated checks over the 576 captures found no page-level horizontal overflow, no clipped labels, no modal overflow and no unnamed buttons. The only console error came from a mocked record without a status (UX1-19).

## Dashboard findings

| ID | Sev | Finding | Steps | Expected | Actual | Status |
|---|---|---|---|---|---|---|
| UX1-1 | S2 | Logins tab made two requests per row | Open Captains, Logins | One list request that carries usage (`includeUsage`) | A usage and a bound-captains request per row, about 50 extra per page of 25 | Fixed: `includeUsage` rows and one captain list for the counts (47e4194a5) |
| UX1-2 | S2 | Usage and expiry sort covered one page only | Sort by Usage left or Expires with more than one page of logins | Every matching login sorted, then paged | Only the shown page was reordered, with a note saying so | Fixed: reads every matching login (pages of 1000) and pages on the client (47e4194a5) |
| UX1-3 | S2 | Wizard showed Antigravity, OpenCode and Pi as "Not checked" | Add login, Admiral host, Next | Installed or not installed for every harness | The doctor checks five runtimes, so three stayed unchecked | Fixed: `GET /api/v1/runtimes/installed`, doctor fallback for older servers (47e4194a5) |
| UX1-4 | S2 | Captain Login picker listed every host | Edit a captain that launches on a Harbor | Only logins on its launch host | Every host was offered; another host failed on save with a mismatch | Fixed: `LaunchHarborId` and `LaunchesOnAdmiral` filter the picker (47e4194a5) |
| UX1-5 | S3 | No exact "matches now" in the target preview | Dispatch, choose a login target | Matched and eligible counts | Only "will run on" or "would wait" | Fixed: "Matches now: N of M captains can take it" from `CandidateCount` and `EligibleCount` (47e4194a5) |
| UX1-6 | S2 | Open terminal button was disabled | Login page of a signed-out login on a host that can open terminals | A working button | Disabled, "not available from the dashboard yet" | Fixed: `POST .../open-terminal`; opened, not opened (host reason and command) and unsupported-host messages (47e4194a5) |
| UX1-7 | S2 | New blocker reasons had no text or clearing action | A mission held by a drained login, or by a Harbor without runtime-login support | The shared reason and the action that clears it | Generic routing text and no action | Fixed: `LoginInactive` (Open Logins), `HarborLacksRuntimeLogins` (Open Harbors) (47e4194a5) |
| UX1-8 | S3 | Drain toast ignored the new response fields | Drain a login twice | Full running count; "already drained" the second time | Count of the first 1000 ids; the same message every time | Fixed: `RunningMissionCount`, `Changed` (47e4194a5) |
| UX1-9 | S2 | Planning dispatch card had no target picker | Planning session, Dispatch From Session | Who runs it picker sending `CaptainTarget` | A note to use Open In Dispatch | Fixed (47e4194a5) |
| UX1-10 | S3 | Login reason text was hardcoded English per surface | Selection card or preview with a login reason | The shared `usageSelection.reason.*` catalog keys | Separate English strings that drifted from the catalog | Fixed (47e4194a5) |
| UX1-11 | S2 | Settings missed the 1.6.0 switches | Settings, Runtime Logins and Usage selection | VerificationEnabled, RenewalEnabled, AdmiralOpensSignInTerminal, ApiKeyWindowHours | Not shown | Fixed (47e4194a5) |
| UX1-12 | S3 | Runtime logins settings saved the whole group | Change one field and save | Only changed members sent | The whole group, overwriting a change made meanwhile | Fixed: partial update (47e4194a5) |
| UX1-13 | S4 | Unbind sent an empty string | Set a captain to Host default login | Explicit null `LoginId` | `""` (accepted, but unlike the SDK) | Fixed (47e4194a5) |
| UX1-14 | S3 | Login page hid load failures | Login page when the captains or usage read fails | An error with Retry | An empty captains table; usage failure without retry | Fixed |
| UX1-15 | S3 | Row actions off screen at 1280 px | Logins tab at 1280 px | Actions visible without scrolling the table | Expires, Last verified and Actions needed a horizontal scroll | Fixed: Mode and Last verified hidden by default (Select Columns), narrower usage cell |
| UX1-16 | S4 | Open sign-in terminal button touched its message | Open sign-in terminal | A spaced row | No gap | Fixed |
| UX1-17 | S4 | Settings switches touched their labels | Settings, Runtime Logins | A gap between box and label | No gap | Fixed |
| UX1-18 | S4 | Waiting card repeated the reason | Pending mission held by a login reason | The reason once, plus the action | The same sentence twice | Fixed |
| UX1-19 | S4 | A missing status crashed a page | Render a record without a status (seen only with mocked data) | The page renders | `StatusBadge` threw and blanked the page | Fixed: a missing status renders nothing |
| UX1-20 | S3 | Persona priorities showed wire names and untranslated labels | Persona page in German or Japanese | "Claude Code" and translated labels | "ClaudeCode"; Default Captain, Escalation ladder and two "None" texts in English | Fixed |
| UX1-21 | S3 | Captains list showed wire runtime names | Captains tab | "Claude Code" | "ClaudeCode" | Fixed (wire name kept in the tooltip) |
| UX1-22 | S3 | Record totals untranslated in every table | Any table in German or Japanese | "7 Einträge", "7 件" | "7 records" | Fixed |
| UX1-32 | S3 | Usage level words ran into the next column in German | Logins tab in German at 1280 px | Percent and level word inside the cell | "23% übrig Warnung" overlapped the Captains column | Fixed: the level word sits under the percent |
| UX1-23 | S3 | Backend: no server sort by usage or expiry | Sort the Logins tab by usage | Server sort keys for usage and expiry | `sortBy` takes CreatedUtc, Name and LastVerifiedUtc only, so the tab reads every login (capped at 10,000) | Not fixed (backend) |
| UX1-24 | S3 | Backend: no eligibility preview per persona priority | Persona priority editor | "Matches now" from the router | Counted in the browser from configured captains (mobile UX1-M17 too) | Not fixed (backend) |
| UX1-25 | S4 | Logins table scrolls sideways on phones | Logins tab at 390 px | Status and usage visible | Inside-table horizontal scroll, like other Armada tables | Not fixed |
| UX1-26 | S4 | Stage target dialog focuses Automatic, not the chosen mode | Edit a stage target | Focus on the checked option | Focus ring on Automatic | Not fixed |
| UX1-27 | S4 | Vendor plan name translated; server sign-in notes in English | Login page in Japanese | "Max" kept; notes localized | "最大"; note in English | Not fixed |
| UX1-28 | S4 | Verify poller shows "attempt 1, 0 s" after the first result | Wizard verify with a signed-out result | Elapsed time counts | 0 s | Not fixed |
| UX1-29 | S4 | German mixes "Laufzeit" and "Runtime" in the target picker | Dispatch in German | One term | Both | Not fixed |
| UX1-30 | S4 | Waiting card offers Captain Usage for login reasons | Mission held by a login reason | The Logins action only | An extra Captain Usage button | Not fixed |
| UX1-31 | S4 | Mobile keeps stand-ins for the shared helpers | Read `src/Armada.Mobile/src/screens/captains/logins/loginsCompat.ts` | The shared dashboard helpers | Local copies of the usage summary, reason and open-terminal helpers | Not fixed |
| UX1-33 | S4 | Route inventory names `/voyages/new` | Read Phase 9 of the plan | `/voyages/create` | The plan says `/voyages/new`, which opens a voyage named "new" | Not fixed (plan text, not edited by this pass) |

## Mobile findings

| ID | Sev | Finding | Status |
|---|---|---|---|
| UX1-M1 | S2 | Logins tab made a usage and a captain-count request per row | Fixed (`includeUsage`, one captains read) |
| UX1-M2 | S2 | Captain Login field offered every host's logins | Fixed (launch host) |
| UX1-M3 | S2 | Login reasons in hardcoded English; LoginInactive and HarborLacksRuntimeLogins fell back to routing text | Fixed (shared keys) |
| UX1-M4 | S2 | No clearing action for a drained login or a Harbor without login support | Fixed |
| UX1-M5 | S2 | No Open sign-in terminal on login detail | Fixed (opened, not opened, unsupported host) |
| UX1-M6 | S3 | Drain message ignored the full count and "already drained" | Fixed |
| UX1-M7 | S3 | No exact "matches now" counts in the target preview | Fixed |
| UX1-M8 | S2 | Planning dispatch had no Who runs it picker | Fixed |
| UX1-M9 | S2 | Settings lacked the three 1.6.0 switches | Fixed |
| UX1-M10 | S2 | Usage selection settings would show "undefined" for ApiKeyWindowHours from an older server | Fixed |
| UX1-M11 | S3 | RuntimeLogin push category label and description untranslated | Fixed |
| UX1-M12 | S3 | Usage bars read "38%" to a screen reader while showing "62% left" | Fixed |
| UX1-M13 | S3 | Sign-in command copy gave no checkmark feedback | Fixed (login id copy still toast-only) |
| UX1-M14 | S3 | Login detail failures had no retry | Fixed |
| UX1-M15 | S3 | Logins tab had no sort control | Fixed (server sorts) |
| UX1-M16 | S3 | `npm run lint` failed on the Logins E2E seed script | Fixed |
| UX1-M17 | S3 | Persona "matches now" ignores status and availability | Not fixed (needs a backend preview per priority, UX1-24) |
| UX1-M18 | S4 | Verify spinner ignores Reduce Motion | Not fixed |
| UX1-M19 | S4 | "{{count}} captain(s)" is a fake plural | Not fixed |
| UX1-M20 | S4 | Login detail error banner cannot be dismissed | Not fixed |
| UX1-M21 | S4 | Moving a captain to another host kept the old host's login | Fixed |

## Role pass (ML-14.3)

Admins and tenant admins see `+ Add login`, Verify, Edit, Bind captains, Sign-in help, Drain, Delete, Open sign-in terminal, Change login on the captain page, and Edit stages on pipelines. A plain user sees the logins, their status and usage, and only View and View JSON. That user gets no Verify, Edit, Drain or Delete, no sign-in command or terminal, no Change login and no stage editing. The dispatch target picker stays available to them. This matches `docs/REST_API.md`: every login write, sign-in and open-terminal route needs TenantAdmin, and the server refuses anyone else.

## Accessibility pass (ML-14.4)

- The wizard works by keyboard alone. Focus stays inside the dialog, cycling through the radio group, Next, Cancel and Close, and Escape closes it. Every focused control shows the shared 2 px focus ring.
- In the target picker, the arrow keys move between modes, and the focused segment shows a ring.
- Usage bars are `progressbar` elements named "5-hour usage" and "Weekly usage", with value text such as "12% used, 88% left, Normal". Status badges carry a symbol and a word, so color is never the only signal.
- The verify spinner stops under reduced motion, and the attempt text still shows progress.

## Recommendations for Joel (remaining S3 and S4)

- UX1-23, UX1-24 and UX1-M17 (backend): add usage and expiry sort keys to the runtime login list, and a per-priority eligibility preview. Then the Logins tab and the persona editors can stop computing these in the client.
- UX1-25: show the Logins table as cards (account, status, usage) on phones in pass 2.
- UX1-26, UX1-28, UX1-29, UX1-30 and UX1-M18 to UX1-M20: small polish items for pass 2.
- UX1-27: mark vendor plan names as not translatable, and send the server sign-in notes as catalog keys.
- UX1-31: replace the mobile stand-ins with the shared dashboard helpers, which exist now.
- UX1-33: correct `/voyages/new` to `/voyages/create` in the plan's route inventory.

