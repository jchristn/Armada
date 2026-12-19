---
type: "Reference"
title: "TUI login: email and token modes, localhost prefill, 401 handling"
description: "Email Login (tenant lookup, picker, password) or Token Login (a session or a personal token, validated by whoami); a localhost profile prefills the email only; F2 switches modes; the session is shared with armada login."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:38:49.6786000Z"
slug: "tui-login-and-localhost-prefill"
category: "cat_muusy6u1_4Vvpt2hqa8Tq0ckAAxs"
links: ["tui-credential-store", "tui-preferences-and-profiles", "password-change-required-flag", "pref-tui-ux-expectations"]
version: "2"
salience: "0.5"
---
Screens/LoginView.cs (LoginStepEnum) mirrors the dashboard login. Email Login: email, tenant lookup, tenant picker when several match, password. Token Login: a session or a personal token, validated with whoami. F2 switches mode; Ctrl+R reveals a masked field; Tab/Shift+Tab cycle Server, mode, field, buttons, Language, Theme (language and theme work before sign-in).

Localhost prefill (Services/LocalAdmiralDefaults.cs, read-only): when the profile URL is this machine, the email is admin@armada (or the last account for that profile) and nothing else is filled in. A new install's default profile uses the admiralPort of the local settings.json. The password is the one the Admiral printed at its first start (first-sign-in.txt) or ARMADA_INITIAL_ADMIN_PASSWORD; the default password and the API key that 1.x filled in are gone. Server picker: e/E edits name and URL; saving an edit to the current server reconnects; "Add server...".

The TUI and `armada login` share one session per profile in the OS keychain or a file only the user can read. A later 401 returns to login with "Your session expired. Sign in again."; File > Sign out forgets it.
