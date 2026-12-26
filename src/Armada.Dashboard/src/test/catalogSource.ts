/** The translation catalog as one JSON text: the list of languages and every language's file (src/Armada.Core/Resources/i18n). */
const FILES = import.meta.glob<string>('/../Armada.Core/Resources/i18n/*.json', { eager: true, query: '?raw', import: 'default' });
const file = (name: string) => Object.entries(FILES).find(([path]) => path.endsWith(`/i18n/${name}.json`))?.[1];
const index = JSON.parse(file('index') ?? '{}') as { defaultLocale: string; supportedLocales: { code: string }[] };

const catalogSource = JSON.stringify({
  ...index,
  locales: Object.fromEntries(index.supportedLocales.map(({ code }) => [code, file(code)] as const).filter(([, text]) => text).map(([code, text]) => [code, JSON.parse(text!)])),
});
export default catalogSource;
