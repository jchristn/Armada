/*
 * The extension's display strings in VS Code's language, from the Admiral's translation catalog (the same one the
 * dashboard and the TUI use, @dashboard/i18n/catalog). English needs no catalog, so it is only loaded for other
 * languages. Labels pass through t(); anything the catalog lacks stays English. No `vscode` import.
 */

import offlineWords from './offlineWords.json';
import { formatIcuPlurals, getLocaleMeta, I18nCatalog, interpolate, loadLocale, normalizeLocale, translateText } from '@dashboard/i18n/catalog';
import { setNumberLocale } from '@dashboard/lib/numbers';

/** Values a template's {{placeholders}} and ICU plurals take. */
export type TemplateParams = Record<string, string | number | null | undefined>;

const OFFLINE: I18nCatalog = offlineWords as I18nCatalog;

let _Catalog: I18nCatalog | null = null;
let _Locale = 'en';

/** The active locale ("en" when untranslated). */
export function activeLocale(): string {
  return _Catalog ? _Locale : 'en';
}

/** Which way the active language is written, for the dir attribute of a webview. */
export function activeDirection(): 'ltr' | 'rtl' {
  return getLocaleMeta(activeLocale(), _Catalog).dir;
}

/**
 * Translates a display string (identity in English or before the catalog loads). A shared semantic key such as
 * "usageSelection.reason.loginSignedOut" always resolves, to its English source when no catalog is loaded.
 */
export function t(text: string): string {
  if (!text) return text;
  if (!_Catalog || _Locale === 'en') return translateText('en', text, null);
  return translateText(_Locale, text, _Catalog);
}

/**
 * Translates a message template (the English catalog key) and fills it in: "{{name}} is draining" with
 * { name: 'personal' }, and ICU plurals such as "{count, plural, one {# mission} other {# missions}}". Parameter
 * values are inserted as given and never translated.
 */
export function tf(template: string, params: TemplateParams): string {
  const locale = activeLocale();
  return interpolate(formatIcuPlurals(locale, t(template), params), params);
}

/**
 * Marks words that are kept in a constant and translated where they are shown, with t(). Returns them unchanged; the
 * translation test reads the argument.
 */
export function keys<T extends Record<string, string>>(words: T): T {
  return words;
}

/** Uses a catalog (tests, or after loading). */
export function useCatalog(catalog: I18nCatalog | null, language: string): void {
  _Catalog = catalog;
  _Locale = catalog ? normalizeLocale(language, catalog) : 'en';
  setNumberLocale(_Locale);
}

/**
 * Loads the Admiral's catalog for a display language other than English. Resolves true when strings are now
 * translated. When the Admiral does not answer, the words already in use stay. Never throws.
 */
export async function loadCatalog(baseUrl: string, language: string): Promise<boolean> {
  if (!language || /^en(-|$)/i.test(language)) {
    useCatalog(null, 'en');
    return false;
  }
  const catalog = await loadLocale(baseUrl.replace(/\/+$/, ''), language, null);
  if (catalog) useCatalog(catalog, language);
  else if (!_Catalog || _Locale !== normalizeLocale(language, OFFLINE)) useOfflineWords(language);
  return activeLocale() !== 'en';
}

/**
 * Uses the words that come with the extension (offlineWords.json, written by words.mjs): connecting, signing in and
 * what goes wrong before an Admiral's catalog can be read.
 */
export function useOfflineWords(language: string): void {
  useCatalog(!language || /^en(-|$)/i.test(language) ? null : OFFLINE, language);
}
