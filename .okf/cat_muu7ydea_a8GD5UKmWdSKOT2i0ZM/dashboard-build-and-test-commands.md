---
type: "Reference"
title: "Dashboard: npm ci, build, Vitest, and commit dist/"
description: "In src/Armada.Dashboard: npm ci && npm run build && npm run test:run; node_modules and dist/ are per machine and not committed."
timestamp: "2026-10-05T05:27:51.8407390Z"
created: "2026-10-05T05:27:51.4945430Z"
slug: "dashboard-build-and-test-commands"
category: "cat_muu7ydea_a8GD5UKmWdSKOT2i0ZM"
links: ["dashboard-committed-dist", "dashboard-tests-vitest", "ci-workflow-ci-yml"]
version: "1"
salience: "0.5"
---
cd src/Armada.Dashboard
  npm ci            # node_modules is not committed; install per machine (a foreign/stale node_modules breaks the toolchain)
  npm run build     # tsc && vite build -> dist/
  npm run test:run  # vitest run (jsdom, threads pool, setup src/test/setup.ts)
`npm test` runs Vitest in watch mode; `npm run dev` starts the Vite dev server.

dist/ is build output and is in .gitignore. CI's dashboard-build job runs npm ci and the build on every push; Vitest runs in full.yml. security.yml also runs `npm audit --audit-level=high`.
