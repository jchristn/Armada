import { usageSelectionMessages } from './usageSelectionMessages';
import { storageMessages } from './storageMessages';
import { PSEUDO_LOCALE, pseudoLocalize } from './pseudoLocale';
import index from '../../../Armada.Core/Resources/i18n/index.json';

export { PSEUDO_LOCALE };

/**
 * The i18n catalog and translation logic shared by every Armada client (the dashboard and the mobile app). Pure:
 * no window, document, localStorage, or navigator. The dashboard's DOM translator and storage live in runtime.ts,
 * which re-exports everything here.
 */
export interface LocaleMeta {
  code: string;
  label: string;
  nativeLabel: string;
  dir: 'ltr' | 'rtl';
  aliases?: string[];
  /** True while the translation has not been reviewed by a native speaker (decision D4); pickers label it. */
  beta?: boolean;
  /** The word "beta" in this locale's own language, shown next to its native name in pickers. */
  betaLabel?: string;
}

export interface LocalePack {
  terms?: Record<string, string>;
  phrases?: Record<string, string>;
  sections?: Record<string, string>;
}

/** The languages, and the translations of those read so far (loadLocale). */
export interface I18nCatalog {
  defaultLocale: string;
  supportedLocales: LocaleMeta[];
  locales: Record<string, LocalePack>;
}

const PSEUDO_META: LocaleMeta = { code: PSEUDO_LOCALE, label: 'Pseudo-locale', nativeLabel: pseudoLocalize('Pseudo-locale'), dir: 'ltr' };

/** The languages this build ships, from the catalog's own list: a language is added there and nowhere in code. */
const DEFAULT_LOCALES = index.supportedLocales as LocaleMeta[];

function getFallbackCatalog(): I18nCatalog {
  return {
    defaultLocale: 'en',
    supportedLocales: DEFAULT_LOCALES,
    locales: {},
  };
}

function getCatalogOrFallback(catalog: I18nCatalog | null | undefined): I18nCatalog {
  return catalog ?? getFallbackCatalog();
}

/**
 * One English word can need two translations: "Open" is an action on a button and a state in a table. The second use has
 * its own catalog key, the word and what it is there ("Open|verb", "Review|noun"). English shows the word alone, and so
 * does a locale without the key.
 */
const WORD_WITH_USE = /^(\s*[A-Z][a-z]+(?: [A-Z][a-z]+)?)\|(?:verb|noun|work|tab)(\s*)$/;

function withoutUse(text: string): string {
  return text.replace(WORD_WITH_USE, '$1$2');
}

function getPack(locale: string, catalog: I18nCatalog | null | undefined): LocalePack {
  return getCatalogOrFallback(catalog).locales[locale] ?? {};
}

function preserveWhitespace(original: string, translated: string): string {
  const leading = original.match(/^\s*/)?.[0] ?? '';
  const trailing = original.match(/\s*$/)?.[0] ?? '';
  return `${leading}${translated.trim()}${trailing}`;
}

const knownMessages = new WeakMap<I18nCatalog, Set<string>>();

/** Whether any locale of the catalog has the message. The pseudo-locale leaves other text alone, so it shows plainly. */
function isCatalogMessage(value: string, catalog: I18nCatalog | null | undefined): boolean {
  if (!catalog) return false;
  let known = knownMessages.get(catalog);
  if (!known) {
    known = new Set<string>();
    for (const pack of Object.values(catalog.locales)) {
      for (const messages of [pack.terms, pack.phrases, pack.sections]) {
        for (const key of Object.keys(messages ?? {})) known.add(key);
      }
    }
    knownMessages.set(catalog, known);
  }
  return known.has(value);
}

function translateSingleToken(locale: string, value: string, catalog: I18nCatalog | null | undefined): string | null {
  if (locale === PSEUDO_LOCALE) return isCatalogMessage(value, catalog) ? pseudoLocalize(value) : null;
  const translated = getPack(locale, catalog).terms?.[value];
  return translated ?? null;
}

