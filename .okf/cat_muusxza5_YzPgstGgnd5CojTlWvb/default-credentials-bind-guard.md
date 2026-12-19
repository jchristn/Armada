---
type: "Reference"
title: "No default credentials since 2.0.0, so no bind guard"
description: "The password \"password\" and the token \"default\" of 1.x do not exist any more. The first password is generated (first-sign-in.txt) or comes from ARMADA_INITIAL_ADMIN_PASSWORD; allowDefaultCredentialsOnNetwork is ignored."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:33:34.2059280Z"
slug: "default-credentials-bind-guard"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["initial-admin-password-env", "default-bearer-token-retirement", "password-change-required-flag", "decision-default-password-warn-not-block", "open-o06-new-tenant-default-password"]
version: "2"
salience: "0.5"
---
1.x seeded admin@armada with a documented password and refused to start on a non-loopback rest.hostname while it was in use (F-07). 2.0.0 removes the cause: the account admin@armada (tenant "default") has no password until FirstCredentialService.EnsureAsync gives it one at the first start. It refuses a supplied password that is shorter than 8 characters or is the former default. The setting allowDefaultCredentialsOnNetwork, UnsafeListenerConfigurationException and the field DefaultCredentialsInUse are gone. A new tenant's admin gets the password the creator gives, or a generated one that is shown once. Test: E2E.FirstCredential. See [[initial-admin-password-env]].
