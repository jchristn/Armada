---
type: "Reference"
title: "Tenant, User, Credential: the multi-tenant identity model"
description: "TenantMetadata (ten_), UserMaster (usr_), Credential (crd_, with a kind: Session, Personal, Harness, Harbor, Provisioning); roles IsAdmin (global) / IsTenantAdmin / regular; every operational row carries TenantId and UserId."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:30:38.4318900Z"
slug: "term-tenant-user-credential"
category: "cat_muusxrxu_YBcdiRddqNsX3iS6xvM"
links: ["api-rest-auth-headers", "data-tenant-ownership-columns"]
version: "2"
salience: "0.5"
---
Terms (src/Armada.Core/Models): TenantMetadata (ten_), UserMaster (usr_; Email, password hash, IsAdmin, IsTenantAdmin, IsProtected), Credential (crd_; a token of one kind that belongs to a user of a tenant; the database holds its hash).

Roles: IsAdmin=true global system admin (all tenants); IsTenantAdmin=true admin within one tenant (users, credentials, all tenant rows); regular user = own rows plus tenant-wide config. Seed: tenant "default" and user admin@armada, whose first password is given or generated ([[default-credentials-bind-guard]]); no known token. Creating a tenant seeds a protected admin@armada tenant admin.
Data scoping: Category A owned entities (fleets, vessels, voyages, captains, missions, docks, events, merge entries, objectives) - regular users see own rows; Category B shared config (model endpoints, playbooks, skills, prompt templates, employees, pipelines, workflow/project profiles, runbooks, memories) carry ScopeEnum TenantWide or UserSpecific. Cross-tenant access returns 404. Auth details belong to the security category. See [[api-rest-auth-headers]].