function translateExactPhrase(locale: string, value: string, catalog: I18nCatalog | null | undefined): string | null {
  if (locale === PSEUDO_LOCALE) {
    const source = usageSelectionMessages[value] ?? storageMessages[value];
    if (source) return pseudoLocalize(source);
    return isCatalogMessage(value, catalog) ? pseudoLocalize(withoutUse(value)) : null;
  }
  const pack = getPack(locale, catalog);
  return pack.phrases?.[value] ?? pack.sections?.[value] ?? null;
}

/**
 * Look up a message template (a catalog key with {{placeholders}}) by exact phrase only. The rendered-text patterns
 * below translate a matched message through its template; passing the template to translateText would run the same
 * patterns on the template itself (for example "Delete failed: {{message}}" matches /^Delete failed: (.+)$/) and
 * recurse until the stack overflows whenever the locale's catalog has no entry for that template.
 */
function translateTemplateKey(locale: string, key: string, catalog: I18nCatalog | null | undefined): string {
  return translateExactPhrase(locale, key, catalog) ?? key;
}

function formatNumber(locale: string, value: number): string {
  return new Intl.NumberFormat(formatLocale(locale)).format(value);
}

/**
 * Relative time text. Uses Intl.RelativeTimeFormat where the engine has it (browsers); engines without it (Hermes on
 * React Native) get an English "5 minutes ago" / "in 5 minutes" instead of an exception.
 */
function formatRelative(locale: string, value: number, unit: Intl.RelativeTimeFormatUnit): string {
  if (typeof Intl !== 'undefined' && typeof Intl.RelativeTimeFormat === 'function') {
    return new Intl.RelativeTimeFormat(formatLocale(locale), { numeric: 'auto' }).format(value, unit);
  }
  const count = Math.abs(value);
  if (count === 0 && unit === 'second') return 'now';
  const words = `${count} ${unit}${count === 1 ? '' : 's'}`;
  return value < 0 ? `${words} ago` : `in ${words}`;
}

/**
 * Milliseconds for an ISO-8601 UTC timestamp. The server sends up to seven fractional digits, which some engines do
 * not parse; the fraction is cut to milliseconds first.
 */
export function parseUtcMs(utc: string): number {
  return new Date(utc.replace(/(\.\d{3})\d+/, '$1')).getTime();
}

/**
 * Translate a fixed UI label by catalog lookup only (exact phrase, or a single token), without applying the
 * dynamic patterns below. Captured groups are passed through this instead of translateText so that text inside
 * a captured group (which may hold an entity name) is never rewritten by a nested pattern.
 */
function translateLabel(locale: string, value: string, catalog: I18nCatalog | null | undefined): string {
  const trimmed = value.trim();
  if (!trimmed) return value;
  const phrase = translateExactPhrase(locale, trimmed, catalog);
  if (phrase) return preserveWhitespace(value, phrase);
  if (!/\s/.test(trimmed)) {
    const token = translateSingleToken(locale, trimmed, catalog);
    if (token) return preserveWhitespace(value, token);
  }
  return value;
}

function translatePrefixedValue(locale: string, prefix: string, value: string, catalog: I18nCatalog | null | undefined): string | null {
  const translatedPrefix = translateLabel(locale, prefix, catalog);
  if (translatedPrefix === prefix && !translateSingleToken(locale, prefix, catalog)) return null;
  return `${translatedPrefix}: ${value}`;
}

