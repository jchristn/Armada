---
type: "Reference"
title: "Startup seeding and how built-in records upgrade"
description: "After migrations the Admiral seeds what the database lacks: prompt templates, pipelines, each tenant's built-in employees, deployment environments, fleet actions; unedited built-ins pick up new defaults, edited ones keep user changes, except built-in FullPipeline stages are reset."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:47:27.3766690Z"
slug: "data-seeding-and-builtin-upgrades"
category: "cat_muusy1gt_248CdH2rpykTOPBMtp1"
links: ["term-pipeline", "term-prompt-template", "term-fleet-action", "arch-admiral-startup-sequence"]
version: "2"
salience: "0.5"
---
Order in ArmadaServer.StartAsync after the migrations: the first credential (FirstCredentialService: tenant "default" and admin@armada with a given or generated password, no known token), PromptTemplateService.SeedDefaultsAsync (unchanged built-ins updated, edited ones kept), PipelineSeedService.SeedAsync (WorkerOnly, Reviewed, Tested, FullPipeline, Recorded; FullPipeline's stage list is reset whenever it differs from the shipped definition), EmployeeSeeds.SeedAsync (the built-in organization of each tenant) followed by a revision for each employee whose template changed, DeploymentEnvironmentService.SeedDefaultsAsync, and FleetActionSeedService.SeedAllTenantsAsync (a deleted built-in is never seeded again). Copy FullPipeline to a pipeline of your own to change its stages. Until 2.0.0 personas were seeded in place of employees ([[term-persona]]).
