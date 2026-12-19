---
type: "Reference"
title: "There is no \"default\" bearer token since 2.0.0"
description: "A fresh install has no known password and no known token. The seeded credential \"default\" of 1.x no longer works; create a token with armada token create or redeem an enrollment code."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:33:44.9416740Z"
slug: "default-bearer-token-retirement"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["default-credentials-bind-guard", "initial-admin-password-env", "password-change-required-flag"]
version: "2"
salience: "0.5"
---
1.x seeded a credential with the bearer token "default" and retired it when the admin password changed. 2.0.0 seeds no credential. FirstCredentialService (src/Armada.Core/Services/FirstCredentialService.cs) gives the first administrator a way in: the password of ARMADA_INITIAL_ADMIN_PASSWORD, a generated password on a new install, or a one-time code on an upgraded one that still had the default password. The value is printed once and kept in first-sign-in.txt in the data directory until the first sign-in.

A script needs a personal token: `armada token create`, or POST /api/v1/credentials from a signed-in, elevated person. An installation that nobody signs in to can set ARMADA_ENROLLMENT_CODE (at least 20 characters) and redeem it once with `armada token enroll --redeem`. Test: E2E.FirstCredential.
