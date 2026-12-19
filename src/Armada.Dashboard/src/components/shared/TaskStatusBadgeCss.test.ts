import { readFileSync } from 'node:fs';

const css = readFileSync('./src/App.css', 'utf8');
const badge = readFileSync('./src/components/shared/StatusBadge.tsx', 'utf8');

/** The rule whose list of selectors has this one, whatever else the list holds. */
function rule(selector: string): string {
  for (const block of css.split('}')) {
    const [selectors, body] = block.split('{');
    if (body?.includes('--tag-') && selectors.split(',').some((one) => one.trim() === selector)) return body;
  }
  throw new Error(`No rule colors ${selector}`);
}

describe('Background task status badge styling', () => {
  it('keeps the shared StatusBadge tag classes for task status', () => {
    expect(badge).toContain('className={`tag ${normalized} ${className}`.trim()}');
  });

  it('colors a Running job like every other in-progress status', () => {
    // Jobs reports Running, Succeeded, Failed, Cancelled and Queued. Before this mapping a Running badge
    // fell back to the neutral .tag default and read as "no state", unlike Working everywhere else.
    const working = rule('.tag.running');
    expect(working).toMatch(/background:\s*var\(--tag-working-bg\)/);
    expect(working).toMatch(/color:\s*var\(--tag-working-fg\)/);
  });

  it('colors a Succeeded job like every other completed status', () => {
    const complete = rule('.tag.succeeded');
    expect(complete).toMatch(/background:\s*var\(--tag-complete-bg\)/);
    expect(complete).toMatch(/color:\s*var\(--tag-complete-fg\)/);
  });

  it('keeps the failed and cancelled job states on their own pairs', () => {
    const failed = rule('.tag.failed');
    expect(failed).toMatch(/background:\s*var\(--tag-failed-bg\)/);
    const cancelled = rule('.tag.cancelled');
    expect(cancelled).toMatch(/background:\s*var\(--tag-cancelled-bg\)/);
    const queued = rule('.tag.queued');
    expect(queued).toMatch(/background:\s*var\(--tag-idle-bg\)/);
  });
});