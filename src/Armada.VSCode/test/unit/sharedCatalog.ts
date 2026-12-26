/* The shared translation catalog with every language, read from src/Armada.Core/Resources/i18n. */

import * as fs from 'node:fs';
import * as path from 'node:path';
import type { I18nCatalog } from '@dashboard/i18n/catalog';

export function sharedCatalog(resources: string): I18nCatalog {
  const read = (name: string) => JSON.parse(fs.readFileSync(path.join(resources, 'i18n', `${name}.json`), 'utf8'));
  const catalog = { ...read('index'), locales: {} } as I18nCatalog;
  for (const { code } of catalog.supportedLocales) if (code !== catalog.defaultLocale) catalog.locales[code] = read(code);
  return catalog;
}
