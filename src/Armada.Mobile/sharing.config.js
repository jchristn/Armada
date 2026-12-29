// What the mobile app and the VS Code extension share with the web dashboard. One list, read by Metro, Jest, ESLint,
// the shared-module test (src/__tests__/sharedModules.test.ts), and the extension's shared-module lint
// (src/Armada.VSCode/eslint.dashboard-shared.config.mjs, `npm run lint:shared` there).
//
// Shared: every non-test module under the dashboard's lib/ folder, plus i18n/catalog.ts, and the whole TypeScript client
// (sdk/typescript), which is a dependency (armada-ai-client) whose source the apps compile themselves. Shared modules must be host-agnostic: no window, document, localStorage, navigator, import.meta, or react-dom.
// Dashboard-only: lib modules that are browser hooks or DOM helpers by nature; the mobile app has its own
// equivalents. Adding a module here needs a reason in the comment next to it.
const path = require('path');

const dashboardSrc = path.resolve(__dirname, '..', 'Armada.Dashboard', 'src');
const clientSrc = path.resolve(__dirname, '..', '..', 'sdk', 'typescript', 'src');
const usageMessagesDir = path.resolve(__dirname, '..', 'Armada.Core', 'Resources');
const i18nDir = path.resolve(__dirname, '..', 'Armada.Core', 'Resources', 'i18n');

const sharedDirs = ['lib'];
const sharedFiles = ['i18n/catalog.ts'];

const dashboardOnly = [
  'lib/dashboardNavigation.ts', // React Router web breadcrumbs and route audit; native navigation uses navModel

  'lib/useDuplicateRequest.ts', // dashboard route/query state; native screens open their own forms
  'lib/chartImage.ts', // canvas and clipboard export of charts
  'lib/dialogA11y.ts', // DOM focus management for HTML dialogs
  'lib/useFocusTrap.ts', // DOM focus trap (re-exports dialogA11y)
  'lib/useAutoRefresh.ts', // per-table interval persisted in localStorage
  'lib/useTablePrefs.ts', // table preferences persisted in localStorage
  'lib/useColumnVisibility.ts', // table column choice persisted in localStorage
  'lib/askListResize.ts', // HTML element sizing and localStorage; native layouts do not use the web sidebar
  'lib/useConversationFolders.ts', // folder state with window timers; native keeps it in ask/useConversationList
  'lib/useFolderDrag.ts', // HTML drag events and document listeners; native drags in Organize
  'lib/useAskUnreadCount.ts', // dashboard WebSocketContext and window timers; native uses its own unread state
  'lib/useInboxCount.ts', // bound to the dashboard WebSocketContext; mobile uses lib/inboxSummary.ts
  'lib/observability.ts', // links to the Grafana, Prometheus and Tempo of the page's host, set at the web build
  'lib/useLiveRefresh.ts', // bound to the dashboard WebSocketContext
];

module.exports = {
  sharedRoots: { dashboardSrc, clientSrc, i18nDir, usageMessagesDir },
  sharedDirs,
  sharedFiles,
  dashboardOnly,
};
