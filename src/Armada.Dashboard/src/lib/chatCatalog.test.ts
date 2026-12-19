import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from '../i18n/runtime';

/** The Chat page, its dialogs and cards, and the reasons the server gives for a connection, a channel or a message (AG-16.16). */
const SOURCES = import.meta.glob<string>(['/src/components/chat/*.tsx', '/src/pages/Chat*.tsx', '/src/lib/chat.ts', '!/src/**/*.test.tsx'], { eager: true, query: '?raw', import: 'default' });
const REASONS = import.meta.glob<string>([
  '/../Armada.Core/Services/Chat/Slack/{SlackErrors,SlackPermissions}.cs', '/../Armada.Core/Services/Chat/Teams/{TeamsConnector,TeamsTokenSource,TeamsSocketSession,TeamsSockets}.cs',
  '/../Armada.Core/Services/Chat/{ChatHttp,ChatRunner,ChatLinkService,ChatOutbox,ChatConnectionService}.cs',
], { eager: true, query: '?raw', import: 'default' });

/** Reasons the server puts together from parts. */
const BUILT = [
  'Slack could not be reached. Armada tries again.', 'Microsoft Teams could not be reached. Armada tries again.', 'Slack asks for a pause.', 'Microsoft Teams asks for a pause.',
  'It waited for more than 4 hours, because the connection was down or the channel was full.', 'A freeze held it for more than 4 hours.',
  'The names of private channels are not shown, and Armada cannot tell when people from outside read one.',
];

const S = "'((?:[^'\\\\\\n]|\\\\.)*)'";
const PATTERNS = [
  new RegExp(`\\bt\\(\\s*${S}`, 'g'),
  new RegExp(`\\b(?:label|tooltip|title|text|name|detail):\\s*${S}`, 'g'),
  new RegExp(`(?<![\\w])'((?:[A-Z]|\\{)[^'\\\\\\n]* (?:[^'\\\\\\n]|\\\\.)*)'`, 'g'),
];
/** Sentences a connector throws, a check answers or a post carries. Arguments of a request are for callers of the API. */
const REASON = /"((?:[A-Z])[^"\\{}]{18,}\.)"/g;
const FOR_CALLERS = /ArgumentException|UnauthorizedAccess|<exception|AuditAsync|<\/?(?:summary|param|returns)/;

function keys(): string[] {
  const found = new Set<string>(['Chat', 'New connection', 'Slack and Microsoft Teams: talk to executives there, follow work, and link your own account.', ...BUILT]);
  for (const source of Object.values(SOURCES)) {
    const code = source.replace(/^\s*(?:\/\/|\*|\/\*).*$/gm, '');
    for (const pattern of PATTERNS) for (const match of code.matchAll(pattern)) {
      const key = match[1].replace(/\\'/g, "'");
      if (pattern === PATTERNS[0] || /[A-Z{]/.test(key[0] ?? '')) found.add(key);
    }
  }
  for (const source of Object.values(REASONS)) for (const line of source.split('\n')) if (!FOR_CALLERS.test(line)) for (const match of line.matchAll(REASON)) found.add(match[1]);
  for (const name of ['Slack', 'Microsoft Teams']) found.delete(name);
  return [...found].sort();
}

const placeholders = (text: string) => [...new Set(text.match(/\{\{\w+\}\}|\{\w+, plural,/g) ?? [])].sort().join(',');

describe('Chat i18n catalog', () => {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const all = keys();

  it('finds the strings of the page and the reasons of the server', () => {
    expect(all).toContain('Finish setting up');
    expect(all).toContain('Talk to an executive');
    expect(all).toContain('The app is not in this channel. Invite it there.');
  });

  it('has a translation for every string in every non-English locale, with the same placeholders', () => {
    const problems: string[] = [];
    for (const meta of catalog.supportedLocales) {
      if (meta.code === catalog.defaultLocale) continue;
      const pack = catalog.locales[meta.code] ?? {};
      for (const key of all) {
        const value = pack.phrases?.[key] ?? pack.terms?.[key] ?? pack.sections?.[key];
        if (!value) problems.push(`${meta.code}: missing ${key}`);
        else if (placeholders(value) !== placeholders(key)) problems.push(`${meta.code}: placeholders of ${key}`);
      }
    }
    expect(problems).toEqual([]);
  });
});
