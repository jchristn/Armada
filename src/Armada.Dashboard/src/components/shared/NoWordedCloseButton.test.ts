/**
 * Dialogs, drawers and viewers close with the shared X (CloseButton), never with a button that says "Close".
 * The allowlist holds buttons that are not a dialog's close control.
 */
const ALLOWED = new Set([
  // "Close" is a lineage action there (let nothing new start), and the confirm button of that action.
  '../../pages/LineageDetail.tsx',
  // Clears the selected usage bucket on the page; not a dialog.
  '../usage/UsageMissionDrilldown.tsx',
  // Changed by the coordinator in its own branch; drop these three lines once that lands.
  './LogViewer.tsx',
  './DiffViewer.tsx',
  './RecordDetailModal.tsx',
]);

const WORDED_CLOSE = [/>\s*\{t\('Close'\)\}\s*</, /\?\s*t\('Close'\)\s*:/, /:\s*t\('Close'\)\s*\}/, />\s*Close\s*<\/button>/];

const SOURCES = import.meta.glob<string>(['../**/*.tsx', '../../pages/**/*.tsx', '!../**/*.test.tsx', '!../../pages/**/*.test.tsx'], { eager: true, query: '?raw', import: 'default' });

describe('no worded Close button in a dialog', () => {
  it('components and pages close dialogs with CloseButton', () => {
    expect(Object.keys(SOURCES).length).toBeGreaterThan(100);
    const offenders = Object.entries(SOURCES)
      .filter(([path]) => !ALLOWED.has(path))
      .filter(([, text]) => WORDED_CLOSE.some((pattern) => pattern.test(text)))
      .map(([path]) => path);
    expect(offenders).toEqual([]);
  });
});
