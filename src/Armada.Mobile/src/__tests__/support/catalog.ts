import { BUNDLED, bundledLocale } from '@/i18n/bundledLocales';
import type { I18nCatalog } from '@dashboard/i18n/catalog';

/** The bundled catalog with every language. */
const catalog: I18nCatalog = {
  ...bundledLocale('en'),
  locales: Object.fromEntries(Object.entries(BUNDLED).map(([code, read]) => [code, read()])),
};
export default catalog;
