# Armada mobile: store submission checklist

What the App Store and Google Play review needs from this app, checked against the family list in
`~/Code/Agents/requirements/INSTALLERS.md` ("What review needs from every app"). Private values (reviewer
credentials, App Store Connect app id, Apple team id, Play account details) go only in the git-ignored
`store-private.local.md` next to this file and in the consoles, never here.

Status: version 2.0.0 is live on the [App Store](https://apps.apple.com/us/app/armada-ai/id6840046585) (iPhone and
iPad). The Android build is in Google Play review.

## Identity and versions

| Item | Value |
| --- | --- |
| Bundle id and Android package | `ai.latticetech.armada` (permanent once a store record exists) |
| Store name | Armada AI in App Store Connect and Google Play; the app's own name (`name` in `app.config.ts`) is Armada |
| Version | `2.0.0` in `app.config.ts`, the same as the Armada release; `extra.releaseVersion` is shown in Preferences |
| Build numbers | EAS remote versioning, `autoIncrement` on the `preview` and `production` profiles |
| Export compliance | `usesNonExemptEncryption: false` (HTTPS and platform crypto only) |
| Support contact | the support address from the private store notes (`store-private.local.md`), not committed |

## Review checks

**Real content on first launch.** Armada signs in to an Admiral; it has no content of its own. Reviewers use the
demo Admiral described in [`docs/DEMO_ADMIRAL.md`](../../docs/DEMO_ADMIRAL.md) (seeded by `src/Armada.DemoSeed`, run
from `docker/demo/`), which holds representative, fictional fleets, vessels, voyages, missions (including a mixed open
and frontier pipeline with attempts), captains, runtime logins and model profiles. Its address goes in the review
notes; the reviewer account goes in `store-private.local.md` and the consoles.

**Reviewer account.** The demo Admiral's non-admin reviewer user (`reviewer@example.com` by default, tenant
`default`), so the reviewer cannot change the server. Its password is set when the demo is seeded
(`ARMADA_DEMO_REVIEWER_PASSWORD`) and goes only in `store-private.local.md` and the consoles.

**Sign-up (2.0.0).** Accounts are created on the web, not in the app. When the Admiral is part of the hosted Armada
platform, its health reports the account portal (`PortalUrl`) and the sign-in screen shows **Create an account**,
which opens the portal's sign-up page in the browser. A self-hosted Admiral has no portal and the link is not shown;
its accounts are created by that server's administrator.

**Account deletion (Apple 5.1.1(v), Google account deletion).** Because the app links to sign-up, account deletion is
reachable from inside the app: **Menu > Delete account** (the menu drawer's App section on phones, opened from the Menu tab; the sidebar's App
section on iPad and tablets) opens the
portal's Data page in the browser, where the account owner deletes the account (with a grace period, during which it
can be cancelled) and can export the data first. The same section also has **Manage account** and **Subscription**, both portal
pages opened in the browser. These items appear only when the connected Admiral has an account portal. On a
self-hosted Admiral, an administrator deletes users under Settings > Access > Users or in the web dashboard. A sign-in to an
account that is suspended or scheduled for deletion shows a screen saying so, with a button to the portal.

Google's data deletion form asks for a URL: use the portal's Data page (`<portal>/data`).

Review note (App Store "Notes" and Play "App access" instructions):

> IMPORTANT: THIS IS A LIVE SYSTEM. The review server below is the developer's own working Armada server, running on
> their home system, with real fleets, repositories and work in progress. Please look around and try the app freely,
> but do not delete, cancel, change or create anything (fleets, vessels, voyages, missions, captains, users,
> settings), and do not approve or deny pending work. Thank you.
>
> Armada is a client for Armada Admiral, an open-source server that each user installs and runs themselves. It's your
> own server: the app connects only to the Admiral the user adds, and Lattice AI receives none of the data. To review,
> enter the review server address below on the first screen ("Connect to an Admiral"), tap Continue, and sign in
> with the reviewer account provided. The app does not create accounts: each server's
> administrator manages its users and can delete any of them under Settings > Access > Users. The app is free and offers no
> purchases of any kind.

The account links above appear only for an Admiral with an account portal, so the demo Admiral (which has none) does
not show them and the note does not mention them.

**No in-app purchases and no outside purchase paths (Apple 3.1.1, 3.1.3(b)).** The app sells nothing and shows no
plans, prices, promo codes or links to pay. Plans and billing, where they exist, live only on the web portal; the
app's Subscription item opens the portal page without purchase wording or prices. Check each store's current rules on
linking to an external account page before billing ships on the portal. `src/__tests__/storePolicy.test.ts` fails on
purchase wording in the app source and on any purchase, advertising, or tracking package.

**Privacy answers match the binary.** No tracking and no tracking prompt. No analytics, advertising, or crash
reporting SDK. Everything the app sends (sign-in, the push token with platform and device name, app content) goes
only to the Admiral the user configured; Lattice AI receives none of it. App Store privacy answer: Data Not Collected.
Play data safety: no data collected or shared with the developer; data in transit to the user's server uses the
transport the user chose (the app warns on every `http://` server profile).

Decision for the maintainer: the answers above assume the user runs the Admiral. If the store build is pointed at a
hosted Admiral that Lattice AI operates (`ARMADA_MOBILE_HOSTED_ADMIRAL_URL`), account data and app content reach the
developer, and the App Store privacy answers and Play data safety form must be revisited before that build ships.

**Android manifest.** `com.google.android.gms.permission.AD_ID` is in `android.blockedPermissions`, so no library can
merge it in (checked by `src/__tests__/appConfig.test.ts`). Confirm in the merged manifest of the first store build.
Target API level comes from the Expo SDK (57); confirm it meets Google Play's current requirement before the first
upload.

**Permissions and purpose strings.** Face ID (app lock and saved passwords), local network (reaching an Admiral on the
LAN), notifications (asked from a one-time sheet after sign-in, never at launch), biometrics on Android.

## Listing

Store copy is in [store/listing.md](store/listing.md) and the graphics and screenshots in [store/](store/README.md).
