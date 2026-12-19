---
type: "Reference"
title: "PasswordChangeRequired: a session of an account that has no password yet"
description: "authenticate and whoami return PasswordChangeRequired when the signed-in person has no password, for example after a one-time code; the clients ask for one. It flags the session and does not block it."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:33:52.3213810Z"
slug: "password-change-required-flag"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["decision-default-password-warn-not-block", "default-credentials-bind-guard", "open-o17-user-update-no-current-password", "tui-login-and-localhost-prefill"]
version: "2"
salience: "0.5"
---
AuthenticationService sets PasswordChangeRequired = !user.HasPassword() for a session. That is the state after signing in with a one-time code (an upgraded installation whose admin still had the default password of 1.x, or an invited user). The dashboard shows PasswordChangeRequired.tsx and the mobile app PasswordChangeScreen.tsx; the session itself is not blocked. Self-service change: PUT /api/v1/account/password (asks for the current password when there is one). There is no default password since 2.0.0 ([[default-credentials-bind-guard]]).
