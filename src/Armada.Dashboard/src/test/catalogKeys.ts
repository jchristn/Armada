import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import type { I18nCatalog } from '../i18n/runtime';

const S = "'((?:[^'\\\\\\n]|\\\\.)*)'";
/** A literal passed to t(), a text field of a table, and any other literal that reads as a sentence (it reaches t() through a variable). */
const PATTERNS = [
  new RegExp(`\\bt\\(\\s*${S}`, 'g'),
  new RegExp(`\\b(?:label|tooltip|title|text|name|header|action|detail|help|before):\\s*${S}`, 'g'),
  new RegExp(`(?<![\\w])'((?:[A-Z]|\\{\\{)[^'\\\\\\n]* (?:[^'\\\\\\n]|\\\\.)*)'`, 'g'),
];
const TABLE = new RegExp(`_(?:TEXT|LABEL)S?\\b[^=]*=\\s*\\{([^}]*)\\}`, 'g');

/** The strings that some sources show, found by reading them. */
export function catalogKeys(sources: Record<string, string>, extra: readonly string[] = []): string[] {
  const found = new Set<string>(extra);
  const always = (raw: string) => found.add(raw.replace(/\\'/g, "'"));
  const add = (raw: string) => { const key = raw.replace(/\\'/g, "'"); if (/[A-Z{"]/.test(key[0] ?? '') || key.includes(' ')) found.add(key); };
  for (const source of Object.values(sources)) {
    const code = source.replace(/^\s*(?:\/\/|\*|\/\*).*$/gm, '');
    for (const pattern of PATTERNS) for (const match of code.matchAll(pattern)) (pattern === PATTERNS[0] ? always : add)(match[1]);
    for (const table of code.matchAll(TABLE)) for (const match of table[1].matchAll(new RegExp(`:\\s*${S}`, 'g'))) add(match[1]);
  }
  return [...found].sort();
}

const placeholders = (text: string) => [...new Set(text.match(/\{\{\w+\}\}|\{\w+, plural,/g) ?? [])].sort().join(',');

/** What the catalog lacks: "es: missing Cancel", or a translation whose placeholders differ. */
export function catalogProblems(keys: readonly string[]): string[] {
  const catalog = JSON.parse(catalogSource) as I18nCatalog;
  const problems: string[] = [];
  for (const meta of catalog.supportedLocales) {
    if (meta.code === catalog.defaultLocale) continue;
    const pack = catalog.locales[meta.code] ?? {};
    for (const key of keys) {
      const value = pack.phrases?.[key] ?? pack.terms?.[key] ?? pack.sections?.[key];
      if (!value) problems.push(`${meta.code}: missing ${key}`);
      else if (placeholders(value) !== placeholders(key)) problems.push(`${meta.code}: placeholders of ${key}`);
    }
  }
  return problems;
}
