import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from './runtime';
import { storageMessages } from './storageMessages';
import { usageSelectionMessages } from './usageSelectionMessages';

// Every shipped locale is complete: each literal the dashboard or the phone passes to t() (and each literal title,
// aria-label or placeholder that reads as words, which the DOM translator reads) is in every locale of the shared catalog.
const dashboard = import.meta.glob(['../**/*.{ts,tsx}', '!../**/*.test.{ts,tsx}', '!../test/**'], { query: '?raw', import: 'default', eager: true }) as Record<string, string>;
const mobile = import.meta.glob(['../../../Armada.Mobile/src/**/*.{ts,tsx}', '!../../../Armada.Mobile/src/**/*.test.{ts,tsx}', '!../../../Armada.Mobile/src/**/__tests__/**'], { query: '?raw', import: 'default', eager: true }) as Record<string, string>;

const S = "'((?:[^'\\\\\\n]|\\\\.)*)'";
const CALL = new RegExp(`(?<![\\w.$])t\\(\\s*${S}`, 'g');
const TERNARY = new RegExp(`(?<![\\w.$])t\\([^()'\\n]*\\?\\s*${S}\\s*:\\s*${S}`, 'g');
const ATTRIBUTE = /\b(?:title|aria-label|placeholder)="([A-Za-z][^"{}]*)"/g;
// Not text: keyed messages (looked up by key below), example values in fields, the doc's own example.
const NOT_TEXT = /^(?:[a-z][\w/.]*\n[\s\S]*|[a-zA-Z]+\.[A-Za-z./-]+|\/Users\/.*|https?:\/\/.*|Key \{\{param\}\}|jobId|[a-z_]+_\.\.\.|[A-Za-z]+-[A-Za-z-]+|[A-Z]{2,}[A-Z0-9_.]*)$/;
const NAMES = new Set(['Claude Code', 'Codex', 'Gemini', 'Cursor', 'OpenCode', 'Prometheus', 'Tempo', 'Weathertop', 'Mia', 'Leo']);

function unescape(raw: string): string {
  return raw.replace(/\\u([0-9a-fA-F]{4})/g, (_, hex: string) => String.fromCharCode(parseInt(hex, 16))).replace(/\\n/g, '\n').replace(/\\(['"\\])/g, '$1').trim();
}

function keysOf(sources: Record<string, string>): Map<string, string> {
  const keys = new Map<string, string>();
  for (const [file, source] of Object.entries(sources)) {
    const add = (raw: string) => {
      const key = unescape(raw);
      if (key && /[A-Za-z]/.test(key) && !NOT_TEXT.test(key) && !NAMES.has(key) && !keys.has(key)) keys.set(key, file);
    };
    for (const match of source.matchAll(CALL)) add(match[1]);
    for (const match of source.matchAll(TERNARY)) { add(match[1]); add(match[2]); }
    if (file.endsWith('.tsx')) for (const match of source.matchAll(ATTRIBUTE)) if (/^[A-Z][a-z]+ [^\n:(*]+$/.test(match[1])) add(match[1]);
  }
  return keys;
}

// As translateText finds it: a phrase or section, or a term for one word.
function has(pack: I18nCatalog['locales'][string], key: string): boolean {
  return Boolean(pack.phrases?.[key] ?? pack.sections?.[key] ?? (!key.includes(' ') ? pack.terms?.[key] : undefined));
}

function missing(keys: Map<string, string>, keyed: Record<string, string> = {}): string[] {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const problems: string[] = [];
  for (const meta of catalog.supportedLocales) {
    if (meta.code === catalog.defaultLocale) continue;
    const pack = catalog.locales[meta.code] ?? {};
    for (const [key, file] of keys) if (!has(pack, key)) problems.push(`${meta.code}: ${key} (${file})`);
    for (const [key, english] of Object.entries(keyed)) if (!has(pack, key) && !has(pack, english)) problems.push(`${meta.code}: ${key}`);
  }
  return problems;
}

it('has every dashboard text in every locale', () => {
  const keys = keysOf(dashboard);
  expect(keys.size).toBeGreaterThan(5000);
  expect(missing(keys, { ...storageMessages, ...usageSelectionMessages })).toEqual([]);
});

it('has every phone text in every locale', () => {
  const keys = keysOf(mobile);
  expect(keys.size).toBeGreaterThan(2000);
  expect(missing(keys)).toEqual([]);
});
