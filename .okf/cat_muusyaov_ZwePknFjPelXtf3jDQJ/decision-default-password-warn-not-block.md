---
type: "Project"
title: "First password: none is known in advance"
description: "Since 2.0.0 there is no default password or token. The first administrator's password is generated and shown once, or comes from ARMADA_INITIAL_ADMIN_PASSWORD."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:24:13.7123710Z"
slug: "decision-default-password-warn-not-block"
category: "cat_muusyaov_ZwePknFjPelXtf3jDQJ"
links: ["pref-tui-ux-expectations"]
version: "2"
salience: "0.5"
---
This replaces the 1.0 decision to warn about the default password and not to block it. A new installation creates admin@armada with a generated password, prints it once, and keeps it in first-sign-in.txt in the data directory until the first sign-in. An upgrade disables the old default password and deletes the default token. An installation nobody signs in to redeems ARMADA_ENROLLMENT_CODE once for a personal token. The owner's wish still holds that the TUI does not force a password change. See docs/UPGRADING.md and SECURITY.md.
