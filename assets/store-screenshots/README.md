# Armada mobile store screenshots

Screenshots of the Armada mobile app for the App Store and Google Play listings, captured 2026-12-04 from Release
builds of version 1.7.0 (commit `9336f1ffd`, `main`). They are the ones attached to the App Store version 1.7.0 and to
the Google Play store listing.

Every screen is signed in as the non-admin reviewer of a local demo Admiral seeded with `src/Armada.DemoSeed`
(`docs/DEMO_ADMIRAL.md`). All names, repositories, models and accounts are fictional; the logins are seeded
`example.com`, `example.org` and `example.net` accounts with nothing behind them. Status bar at 9:41 with a full
battery. Every PNG is 24-bit with no alpha channel, as both stores require.

| Target | Folder | Device | Size | Store slot |
| --- | --- | --- | --- | --- |
| App Store iPhone 6.9" | `ios-6.9/` | iPhone 18 Pro Max simulator | 1320 x 2868 | `APP_IPHONE_67` |
| App Store iPad 13" | `ipad-13/` | iPad Pro 13-inch (M5) simulator | 2064 x 2752 | `APP_IPAD_PRO_3GEN_129` |
| Google Play phone | `android-phone/` | Pixel 9 emulator, display overridden to 1080 x 2160 | 1080 x 2160 | phone screenshots |
| Google Play tablet | `android-tablet/` | Pixel Tablet emulator, rotated to portrait | 1600 x 2560 | 7-inch and 10-inch tablet screenshots |

| File | Shows |
| --- | --- |
| `01-home.png` | Dashboard: system status, captains, missions by status |
| `02-voyages.png` | Voyages list |
| `03-voyage-pipeline.png` | A mixed open and frontier voyage: why it is not finished, and its mission tree |
| `04-mission-attempts.png` | Mission detail, Attempts panel: work moved up from an open model to a frontier model |
| `05-reliability.png` | Captains hub, Reliability tab: completion, repairs and tier-ups per model and employee |
| `06-model-profile.png` | The open model's profile and tier |
| `07-approvals.png` | Approvals inbox: reviews waiting and items that need intervention |
| `08-logins.png` | Captains hub, Logins tab: the accounts captains run as, signed in or out, with usage left (on a tablet, the foundation login open beside the list) |
| `09-captain-selection.png` | A mission's captain selection: what it asked for, the strategy, the login it ran as and why |
| `10-voyage-blockers.png` | New in 1.7.0: "Why this voyage is not finished" on a voyage held by several stages |

Google Play takes at most eight screenshots per device type, so the Play listing has 01, 02, 03, 04, 07, 08, 09 and
10 for the phone and the same eight tablet shots for both the 7-inch and 10-inch slots. The App Store sets have all
ten.

## Capturing them again

The Maestro flows are in `src/Armada.Mobile/e2e/store/`: `01-store-sign-in.yaml` adds the demo Admiral and signs in
as the reviewer, and `02-store-shots.yaml` opens each screen and saves 01 to 10. See
`src/Armada.Mobile/store/README.md` for the procedure and the environment values each flow needs. Points learned on
2026-12-04:

- The iOS simulator build must be signed (ad hoc is enough, `CODE_SIGN_IDENTITY=-`). An unsigned build
  (`CODE_SIGNING_ALLOWED=NO`) has no keychain entitlement, so storing the session fails with -34018 and the app shows
  "Authentication failed." even though the server accepted the password.
- Seed the demo with letters and digits only in the reviewer password; Maestro types some punctuation differently.
- Build Android with JDK 17. The JDK 25 bundled with Android Studio fails the native CMake steps.
- Remove any other app that handles `armada://` links (an old `com.armada.mobile` install) or Android shows a chooser.
