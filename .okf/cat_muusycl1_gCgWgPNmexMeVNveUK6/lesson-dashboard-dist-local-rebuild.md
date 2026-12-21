---
type: "Project"
title: "run-local.sh rebuilds dashboard dist/ and dirties the committed files"
description: "Until dist/ left the repository, run-local.sh rebuilt committed dashboard assets in the main checkout. dist/ is now in .gitignore, so there is nothing to commit or restore."
timestamp: "2026-10-05T05:26:09.9351400Z"
created: "2026-10-05T05:26:09.7398650Z"
slug: "lesson-dashboard-dist-local-rebuild"
category: "cat_muusycl1_gCgWgPNmexMeVNveUK6"
version: "1"
salience: "0.5"
---
History: src/Armada.Dashboard/dist/ used to be committed, and scripts/macos/run-local.sh rebuilt it, which left hashed asset changes in the working tree. dist/ is build output now and is in .gitignore ([[dashboard-committed-dist]]). node_modules is never committed either.
