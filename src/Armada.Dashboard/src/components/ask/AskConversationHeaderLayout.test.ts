import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';

// Guards the conversation header geometry: the three selects and the Folder input must be sized by one shared rule.
// Each field used to have a rule of its own, and the CLI tools select and the Folder input fell outside the shared one.

const css = readFileSync('./src/App.css', 'utf8');

function readRule(selector: string): string {
  const start = css.indexOf(`\n${selector} {`);
  if (start < 0) {
    throw new Error(`Missing CSS rule: ${selector}`);
  }

  return css.slice(start + selector.length + 2, css.indexOf('}', start));
}

function readProperty(block: string, property: string): string {
  const match = new RegExp(`(?:^|[;{\\s])${property}:\\s*([^;]+);`).exec(block);
  if (!match) {
    throw new Error(`Missing CSS property: ${property}`);
  }

  return match[1].trim();
}

describe('conversation header layout', () => {
  it('sizes the selects and the Folder input from one rule with a fixed height', () => {
    const control = readRule('.ask-conv-field > select, .ask-conv-field > input');

    expect(readProperty(control, 'height')).toBe('1.8rem');
    expect(readProperty(control, 'padding')).toBe('0 0.5rem');
    expect(readProperty(control, 'font-size')).toBe('0.8rem');
    expect(readProperty(control, 'border-radius')).toBe('var(--radius)');
    expect(readProperty(control, 'width')).toBe('100%');
    expect(readProperty(control, 'text-overflow')).toBe('ellipsis');
  });

  it('stacks every label above its control and lets a field shrink instead of overflowing', () => {
    const field = readRule('.ask-conv-field');

    expect(readProperty(field, 'flex-direction')).toBe('column');
    expect(readProperty(field, 'min-width')).toBe('0');
    expect(readProperty(readRule('.ask-conv-controls'), 'flex-wrap')).toBe('wrap');
  });

  it('has no sizing rule left for a single field', () => {
    expect(css).not.toMatch(/\.ask-(captain|run-on|folder|cli-policy)-field\b/);
    expect(css).not.toContain('.ask-cli-policy-effective');
  });
});
