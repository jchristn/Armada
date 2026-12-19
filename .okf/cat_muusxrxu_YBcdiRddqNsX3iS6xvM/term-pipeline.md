---
type: "Reference"
title: "Pipeline: ordered stages (ppl_) and the built-in pipelines"
description: "Pipeline (ppl_) = ordered PipelineStage list; a stage names a duty or an employee, may need a review, and may have checks and a time budget. The list of built-ins is in docs/PIPELINES.md."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:29:51.0486220Z"
slug: "term-pipeline"
category: "cat_muusxrxu_YBcdiRddqNsX3iS6xvM"
links: ["term-persona", "arch-pipeline-resolution", "arch-pipeline-stage-handoff", "arch-review-gates"]
version: "2"
salience: "0.5"
---
Pipeline (src/Armada.Core/Models/Pipeline.cs) has PipelineStage rows (pps_) with an order, a duty or an employee, a captain target, checks, a review gate and time limits. Built-ins are seeded by PipelineSeedService; docs/PIPELINES.md lists them. The Release pipeline runs only as a release and cannot be dispatched.

Resolution: the pipeline of the dispatch, else the vessel's, else the fleet's, else WorkerOnly ([[arch-pipeline-resolution]]). Each mission gets a chain of stage missions, and StageEmployeeResolver decides who does each stage. A pipeline can also be composed for one voyage (POST /api/v1/pipelines/compose).
