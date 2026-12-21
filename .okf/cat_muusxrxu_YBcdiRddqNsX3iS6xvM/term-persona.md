---
type: "Reference"
title: "Persona (1.x) is Employee (emp_) since 2.0.0"
description: "2.0.0 replaced personas with employees: emp_ id, one or more duties, a manager, revisions. The duty decides what a stage must deliver, not the name. Read docs/EMPLOYEES.md and docs/DUTIES.md."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:29:43.4464940Z"
slug: "term-persona"
category: "cat_muusxrxu_YBcdiRddqNsX3iS6xvM"
links: ["term-pipeline", "term-prompt-template", "arch-captain-routing-persona-tier", "rt-verdict-line"]
version: "2"
salience: "0.5"
---
Removed in 2.0.0: the Persona model, prs_ ids, PersonaSeedService, /api/v1/personas, the persona tools and prompt templates named persona.*. Their removed names answer with a removal notice (docs/UPGRADING.md).

In their place: Employee (src/Armada.Core/Models/Employee.cs, prefix emp_). Missions store EmployeeId, EmployeeName and Duty. A pipeline stage names a duty or an employee; StageEmployeeResolver picks who does it. DutyCatalog holds what each duty must deliver. Built-ins are seeded by EmployeeSeedService with prompt templates named employee.*: the CEO (Ask Armada before), VP Engineering, VP Product, Engineering Manager, Software Engineer (Worker), Principal Architect (Architect), QA Engineer (Test Engineer), Code Quality Engineer (Linter), Code Reviewer (Judge), Release Engineer, Product Manager, UX Designer (Usability Engineer) and Technical Writer (Recorder). The old names still find them (docs/EMPLOYEES.md#the-company-structure). Captains filter with AllowedDuties. Every change of a definition writes a revision (erv_).
