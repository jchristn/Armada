import '@testing-library/jest-dom/vitest';
// Loaded first, so that its own cleanup is registered before the audit below: hooks after a test run last one first.
import { cleanup, configure } from '@testing-library/react';
import { configurePageSizeStore } from '../lib/pageSizePrefs';
import { auditAccessibility, formatIssues } from './a11y';

// findBy and waitFor give up after one second by default, which a loaded machine exceeds on a page's first chart.
configure({ asyncUtilTimeout: 10000 });

// The dashboard registers localStorage and the route as the page-size store in main.tsx, which tests do not run.
configurePageSizeStore({
  get: (key) => localStorage.getItem(key),
  set: (key, value) => localStorage.setItem(key, value),
  scope: () => window.location.pathname,
});

// Every test that renders is an accessibility test too: whatever it leaves on the page must pass the audit.
afterEach(() => {
  const issues = auditAccessibility(document);
  // A failed hook stops the ones after it, so the page is cleared here: the next test must not see this one's.
  cleanup();
  if (issues.length > 0) throw new Error(`Accessibility issues in what the test rendered:\n${formatIssues(issues)}`);
});
