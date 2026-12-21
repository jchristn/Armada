---
type: "Project"
title: "O-06 (Medium, open): new tenants seed admin@armada with the default password"
description: "Closed (F-37): the creator of a tenant supplies AdminPassword, or a random password is generated and returned once."
timestamp: "2026-10-05T05:36:19.8558760Z"
created: "2026-10-05T05:36:19.2810960Z"
slug: "open-o06-new-tenant-default-password"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["default-credentials-bind-guard", "password-change-required-flag"]
version: "1"
salience: "0.5"
---
Until F-37, POST /api/v1/tenants (AdminOnly) made admin@armada with the default password in the new tenant. Now the creator supplies AdminPassword, or a random password is generated and returned once (TenantCreateResult.AdminPassword); the dashboard and TUI show it once in a copyable dialog. docs/SECURITY_REVIEW.md, O-06.