// ---------------------------------------------------------------------------------------------------------------
// Rendered-text patterns (legacy DOM translation).
//
// The document translator sees only rendered English text, so the patterns below recognize a few shapes of
// message that code renders without a catalog key (counts, "Label: value" titles, confirmation prompts) and
// translate their fixed parts. Rules that keep these from touching user data:
//   - Captured values that may hold entity names, titles, ids or server messages are inserted unchanged; captured
//     labels are translated with translateLabel (catalog lookup only, no nested patterns).
//   - There is no catch-all "Anything: value" rule; only the fixed label list in `prefixed` is recognized, so a
//     vessel named "Fix: login" is left alone.
//   - Elements that render user data verbatim can opt out with data-i18n-skip="true" (see shouldSkipElement).
// What remains and why: these patterns exist because many call sites still build English text before rendering
// (template literals, server messages). New code must use t('Key {{param}}', params) so the template is the key
// and params are never translated. A text node whose entire content is user data that happens to equal a catalog
// phrase, a single catalog token, or a shape below (for example a mission titled "3 failed") can still be
// translated; removing that needs every such call site keyed and the DOM translator retired.
// ---------------------------------------------------------------------------------------------------------------

function applyDynamicPatterns(locale: string, text: string, catalog: I18nCatalog | null | undefined): string | null {
  if (text === 'just now') return formatRelative(locale, 0, 'second');

  let match = text.match(/^\+\s+(.+)$/);
  if (match) return `+ ${translateLabel(locale, match[1], catalog)}`;

  match = text.match(/^\u2190\s+(.+)$/);
  if (match) return `\u2190 ${translateLabel(locale, match[1], catalog)}`;

  match = text.match(/^(.+)\s+\u2192$/);
  if (match) return `${translateLabel(locale, match[1], catalog)} \u2192`;

  const lowercaseStatus = [
    'healthy',
    'degraded',
    'unhealthy',
    'error',
    'unknown',
    'connected',
    'connecting',
    'disconnected',
    'disabled',
    'active',
    'inactive',
  ];
  if (lowercaseStatus.includes(text)) {
    const normalized = text.charAt(0).toUpperCase() + text.slice(1);
    return translateText(locale, normalized, catalog);
  }

  match = text.match(/^(\d+)\s*\/\s*page$/i);
  if (match) return `${formatNumber(locale, Number(match[1]))} / ${translateText(locale, 'page', catalog)}`;

  match = text.match(/^(\d+)s ago$/);
  if (match) return formatRelative(locale, -Number(match[1]), 'second');

  match = text.match(/^(\d+)m ago$/);
  if (match) return formatRelative(locale, -Number(match[1]), 'minute');

  match = text.match(/^(\d+)h ago$/);
  if (match) return formatRelative(locale, -Number(match[1]), 'hour');

  match = text.match(/^(\d+)d ago$/);
  if (match) return formatRelative(locale, -Number(match[1]), 'day');

  match = text.match(/^(\d+) chars$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'chars', catalog)}`;

  match = text.match(/^(\d+) lines$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'lines', catalog)}`;

  match = text.match(/^(\d+) unread$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'unread', catalog)}`;

  match = text.match(/^(\d+) records$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'records', catalog)}`;

  match = text.match(/^(\d+) selected$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'selected', catalog)}`;

  match = text.match(/^(\d+) idle$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'idle', catalog)}`;

  match = text.match(/^(\d+) working$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'working', catalog)}`;

  match = text.match(/^(\d+) stalled$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'stalled', catalog)}`;

  match = text.match(/^(\d+) failed$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'failed', catalog)}`;

  match = text.match(/^(\d+)\/(\d+) done$/);
  if (match) return `${formatNumber(locale, Number(match[1]))}/${formatNumber(locale, Number(match[2]))} ${translateText(locale, 'done', catalog)}`;

  match = text.match(/^, (\d+) failed$/);
  if (match) return `, ${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'failed', catalog)}`;

  match = text.match(/^(\d+) file changed$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'file changed', catalog)}`;

  match = text.match(/^(\d+) files changed$/);
  if (match) return `${formatNumber(locale, Number(match[1]))} ${translateText(locale, 'files changed', catalog)}`;

  match = text.match(/^Files \((\d+)\)$/);
  if (match) return `${translateText(locale, 'Files', catalog)} (${formatNumber(locale, Number(match[1]))})`;

  match = text.match(/^Missions \((\d+)\)$/);
  if (match) return `${translateText(locale, 'Missions', catalog)} (${formatNumber(locale, Number(match[1]))})`;

  match = text.match(/^Mission (\d+)$/);
  if (match) return `${translateText(locale, 'Mission', catalog)} ${formatNumber(locale, Number(match[1]))}`;

  match = text.match(/^(.+?) -- click to sort$/);
  if (match) return `${translateLabel(locale, match[1], catalog)} -- ${translateText(locale, 'click to sort', catalog)}`;

  match = text.match(/^Select all (.+)$/);
  if (match) return `${translateText(locale, 'Select all', catalog)} ${translateLabel(locale, match[1], catalog)}`;

  match = text.match(/^Select this (.+)$/);
  if (match) return `${translateText(locale, 'Select this', catalog)} ${translateLabel(locale, match[1], catalog)}`;

  match = text.match(/^Delete Selected (.+)$/);
  if (match) return `${translateText(locale, 'Delete Selected', catalog)} ${translateLabel(locale, match[1], catalog)}`;

  match = text.match(/^(Mission|Voyage|Captain): (.+)$/);
  if (match) return `${translateText(locale, match[1], catalog)}: ${match[2]}`;

  match = text.match(/^Log: (.+)$/);
  if (match) return `${translateText(locale, 'Log', catalog)}: ${match[1]}`;

  match = text.match(/^Health: (.+)$/);
  if (match) return `${translateText(locale, 'Health', catalog)}: ${translateLabel(locale, match[1], catalog)}`;

  match = text.match(/^Copy (.+) HTTP config to clipboard$/);
  if (match) {
    const template = translateTemplateKey(locale, 'Copy {{title}} HTTP config to clipboard', catalog);
    return interpolate(template, { title: match[1] });
  }

  match = text.match(/^Copy (.+) STDIO config to clipboard$/);
  if (match) {
    const template = translateTemplateKey(locale, 'Copy {{title}} STDIO config to clipboard', catalog);
    return interpolate(template, { title: match[1] });
  }

  match = text.match(/^Delete ([A-Za-z ]+) "(.+)"\? This cannot be undone\.$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Delete {{entity}} "{{name}}"? This cannot be undone.', catalog), {
      entity: translateText(locale, match[1], catalog).toLowerCase(),
      name: match[2],
    });
  }

  match = text.match(/^Delete ([A-Za-z ]+) (.+)\? This cannot be undone\.$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Delete {{entity}} {{name}}? This cannot be undone.', catalog), {
      entity: translateText(locale, match[1], catalog).toLowerCase(),
      name: match[2],
    });
  }

  match = text.match(/^Delete dock (.+)\? This will clean up the git worktree and cannot be undone\.$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Delete dock {{name}}? This will clean up the git worktree and cannot be undone.', catalog), {
      name: match[1],
    });
  }

  match = text.match(/^Delete (event) (.+)\?$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Delete {{entity}} {{name}}?', catalog), {
      entity: translateText(locale, match[1], catalog).toLowerCase(),
      name: match[2],
    });
  }

  match = text.match(/^Stop captain "(.+)"\? This will halt the current mission\.$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Stop captain "{{name}}"? This will halt the current mission.', catalog), {
      name: match[1],
    });
  }

  match = text.match(/^Recall captain "(.+)"\? The captain will finish current work and return to idle\.$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Recall captain "{{name}}"? The captain will finish current work and return to idle.', catalog), {
      name: match[1],
    });
  }

  match = text.match(/^Remove captain "(.+)"\? This cannot be undone\.$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Remove captain "{{name}}"? This cannot be undone.', catalog), {
      name: match[1],
    });
  }

  match = text.match(/^Delete failed: (.+)$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Delete failed: {{message}}', catalog), { message: match[1] });
  }

  match = text.match(/^Save failed: (.+)$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Save failed: {{message}}', catalog), { message: match[1] });
  }

  match = text.match(/^Failed to save settings: (.+)$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Failed to save settings: {{message}}', catalog), { message: match[1] });
  }

  match = text.match(/^Unable to load existing Armada resources: (.+)$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Unable to load existing Armada resources: {{message}}', catalog), { message: match[1] });
  }

  match = text.match(/^(Fleet|Vessel|Captain) creation failed: (.+)$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, '{{entity}} creation failed: {{message}}', catalog), {
      entity: translateText(locale, match[1], catalog),
      message: match[2],
    });
  }

  match = text.match(/^Dispatch failed: (.+)$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Dispatch failed: {{message}}', catalog), { message: match[1] });
  }

  match = text.match(/^Created (fleet|vessel|captain) "(.+)"\.$/i);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Created {{entity}} "{{name}}".', catalog), {
      entity: translateText(locale, match[1], catalog).toLowerCase(),
      name: match[2],
    });
  }

  match = text.match(/^Using (fleet|vessel|captain) "(.+)"\.$/i);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Using {{entity}} "{{name}}".', catalog), {
      entity: translateText(locale, match[1], catalog).toLowerCase(),
      name: match[2],
    });
  }

  match = text.match(/^Mission status refreshed: (.+)\.$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Mission status refreshed: {{status}}.', catalog), {
      status: translateLabel(locale, match[1], catalog),
    });
  }

  match = text.match(/^(Mission|Voyage|Captain) "(.+)" \u2014 (.+)$/);
  if (match) {
    return `${translateText(locale, match[1], catalog)} "${match[2]}" \u2014 ${translateLabel(locale, match[3], catalog)}`;
  }

  match = text.match(/^(Mission|Voyage|Captain) (Pending|Assigned|InProgress|WorkProduced|Testing|Review|Complete|Completed|Failed|LandingFailed|Cancelled|Blocked|Idle|Working|Stalled|Stopping|Queued|Passed|Landed|Active|Inactive)$/);
  if (match) {
    return `${translateText(locale, match[1], catalog)} ${translateText(locale, match[2], catalog)}`;
  }

  match = text.match(/^Signing in as (.+) to (.+)$/);
  if (match) {
    return interpolate(translateTemplateKey(locale, 'Signing in as {{email}} to {{tenant}}', catalog), {
      email: match[1],
      tenant: match[2],
    });
  }

  const prefixed = [
    'Mission',
    'Voyage',
    'Captain',
    'Fleet',
    'Vessel',
    'Dock',
    'Event',
    'Pipeline',
    'Employee',
    'Prompt Template',
    'Template',
    'Credential',
    'Tenant',
    'User',
    'Error',
    'Health',
    'Status',
    'Title',
    'Message',
    'Connection',
    'Version',
    'Uptime',
    'Payload',
    'Branch',
    'Priority',
    'Runtime',
    'Model',
    'Description',
  ];
  const prefixMatch = text.match(/^([^:]+): (.+)$/);
  if (prefixMatch && prefixed.includes(prefixMatch[1])) {
    return translatePrefixedValue(locale, prefixMatch[1], prefixMatch[2], catalog);
  }

  return null;
}

