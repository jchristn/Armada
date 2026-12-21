import { readFileSync } from 'node:fs';

const css = readFileSync('./src/App.css', 'utf8');
const page = readFileSync('./src/pages/Executives.tsx', 'utf8');

/** The declarations of the rule that starts a line with exactly this selector. */
function rule(selector: string): string {
  const start = css.indexOf(`\n${selector} {`);
  expect(start, `App.css has no rule for ${selector}`).toBeGreaterThanOrEqual(0);
  return css.slice(css.indexOf('{', start) + 1, css.indexOf('}', start));
}

describe('Executives tab strip CSS contract', () => {
  it('styles the strip that the page renders', () => {
    expect(page).toContain('className="executive-tabs"');
  });

  it('draws no scrollbar beside or under the tabs', () => {
    expect(rule('.executive-tabs')).toMatch(/scrollbar-width:\s*none/);
    expect(rule('.executive-tabs::-webkit-scrollbar')).toMatch(/display:\s*none/);
  });

  it('scrolls sideways only', () => {
    expect(rule('.executive-tabs')).toMatch(/overflow-x:\s*auto/);
    expect(rule('.executive-tabs')).toMatch(/overflow-y:\s*hidden/);
  });

  it('keeps the whole tab inside the strip, so the active underline and the focus ring are not clipped', () => {
    expect(rule('.executive-tabs .page-tab')).toMatch(/margin-bottom:\s*0\s*;/);
  });
});
