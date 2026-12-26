import { describe, expect, it, vi, afterEach } from 'vitest';
import { formatLocale, loadLocale, normalizeLocale, pickInitialLocale, pluralCategory } from './catalog';

describe('pickInitialLocale', () => {
  it('a stored choice wins over device preferences', () => {
    expect(pickInitialLocale('de', ['fr-FR'], null)).toBe('de');
  });

  it('falls back to the first preferred locale, normalized by alias', () => {
    expect(pickInitialLocale(null, ['zh-TW', 'en-US'], null)).toBe('zh-Hant');
  });

  it('falls back to the default when there are no preferences', () => {
    expect(pickInitialLocale(null, [], null)).toBe('en');
  });
});

describe('normalizeLocale', () => {
  it('finds a shipped language by code, alias, region and script', () => {
    const tags = { 'de-AT': 'de', 'zh-Hant-HK': 'yue-Hant', 'zh-Hans-CN': 'zh-Hans', pt: 'pt-BR', 'pt-PT': 'pt-BR', pt_BR: 'pt-BR', 'ar-MA': 'ar', 'ru-UA': 'ru', 'xx-YY': 'en' };
    expect(Object.fromEntries(Object.keys(tags).map((tag) => [tag, normalizeLocale(tag, null)]))).toEqual(tags);
  });
});

describe('loadLocale', () => {
  afterEach(() => vi.unstubAllGlobals());

  const INDEX = { defaultLocale: 'en', supportedLocales: [{ code: 'en' }, { code: 'de' }, { code: 'fr' }] };
  function serve(files: Record<string, unknown>) {
    const mock = vi.fn(async (url: string) => (url in files ? new Response(JSON.stringify(files[url])) : new Response('<html>', { status: 200 })));
    vi.stubGlobal('fetch', mock);
    return mock;
  }

  it('resolves null instead of rejecting when the catalog is missing', async () => {
    vi.stubGlobal('fetch', vi.fn().mockImplementation(async () => new Response('', { status: 404 })));
    await expect(loadLocale('http://x', 'de', null)).resolves.toBeNull();
  });

  it('reads the list and one language, then only what is not there yet', async () => {
    const mock = serve({ '/dashboard/i18n/index.json': INDEX, '/dashboard/i18n/de.json': { phrases: { Save: 'Speichern' } }, '/dashboard/i18n/fr.json': { phrases: { Save: 'Enregistrer' } } });
    const english = await loadLocale('', 'en', null);
    expect(mock).toHaveBeenCalledTimes(1);
    const german = await loadLocale('', 'de-AT', english);
    expect(Object.keys(german!.locales)).toEqual(['de']);
    expect(await loadLocale('', 'de', german)).toBe(german);
    expect(Object.keys((await loadLocale('', 'fr', german))!.locales)).toEqual(['de', 'fr']);
    expect(mock).toHaveBeenCalledTimes(3);
  });

  it('reads the single file of an Admiral from before the catalog was split', async () => {
    serve({ '/dashboard/i18n/armada.json': { ...INDEX, locales: { de: { phrases: { Save: 'Speichern' } } } } });
    expect((await loadLocale('', 'de', null))!.locales.de.phrases).toEqual({ Save: 'Speichern' });
  });
});

describe('plurals without Intl.PluralRules (Hermes)', () => {
  it('agree with Intl for every shipped language', () => {
    const original = Intl.PluralRules;
    const codes = ['en', 'es', 'zh-Hans', 'yue-Hant', 'ja', 'de', 'fr', 'it', 'pt-BR', 'ru', 'ms', 'hi', 'ar'];
    const counts = [0, 1, 2, 3, 5, 10, 11, 12, 14, 21, 22, 25, 99, 100, 101, 102, 103, 111, 112, 200, 1001];
    const all = () => codes.flatMap((code) => counts.map((count) => `${code} ${count} ${pluralCategory(code, count)}`));
    const expected = all();
    try {
      (Intl as unknown as { PluralRules: unknown }).PluralRules = undefined;
      expect(all()).toEqual(expected);
    } finally {
      (Intl as unknown as { PluralRules: unknown }).PluralRules = original;
    }
  });
});

describe('formatLocale', () => {
  it('keeps the digits 0 to 9 in Arabic', () => {
    expect(new Intl.NumberFormat(formatLocale('ar')).format(123)).toBe('123');
    expect(formatLocale('de')).toBe('de');
  });
});

describe('date parsing and relative time', () => {
  it('parses seven fractional digits (server timestamps) to the millisecond', async () => {
    const { parseUtcMs } = await import('./catalog');
    expect(parseUtcMs('2026-10-07T21:18:12.9270491Z')).toBe(Date.parse('2026-10-07T21:18:12.927Z'));
    expect(parseUtcMs('2026-10-07T21:18:12Z')).toBe(Date.parse('2026-10-07T21:18:12Z'));
  });

  it('falls back to English when the engine has no Intl.RelativeTimeFormat (Hermes)', async () => {
    const { formatRelativeFromUtc } = await import('./catalog');
    const original = Intl.RelativeTimeFormat;
    const fiveMinutesAgo = new Date(Date.now() - 5 * 60 * 1000).toISOString();
    try {
      (Intl as unknown as { RelativeTimeFormat: unknown }).RelativeTimeFormat = undefined;
      expect(formatRelativeFromUtc('en', fiveMinutesAgo)).toBe('5 minutes ago');
    } finally {
      (Intl as unknown as { RelativeTimeFormat: unknown }).RelativeTimeFormat = original;
    }
    expect(formatRelativeFromUtc('en', fiveMinutesAgo)).toBe('5 minutes ago');
  });
});
