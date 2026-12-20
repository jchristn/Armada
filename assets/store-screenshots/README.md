# Armada mobile store screenshots

Screenshots of the Armada mobile app for the App Store and Google Play listings, captured 2026-12-19 for 2.0.0 and taken again after the chat screens were added. They
are files in the repository only: the images attached in both stores are still those of 1.7.0, until someone uploads
these.

**They are not from a device.** They show the web build of the app (the same screens, drawn by a headless Chromium at
each device's size and pixel density), so there is no status bar, and fonts and controls can differ a little from iOS
and Android. The app reached the server through a local HTTPS proxy under the made-up address
`https://armada.example.com`, so the "Not encrypted" mark of a plain local address does not show. The server is
saved in the app as "Larkspur". To replace them with
device captures before submission, use the sizes and slots below.

**How to take them again.** Start a throwaway review environment (`ARMADA_REVIEW_DIR=<folder>
scripts/common/start-review.sh`), build the web version of the app with
`scripts/mobile/build-web-for-screenshots.sh <work folder> <web folder>`, and run
`scripts/mobile/capture-web-store-screenshots.cjs` (its first lines name the settings: the review folder, the web
folder and a `playwright-core`). The build works on a copy, so the repository is not changed; the copy gets
react-native-web, a stand-in for the secure store and a handle on the router. Before the shots, the capture walks the
tour's first step in Needs You: it releases the seeded freeze, so the line "Work is frozen" does not cover every screen.
On the tablets, 04 opens the VP of Product beside the org chart and 09 the `reviews` login beside the list (a login of
the host's default sign-in, whose detail names no folder of the host).

Every screen is signed in as the admin of the review organization, a VP of Product and its team, which
`scripts/common/start-review.sh` seeds (`docs/REVIEW_2.0.md`). All names, repositories and accounts are fictional; the
logins are seeded `example.com`, `example.org` and `example.net` accounts with nothing behind them. Every PNG is
24-bit with no alpha channel, as both stores require.

| Target | Folder | Viewport and density | Size | Store slot |
| --- | --- | --- | --- | --- |
| App Store iPhone 6.9" | `ios-6.9/` | 440 x 956 at 3 | 1320 x 2868 | `APP_IPHONE_67` |
| App Store iPad 13" | `ipad-13/` | 1032 x 1376 at 2 | 2064 x 2752 | `APP_IPAD_PRO_3GEN_129` |
| Google Play phone | `android-phone/` | 440 x 880 at 2.4545 | 1080 x 2160 | phone screenshots |
| Google Play tablet | `android-tablet/` | 800 x 1280 at 2 | 1600 x 2560 | 7-inch and 10-inch tablet screenshots |

| File | Shows |
| --- | --- |
| `01-needs-you.png` | Needs You: what waits for an answer |
| `02-conversation.png` | A conversation with the VP of Product |
| `03-brief.png` | The weekly brief: what happened, what to decide, and figures |
| `04-organization.png` | The organization: its health, and who reports to whom |
| `05-employee.png` | An employee: what it does and its scorecard |
| `06-release.png` | A release that waits for approval, with the proposed version |
| `07-lineage.png` | Everything one request caused, and how close it is to its limits |
| `08-standing-order.png` | A standing order and its latest wakes |
| `09-logins.png` | Captains hub, Logins tab: the accounts captains run as, with usage left |
| `10-dark.png` | The conversation in the dark theme |

Google Play takes at most eight screenshots per device type: use 01 to 07 and 10. The App Store takes all ten.

## Capturing them on devices

The Maestro flows in `src/Armada.Mobile/e2e/store/` still take the 1.7.0 list of screens: `01-store-sign-in.yaml` signs
in, and `02-store-shots.yaml` opens each screen. Change the second one to the list above first. See
`src/Armada.Mobile/store/README.md` for the procedure. Points learned on 2026-12-04:

- The iOS simulator build must be signed (ad hoc is enough, `CODE_SIGN_IDENTITY=-`). An unsigned build
  (`CODE_SIGNING_ALLOWED=NO`) has no keychain entitlement, so storing the session fails with -34018 and the app shows
  "Authentication failed." even though the server accepted the password.
- Seed the demo with letters and digits only in the reviewer password; Maestro types some punctuation differently.
- Build Android with JDK 17. The JDK 25 bundled with Android Studio fails the native CMake steps.
- Remove any other app that handles `armada://` links (an old `com.armada.mobile` install) or Android shows a chooser.
