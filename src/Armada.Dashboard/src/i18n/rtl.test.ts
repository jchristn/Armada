import { readdirSync, readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { applyDocumentLocale } from './runtime';

// Read from disk: Vitest gives an empty text for an imported style sheet.
const STYLES: Record<string, string> = Object.fromEntries(readdirSync('src', { recursive: true, encoding: 'utf8' })
  .filter((path: string) => path.endsWith('.css')).map((path: string) => [`/src/${path.replace(/\\/g, '/')}`, readFileSync(`src/${path}`, 'utf8')]));
const SOURCES = Object.values(import.meta.glob<string>(['/src/**/*.tsx', '!/src/**/*.test.tsx'], { eager: true, query: '?raw', import: 'default' })).join('\n');
/** Properties that keep their side when the page turns around. A box centred with left: 50% may stay. */
const PHYSICAL = /(?<![\w-])(?:(?:margin|padding|border)-(?:left|right)\b[\w-]*|(?:left|right)(?=\s*:(?!\s*50%))|text-align:\s*(?:left|right))/;

describe('right to left', () => {
  it('style sheets use logical properties', () => {
    const found = Object.entries(STYLES).filter(([path]) => !path.endsWith('/rtl.css')).flatMap(([path, css]) =>
      css.replace(/\/\*[\s\S]*?\*\//g, (comment) => comment.replace(/[^\n]/g, ' ')).split('\n').flatMap((line, index) => (PHYSICAL.test(line) ? [`${path}:${index + 1} ${line.trim()}`] : [])));
    expect(Object.values(STYLES).join('').length).toBeGreaterThan(10_000);
    expect(found).toEqual([]);
  });

  it('rtl.css names only classes that the pages use', () => {
    const rules = STYLES['/src/rtl.css'].replace(/\/\*[\s\S]*?\*\//g, '');
    const names = [...new Set([...rules.matchAll(/\.([a-z][\w-]*)/g)].map((match) => match[1]))];
    expect(names.length).toBeGreaterThan(10);
    expect(names.filter((name) => !new RegExp(`(?<![\\w-])${name}(?![\\w-])`).test(SOURCES))).toEqual([]);
  });

  it('Arabic turns the page around and German turns it back', () => {
    applyDocumentLocale('ar', null);
    expect([document.documentElement.lang, document.documentElement.dir]).toEqual(['ar', 'rtl']);
    applyDocumentLocale('de', null);
    expect(document.documentElement.dir).toBe('ltr');
  });
});
