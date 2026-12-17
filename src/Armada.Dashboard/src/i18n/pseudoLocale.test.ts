import { describe, expect, it } from 'vitest';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import { getLocaleMeta, getSupportedLocales, normalizeLocale, PSEUDO_LOCALE, translateTemplate, translateText, type I18nCatalog } from './catalog';
import { pseudoLocalize } from './pseudoLocale';

const catalog: I18nCatalog = JSON.parse(catalogSource);

describe('pseudo-locale', () => {
  // TuiThemeI18nSuite checks the same samples against PseudoLocale.cs.
  it.each([
    ['Needs You', '[\u00d1\u00e9\u00e9\u0111\u0161 \u00dd\u00f3\u00fa~~~]'],
    ['{{count}}m ago', '[{{count}}\u0271 \u00e1\u011d\u00f3~~]'],
    ['{count, plural, one {# commit} other {# commits}}', '[{count, plural, one {# \u00e7\u00f3\u0271\u0271\u00ed\u0165} other {# \u00e7\u00f3\u0271\u0271\u00ed\u0165\u0161}}~~~~~~]'],
    ['  ', '  '],
  ])('writes %s as %s', (source, expected) => {
    expect(pseudoLocalize(source)).toBe(expected);
  });

  it('marks catalog messages and leaves any other text plain', () => {
    expect(translateText(PSEUDO_LOCALE, 'Missions', catalog)).toBe(pseudoLocalize('Missions'));
    expect(translateText(PSEUDO_LOCALE, 'a sentence no catalog holds', catalog)).toBe('a sentence no catalog holds');
  });

  it('keeps parameters and plurals working', () => {
    expect(translateTemplate(PSEUDO_LOCALE, '{count, plural, one {# commit} other {# commits}}', catalog, { count: 2 })).toBe('[2 \u00e7\u00f3\u0271\u0271\u00ed\u0165\u0161~~~~~~]');
  });

  it('can be chosen by code and is listed nowhere', () => {
    expect(normalizeLocale('en-xa', catalog)).toBe(PSEUDO_LOCALE);
    expect(getLocaleMeta(PSEUDO_LOCALE, catalog).code).toBe(PSEUDO_LOCALE);
    expect(getSupportedLocales(catalog).map((l) => l.code)).not.toContain(PSEUDO_LOCALE);
  });
});
