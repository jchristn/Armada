# Store screenshots and graphics

Assets for the App Store and Google Play listings of Armada (see `../APP_STORE_SUBMISSION.md` and `listing.md`).
Every PNG is 24-bit (no alpha) except the Play icon, as the stores require.

## Google Play graphics (generated)

| File | Size | Shows |
| --- | --- | --- |
| `play-icon-512.png` | 512 x 512 | The app icon (`../assets/images/icon.png`) at 512 |
| `feature-graphic.png` | 1024 x 500, 24-bit | Dark slate gradient, the Armada logo, "Armada", and "Your fleet of AI coding agents, from your phone" |

Regenerate both with `scripts/mobile/generate-store-graphics.sh` (macOS, needs Google Chrome); the feature graphic is
rendered from `source/feature-graphic.html`.

## Screenshots

**Current set (1.7.0, captured 2026-12-04):** `assets/store-screenshots/` at the repository root, four targets (iPhone
6.9", iPad 13", Android phone and Android tablet) and ten shots each, including `10-voyage-blockers.png`. Those are the
images attached to the App Store version and the Google Play listing; see that folder's README. The PNGs in this
folder are the earlier 1.5.0 and 1.6.0 captures, kept for reference.

Captured from Release builds (iOS simulator, Android emulator) signed in as the non-admin reviewer of a local demo
Admiral seeded with `src/Armada.DemoSeed` (see `docs/DEMO_ADMIRAL.md`). Every name, repository, model and account in
them is fictional (the runtime logins are seeded `example.com`, `example.org` and `example.net` accounts with nothing
behind them). Status bar at 9:41; 24-bit PNG with no alpha. 01 to 07 were captured 2026-11-27; on 2026-11-28 (1.6.0
runtime logins and captain targets) 08 and 09 were added and every shot whose screen changed was captured again: 01,
02 and 05 on all three targets (the demo's new voyage, captains and missions; the Logins tab in the Captains hub), and
03, 04 and 06 on the iPad, whose list beside the detail and Captains hub tabs changed too.

| Target | Folder | Device | Size |
| --- | --- | --- | --- |
| App Store iPhone 6.9" | `ios-6.9/` | iPhone 18 Pro Max simulator | 1320 x 2868 |
| App Store iPad 13" | `ipad-13/` | iPad Pro 13-inch (M5) simulator | 2064 x 2752 |
| Google Play phone | `android-phone/` | Pixel emulator with the display at 1080 x 2160 | 1080 x 2160 |
| Google Play tablet (1.7.0) | `assets/store-screenshots/android-tablet/` | Pixel Tablet emulator (AVD `Armada_Tablet`) rotated to portrait | 1600 x 2560 |

| File | Shows |
| --- | --- |
| `01-home.png` | Dashboard: system status, captains, missions by status |
| `02-voyages.png` | Voyages list |
| `03-voyage-pipeline.png` | One mixed open and frontier voyage and its mission tree |
| `04-mission-attempts.png` | Mission detail, Attempts panel: work of an open model tiered up to a frontier model |
| `05-reliability.png` | Captains hub, Reliability tab: completion, repairs and tier-ups per model and employee |
| `06-model-profile.png` | The open model's profile and tier |
| `07-approvals.png` | Approvals inbox: reviews waiting and items that need intervention |
| `08-logins.png` | Captains hub, Logins tab: the Claude Code, Codex, Antigravity and Gemini accounts captains run as, signed in or signed out, with the 5-hour and weekly usage left (on the iPad, the foundation login open beside the list) |
| `09-captain-selection.png` | A mission from the voyage "Spread work across Claude Code logins": what it asked for, the lowest-usage strategy, the login it ran as with its band and percent left, and why |
| `10-voyage-blockers.png` | 1.7.0 only: the voyage "Redesign the storefront checkout" and why it is not finished |

On iOS every `armada://` link opened with `simctl openurl` raises an "Open in Armada?" prompt, so the shots are driven
with Maestro (`openLink`, then tap Open) rather than `scripts/mobile/capture-store-screenshots.sh` alone. The flows are
in `../e2e/store/`: `01-store-sign-in.yaml` adds the demo Admiral (`SERVER_URL`, `http://10.0.2.2:<port>` from the
Android emulator) and signs in as the reviewer (`REVIEWER_PASSWORD`), and
`02-store-shots.yaml` opens each screen and saves 01 to 09, for example:

```bash
maestro --device <udid> test --test-output-dir <raw> -e APP_ID=<bundle id> -e MISSION_ID=... -e VOYAGE_ID=... \
  -e PROFILE_ID=... -e LOGIN_ID=... -e LAST_LOGIN_ID=<work@example.net login> \
  -e SELECTION_MISSION_ID=<a mission of "Spread work across Claude Code logins"> \
  -e BLOCKED_VOYAGE_ID=<the voyage "Redesign the storefront checkout"> src/Armada.Mobile/e2e/store/02-store-shots.yaml
```

Each PNG then goes through JPEG and back with `sips` to drop the alpha channel. The Android shots are taken with the
emulator display overridden to 1080 x 2160 (`adb shell wm size 1080x2160`) and the System UI demo mode on (clock
09:41, full battery, Wi-Fi). The app keeps its own theme setting, so the simulator appearance switch does not produce
a dark shot.
