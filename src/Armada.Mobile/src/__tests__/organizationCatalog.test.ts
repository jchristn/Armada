import { readFileSync, readdirSync } from 'fs';
import { join } from 'path';
import catalog from '@armada-i18n/armada.json';
import { DUTIES, DUTY_DESCRIPTIONS, DUTY_EXPLANATION, GENERAL_NOTICE } from '../lib/duties';

const LOCALES = ['es', 'zh-Hans', 'zh-Hant', 'yue-Hant', 'ja', 'de', 'fr', 'it'];
const locales = (catalog as unknown as { locales: Record<string, { terms: Record<string, string>; phrases: Record<string, string> }> }).locales;

/** Every literal of t() in the files of a folder of the app. */
function literals(folder: string): string[] {
  const dir = join(__dirname, '..', folder);
  return readdirSync(dir).filter((f) => /\.tsx?$/.test(f)).flatMap((f) => {
    const text = readFileSync(join(dir, f), 'utf8');
    return [...text.matchAll(/\bt\(\s*(?:'((?:[^'\\]|\\.)*)'|"((?:[^"\\]|\\.)*)")/g)].map((m) => (m[1] ?? m[2]).replace(/\\'/g, "'"));
  });
}

const placeholders = (text: string) => (text.match(/\{\{\w+\}\}/g) ?? []).sort();

describe('strings of the organization, the duties and the contract check', () => {
  it('are in every locale with their placeholders and no em-dash', () => {
    const keys = [...new Set([...literals('screens/organization'), ...literals('contract'), DUTY_EXPLANATION, GENERAL_NOTICE, ...DUTIES.map((duty) => DUTY_DESCRIPTIONS[duty])])];
    expect(keys.length).toBeGreaterThan(80);
    const wrong: string[] = [];
    for (const locale of LOCALES) {
      for (const key of keys) {
        const value = locales[locale].phrases[key] ?? locales[locale].terms[key];
        if (!value || /\u2014/.test(value) || placeholders(value).join() !== placeholders(key).join()) wrong.push(`${locale}: ${key}`);
      }
    }
    expect(wrong).toEqual([]);
  });
});