export function translateText(locale: string, text: string, catalog: I18nCatalog | null | undefined): string {
  if (text.startsWith('usageSelection.')) return translateExactPhrase(locale, text, catalog) ?? translateText(locale, usageSelectionMessages[text] ?? text, catalog);
  if (text.startsWith('storage.')) return translateExactPhrase(locale, text, catalog) ?? translateText(locale, storageMessages[text] ?? storageMessages['storage.unavailable'], catalog);
  if (!text || locale === 'en') return withoutUse(text);
  const trimmed = text.trim();
  if (!trimmed) return text;

  const exactPhrase = translateExactPhrase(locale, trimmed, catalog);
  if (exactPhrase) return preserveWhitespace(text, exactPhrase);

  const dynamic = applyDynamicPatterns(locale, trimmed, catalog);
  if (dynamic) return preserveWhitespace(text, dynamic);

  if (!trimmed.includes('\n') && !trimmed.includes(' ') && !trimmed.includes('\t')) {
    const exactToken = translateSingleToken(locale, trimmed, catalog);
    if (exactToken) return preserveWhitespace(text, exactToken);
  }

  return withoutUse(text);
}

export function interpolate(template: string, params?: Record<string, string | number | null | undefined>): string {
  if (!params) return template;
  return Object.entries(params).reduce((value, [key, replacement]) => {
    return value.split(`{{${key}}}`).join(replacement == null ? '' : String(replacement));
  }, template);
}

