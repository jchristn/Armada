import { packOf, type I18nCatalog, type LocalePack } from '@dashboard/i18n/catalog';

/**
 * The translations inside the app. Metro bundles only what a literal require names, so each language of
 * src/Armada.Core/Resources/i18n/index.json has its line here (bundledLocales.test.ts compares them). A language is
 * parsed when it is first used.
 */
export const BUNDLED: Record<string, () => LocalePack> = {
  es: () => require('@armada-i18n/es.json') as LocalePack,
  'zh-Hans': () => require('@armada-i18n/zh-Hans.json') as LocalePack,
  'zh-Hant': () => require('@armada-i18n/zh-Hant.json') as LocalePack,
  'yue-Hant': () => require('@armada-i18n/yue-Hant.json') as LocalePack,
  ja: () => require('@armada-i18n/ja.json') as LocalePack,
  de: () => require('@armada-i18n/de.json') as LocalePack,
  fr: () => require('@armada-i18n/fr.json') as LocalePack,
  it: () => require('@armada-i18n/it.json') as LocalePack,
  'pt-BR': () => require('@armada-i18n/pt-BR.json') as LocalePack,
  ru: () => require('@armada-i18n/ru.json') as LocalePack,
  ms: () => require('@armada-i18n/ms.json') as LocalePack,
  hi: () => require('@armada-i18n/hi.json') as LocalePack,
  ar: () => require('@armada-i18n/ar.json') as LocalePack,
};

/** The list of languages with the translations of one. */
export function bundledLocale(locale: string): I18nCatalog {
  const index = require('@armada-i18n/index.json') as Omit<I18nCatalog, 'locales'>;
  const catalog: I18nCatalog = { ...index, locales: {} };
  const code = packOf(locale, catalog);
  const read = code ? BUNDLED[code] : undefined;
  return code && read ? { ...catalog, locales: { [code]: read() } } : catalog;
}
