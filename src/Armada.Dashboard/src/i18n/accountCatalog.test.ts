import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import login from '../components/LoginFlow.tsx?raw';
import prompt from '../components/ElevationPrompt.tsx?raw';
import password from '../components/PasswordChangeRequired.tsx?raw';
import value from '../components/credentials/TokenValueDialog.tsx?raw';
import reveal from '../components/credentials/RevealDialog.tsx?raw';
import reveals from '../components/credentials/RevealsDialog.tsx?raw';
import lent from '../components/credentials/LentApprovalsDialog.tsx?raw';
import page from '../pages/admin/Credentials.tsx?raw';
import type { I18nCatalog } from './runtime';

const CALL = /\b(?:t|words\.current)\(\s*'((?:[^'\\]|\\.)*)'/g;
const TABLE = /^ {2}(?:\w+): '([^'\\]+)',?$/gm;

const keys = new Set<string>(['Session', 'Personal', 'Agent', 'Harbor', 'Provisioning', 'Enrollment code', 'Edit', 'Show token', 'Replace', 'Lend approvals']);
for (const source of [login, prompt, password, value, reveal, reveals, lent, page]) {
  for (const match of source.matchAll(CALL)) keys.add(match[1].replace(/\\'/g, "'"));
}
for (const source of [lent, page]) for (const match of source.matchAll(TABLE)) keys.add(match[1]);

describe('Sign-in and token strings', () => {
  it('are translated in every locale with the same placeholders', () => {
    const catalog = JSON.parse(catalogSource) as I18nCatalog;
    const slots = (text: string) => (text.match(/\{\{\w+\}\}/g) ?? []).sort().join();
    const wrong: string[] = [];
    for (const { code } of catalog.supportedLocales) {
      if (code === catalog.defaultLocale) continue;
      for (const key of keys) {
        const found = catalog.locales[code]?.phrases?.[key] ?? catalog.locales[code]?.terms?.[key];
        if (found === undefined || slots(found) !== slots(key)) wrong.push(`${code}: ${key}`);
      }
    }
    expect(wrong).toEqual([]);
  });
});
