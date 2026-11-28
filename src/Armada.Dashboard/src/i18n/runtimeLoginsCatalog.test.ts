import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Server/wwwroot/i18n/armada.json?raw';
import type { I18nCatalog } from './runtime';
import { interpolate } from './catalog';
import {
  ADD_LOGIN_METHOD_HINT, ADD_LOGIN_METHOD_TEXT, LOGIN_ATTENTION_TEXT, LOGIN_MODE_HINT, LOGIN_MODE_TEXT, LOGIN_STATUS_HINT,
  LOGIN_STATUS_TEXT, signInHints, runtimeLoginErrorText,
} from '../lib/runtimeLogins';
import { CAPTAIN_TARGET_MODE_HINT, CAPTAIN_TARGET_MODE_TEXT, STRATEGY_TEXT, STRICT_TOOLTIP } from '../lib/captainTarget';

/**
 * Every string the 1.6.0 runtime login and captain target surfaces render has a translation in every locale, with
 * its placeholders intact and no em-dashes; and a pseudo-locale (expanded, accented) of every key still interpolates.
 * New files are found by glob, so a component added under these folders is checked without editing this test.
 */
const sources = {
  ...import.meta.glob('../components/logins/**/*.tsx', { query: '?raw', import: 'default', eager: true }),
  ...import.meta.glob('../components/targets/**/*.tsx', { query: '?raw', import: 'default', eager: true }),
  ...import.meta.glob('../pages/RuntimeLogin*.tsx', { query: '?raw', import: 'default', eager: true }),
  ...import.meta.glob('../lib/runtimeLogins.ts', { query: '?raw', import: 'default', eager: true }),
  ...import.meta.glob('../lib/captainTarget.ts', { query: '?raw', import: 'default', eager: true }),
} as Record<string, string>;

const S = "'((?:[^'\\\\]|\\\\.)*)'";
const CALL = new RegExp(`\\bt\\(\\s*${S}`, 'g');

function sourceKeys(): string[] {
  const keys = new Set<string>();
  for (const [path, text] of Object.entries(sources)) {
    if (path.includes('.test.')) continue;
    for (const m of text.matchAll(CALL)) {
      const key = m[1].replace(/\\'/g, "'");
      if (key.trim()) keys.add(key);
    }
  }
  return [...keys];
}

function libKeys(): string[] {
  const keys = new Set<string>();
  const records = [ADD_LOGIN_METHOD_HINT, ADD_LOGIN_METHOD_TEXT, LOGIN_ATTENTION_TEXT, LOGIN_MODE_HINT, LOGIN_MODE_TEXT, LOGIN_STATUS_HINT,
    LOGIN_STATUS_TEXT, CAPTAIN_TARGET_MODE_HINT, CAPTAIN_TARGET_MODE_TEXT, STRATEGY_TEXT] as Record<string, string>[];
  for (const record of records) for (const value of Object.values(record)) keys.add(value);
  keys.add(STRICT_TOOLTIP);
  for (const runtime of ['ClaudeCode', 'Codex', 'Antigravity', 'Gemini']) for (const hint of signInHints(runtime)) keys.add(hint);
  for (const code of ['RuntimeLoginMismatch', 'RuntimeLoginConflict', 'RuntimeLoginInUse', 'RuntimeLoginBusy', 'RuntimeLoginOperationsUnavailable', 'RuntimeLoginUnavailable', 'DuplicateEntity']) {
    const text = runtimeLoginErrorText(code);
    if (text) keys.add(text);
  }
  return [...keys];
}

function placeholders(text: string): string {
  return (text.match(/\{\{[\w.]+\}\}/g) ?? []).sort().join(',');
}

/** Pseudo-locale: accents every letter and pads by about 40% so clipping shows up, keeping placeholders intact. */
export function pseudoLocalize(text: string): string {
  const accents: Record<string, string> = { a: 'á', e: 'é', i: 'í', o: 'ó', u: 'ú', A: 'Á', E: 'É', I: 'Í', O: 'Ó', U: 'Ú', n: 'ñ', c: 'ç' };
  const parts = text.split(/(\{\{[\w.]+\}\})/);
  const body = parts.map((p) => (p.startsWith('{{') ? p : p.replace(/[a-zA-Z]/g, (ch) => accents[ch] ?? ch))).join('');
  return `[${body}${'~'.repeat(Math.ceil(text.length * 0.4))}]`;
}

describe('runtime login and captain target i18n catalog', () => {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const keys = [...new Set([...sourceKeys(), ...libKeys()])].sort();

  it('finds the strings', () => {
    expect(keys).toContain('Signed in');
    expect(keys).toContain('Lowest usage of a runtime');
  });

  it('has a translation for every string in every non-English locale, with placeholders intact and no em-dashes', () => {
    const problems: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === catalog.defaultLocale) continue;
      const pack = catalog.locales[meta.code] ?? {};
      for (const key of keys) {
        if (key.includes('\u2014')) problems.push(`em-dash in key ${key}`);
        const value = pack.phrases?.[key] ?? pack.terms?.[key];
        if (!value) problems.push(`${meta.code}: missing ${key}`);
        else if (placeholders(key) !== placeholders(value)) problems.push(`${meta.code}: placeholder ${key}`);
        else if (value.includes('\u2014')) problems.push(`${meta.code}: em-dash in ${key}`);
      }
    }
    expect(problems).toEqual([]);
  });

  it('pseudo-localizes every key without losing a placeholder', () => {
    for (const key of keys) {
      const pseudo = pseudoLocalize(key);
      expect(placeholders(pseudo)).toBe(placeholders(key));
      expect(pseudo.length).toBeGreaterThan(key.length);
      const rendered = interpolate(pseudo, Object.fromEntries((key.match(/\{\{([\w.]+)\}\}/g) ?? []).map((p) => [p.slice(2, -2), 'X'])));
      expect(rendered).not.toContain('{{');
    }
  });
});