const ICU_PLURAL_START = /\{\s*([A-Za-z_][A-Za-z0-9_]*)\s*,\s*plural\s*,/g;

/**
 * Parse the branches of an ICU plural body starting at `start` (just after "plural,"). Returns the branch
 * map and the index just past the closing brace, or null when the message is malformed.
 */
function parsePluralBranches(text: string, start: number): { branches: Record<string, string>; end: number } | null {
  const branches: Record<string, string> = {};
  let i = start;
  while (i < text.length) {
    while (i < text.length && /\s/.test(text[i])) i++;
    if (text[i] === '}') return { branches, end: i + 1 };
    const selectorMatch = /^(=\d+|[A-Za-z]+)\s*\{/.exec(text.slice(i));
    if (!selectorMatch) return null;
    const selector = selectorMatch[1];
    i += selectorMatch[0].length;
    let depth = 1;
    const bodyStart = i;
    while (i < text.length && depth > 0) {
      if (text[i] === '{') depth++;
      else if (text[i] === '}') depth--;
      if (depth > 0) i++;
    }
    if (depth !== 0) return null;
    branches[selector] = text.slice(bodyStart, i);
    i++;
  }
  return null;
}

/** The CLDR plural category of a count. Hermes (React Native) has no Intl.PluralRules, so the whole numbers of the shipped languages are here. */
export function pluralCategory(locale: string, count: number): string {
  try {
    return new Intl.PluralRules(locale).select(count);
  } catch {
    // Fall through to the rules below.
  }
  const last = count % 10;
  const lastTwo = count % 100;
  switch (locale.split('-')[0]) {
    case 'ja': case 'zh': case 'yue': case 'ms': return 'other';
    case 'fr': case 'pt': case 'hi': return count >= 0 && count <= 1 ? 'one' : 'other';
    case 'ru':
      if (last === 1 && lastTwo !== 11) return 'one';
      return last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14) ? 'few' : 'many';
    case 'ar':
      if (count <= 2) return ['zero', 'one', 'two'][count] ?? 'other';
      if (lastTwo >= 3 && lastTwo <= 10) return 'few';
      return lastTwo >= 11 ? 'many' : 'other';
    default: return count === 1 ? 'one' : 'other';
  }
}

/**
 * Format ICU-style plural messages, e.g. `{count, plural, one {# repository} other {# repositories}}`, using
 * `Intl.PluralRules` for the active locale so languages with other plural categories (few, many) work when
 * the catalog supplies those branches. `#` becomes the locale-formatted number; `=N` exact matches win.
 * Text outside plural blocks is returned unchanged, so `{{name}}` placeholders still interpolate afterwards.
 */
export function formatIcuPlurals(
  locale: string,
  text: string,
  params?: Record<string, string | number | null | undefined>,
): string {
  if (!text.includes('plural')) return text;
  let result = '';
  let cursor = 0;
  const re = new RegExp(ICU_PLURAL_START.source, 'g');
  let match: RegExpExecArray | null;
  while ((match = re.exec(text)) !== null) {
    const parsed = parsePluralBranches(text, match.index + match[0].length);
    if (!parsed) break;
    const raw = params?.[match[1]];
    const count = typeof raw === 'number' ? raw : Number(raw ?? 0);
    const category = pluralCategory(locale, count);
    const branch = parsed.branches[`=${count}`] ?? parsed.branches[category] ?? parsed.branches.other ?? '';
    let formatted = String(count);
    try {
      formatted = new Intl.NumberFormat(formatLocale(locale)).format(count);
    } catch {
      // keep the plain number
    }
    result += text.slice(cursor, match.index) + formatIcuPlurals(locale, branch, params).split('#').join(formatted);
    cursor = parsed.end;
    re.lastIndex = parsed.end;
  }
  return result + text.slice(cursor);
}

export function translateTemplate(
  locale: string,
  text: string,
  catalog: I18nCatalog | null | undefined,
  params?: Record<string, string | number | null | undefined>,
): string {
  return interpolate(formatIcuPlurals(locale, translateText(locale, text, catalog), params), params);
}

export function normalizeLocale(locale: string | null | undefined, catalog: I18nCatalog | null | undefined): string {
  const source = (locale || '').trim();
  const normalizedSource = source || getCatalogOrFallback(catalog).defaultLocale;
  if (normalizedSource.toLowerCase() === PSEUDO_LOCALE.toLowerCase()) return PSEUDO_LOCALE;
  const supported = getSupportedLocales(catalog);
  const same = (value: string, tag: string) => value.toLowerCase() === tag;
  // The tag itself, then without its region, then without its script: "de-AT" is "de", "zh-Hant-HK" an alias of Cantonese.
  for (let tag = normalizedSource.toLowerCase().replace(/_/g, '-'); tag; tag = tag.slice(0, Math.max(0, tag.lastIndexOf('-')))) {
    const found = supported.find((item) => same(item.code, tag)) ?? supported.find((item) => item.aliases?.some((value) => same(value, tag)));
    if (found) return found.code;
  }
  return getCatalogOrFallback(catalog).defaultLocale;
}

export function getSupportedLocales(catalog: I18nCatalog | null | undefined): LocaleMeta[] {
  return getCatalogOrFallback(catalog).supportedLocales;
}

export function getLocaleMeta(locale: string, catalog: I18nCatalog | null | undefined): LocaleMeta {
  if (locale === PSEUDO_LOCALE) return PSEUDO_META;
  return getSupportedLocales(catalog).find((item) => item.code === locale) ?? DEFAULT_LOCALES[0];
}

/**
 * The locale to start in: a stored choice wins, then the first of the device's or browser's preferred locales,
 * then the catalog default. Callers read the stored value and the preferences from their host.
 */
export function pickInitialLocale(
  stored: string | null | undefined,
  preferred: readonly string[],
  catalog: I18nCatalog | null | undefined,
): string {
  if (stored) return normalizeLocale(stored, catalog);
  for (const candidate of preferred) {
    if (!candidate) continue;
    const normalized = normalizeLocale(candidate, catalog);
    if (normalized) return normalized;
  }
  return getCatalogOrFallback(catalog).defaultLocale;
}

/** Folder of the catalog on every Admiral (and on the dashboard's own origin): index.json and one file per language. */
export const CATALOG_FOLDER = '/dashboard/i18n';

/** Every language in one file, as an Admiral from before the split catalog serves it. */
export const COMBINED_CATALOG_PATH = `${CATALOG_FOLDER}/armada.json`;

async function fetchJson<T>(url: string, init?: RequestInit): Promise<T | null> {
  try {
    const response = await fetch(url, init);
    if (!response.ok) return null;
    return await response.json() as T;
  } catch {
    return null;
  }
}

function isCatalog(value: I18nCatalog | null): value is I18nCatalog {
  return !!value && Array.isArray(value.supportedLocales) && value.supportedLocales.length > 0;
}

/** The language file a locale reads, or null when it needs none. The pseudo-locale marks what any language translates. */
export function packOf(locale: string, catalog: I18nCatalog | null | undefined): string | null {
  const code = locale === PSEUDO_LOCALE ? 'es' : normalizeLocale(locale, catalog);
  return code === getCatalogOrFallback(catalog).defaultLocale ? null : code;
}

/** Whether the translations a locale needs are in the catalog. */
export function hasLocale(locale: string, catalog: I18nCatalog | null | undefined): boolean {
  const code = packOf(locale, catalog);
  return !code || !!catalog?.locales[code];
}

/**
 * The catalog with the translations of one language added: the list of languages the first time, then that language's
 * file. Resolves what is there already instead of rejecting, so missing translations leave the UI in English; null when
 * the server has no catalog at all.
 */
export async function loadLocale(base: string, locale: string, catalog: I18nCatalog | null, init?: RequestInit): Promise<I18nCatalog | null> {
  let current = catalog;
  if (!current) {
    const listed = await fetchJson<I18nCatalog>(`${base}${CATALOG_FOLDER}/index.json`, init);
    if (isCatalog(listed)) current = { ...listed, locales: listed.locales ?? {} };
    else {
      const combined = await fetchJson<I18nCatalog>(`${base}${COMBINED_CATALOG_PATH}`, init);
      return isCatalog(combined) && combined.locales ? combined : null;
    }
  }
  const code = packOf(locale, current);
  if (!code || current.locales[code]) return current;
  const pack = await fetchJson<LocalePack>(`${base}${CATALOG_FOLDER}/${encodeURIComponent(code)}.json`, init);
  return pack ? { ...current, locales: { ...current.locales, [code]: pack } } : current;
}

/** The tag Intl formats with. Arabic keeps the digits 0 to 9, as every id, version and command around a number does. */
export function formatLocale(locale: string): string {
  return /^ar(-|$)/i.test(locale) && !locale.includes('-u-') ? `${locale}-u-nu-latn` : locale;
}

export function formatAbsoluteDateTime(locale: string, utc: string | null | undefined): string {
  if (!utc) return '';
  // Times are shown in the viewer's zone, so the zone is named (for example "PST"); other clients print UTC.
  return new Date(parseUtcMs(utc)).toLocaleString(formatLocale(locale), { year: 'numeric', month: 'numeric', day: 'numeric', hour: 'numeric', minute: '2-digit', second: '2-digit', timeZoneName: 'short' });
}

export function formatDateOnly(locale: string, utc: string | null | undefined): string {
  if (!utc) return '';
  return new Date(parseUtcMs(utc)).toLocaleDateString(formatLocale(locale));
}

export function formatRelativeFromUtc(locale: string, utc: string | null | undefined): string {
  if (!utc) return '-';
  const then = parseUtcMs(utc);
  const now = Date.now();
  const diffSeconds = Math.round((then - now) / 1000);
  const abs = Math.abs(diffSeconds);

  if (abs < 60) return formatRelative(locale, diffSeconds, 'second');
  const diffMinutes = Math.round(diffSeconds / 60);
  if (Math.abs(diffMinutes) < 60) return formatRelative(locale, diffMinutes, 'minute');
  const diffHours = Math.round(diffMinutes / 60);
  if (Math.abs(diffHours) < 24) return formatRelative(locale, diffHours, 'hour');
  const diffDays = Math.round(diffHours / 24);
  return formatRelative(locale, diffDays, 'day');
}

/**
 * Text for a locale in a language picker: its native name, plus its localized "beta" label while the translation
 * has not been reviewed by a native speaker.
 */
export function localeOptionLabel(meta: LocaleMeta): string {
  if (!meta.beta) return meta.nativeLabel;
  return `${meta.nativeLabel} (${meta.betaLabel || 'beta'})`;
}

export { DEFAULT_LOCALES };
