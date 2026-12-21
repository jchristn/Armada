---
type: "Reference"
title: "Dashboard dist/ is not committed; the deploy scripts build it"
description: "src/Armada.Dashboard/dist is build output and is not committed; deploy-dashboard.sh builds it with npm, or deploys the dist/ of an earlier build when Node is missing, into ~/.armada/dashboard."
timestamp: "2026-10-05T05:41:41.5287370Z"
created: "2026-10-05T05:41:40.6200020Z"
slug: "dashboard-committed-dist"
category: "cat_muusy8qc_AsjfDxPplXsolcBQsiq"
links: ["dashboard-build-and-test-commands", "dashboard-served-by-admiral", "source-install-scripts"]
version: "1"
salience: "0.5"
---
dist/ is in .gitignore. The Docker images, the release workflow and the deploy scripts build it from source. scripts/common/deploy-dashboard.sh (wrappers per OS; Windows deploy-dashboard.bat) honors --insecure, runs npm run build, and on failure reinstalls node_modules with npm ci and builds once more. Without Node.js it deploys the dist/ left by an earlier build, and fails when there is none. Install, update, publish-server and run-local call it (skip with ARMADA_SKIP_DASHBOARD=1).
