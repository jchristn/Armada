---
type: "Reference"
title: "How the Admiral serves the dashboard at /dashboard"
description: "ArmadaServer.InitializeDashboard picks dashboardPath (relative to the data dir), else <dataDir>/dashboard with index.html, else dashboard/ next to the executable, else a 503 page that says the dashboard is not built."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:41:52.9909510Z"
slug: "dashboard-served-by-admiral"
category: "cat_muusy8qc_AsjfDxPplXsolcBQsiq"
links: ["dashboard-committed-dist", "isolated-server-for-dashboard-testing", "troubleshooting-common"]
version: "2"
salience: "0.5"
---
src/Armada.Server/ArmadaServer.cs InitializeDashboard: 1) settings.dashboardPath if set (relative paths resolve against DataDirectory) and the directory exists, else warn "configured DashboardPath not found" and continue; 2) <DataDirectory>/dashboard containing index.html (where deploy-dashboard.sh copies the build); 3) a dashboard/ folder next to the server executable with index.html (packaged single-file servers; AppContext.BaseDirectory when Assembly.Location is empty); 4) no build: /dashboard answers 503 with the page in src/Armada.Server/Dashboard/NotBuilt.html (the legacy dashboard was removed in 2.0.0). The i18n catalog and logos are embedded from src/Armada.Core/Resources. Dashboard.StaticFileHandler.SetExternalPath serves the chosen folder with path containment (PathContainment). The React build uses base /dashboard/, so it is reachable at http://localhost:7890/dashboard; /dashboard/i18n/armada.json serves the catalog. For testing a worktree's build, point dashboardPath at <worktree>/src/Armada.Dashboard/dist on an isolated server. CORS allows Content-Type, X-Token, Authorization, X-Armada-Elevation.
