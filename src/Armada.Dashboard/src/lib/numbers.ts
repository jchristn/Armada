/*
 * Numbers with decimals in the reader's language: 2.4 in English, 2,4 in German. The dashboard, the phone app and the
 * VS Code extension share this module, and each says which language it shows.
 */

let _Locale: string | undefined;

/** Says which language numbers are written in. Undefined is the runtime's own. */
export function setNumberLocale(locale: string | undefined): void {
  // Arabic keeps the digits 0 to 9, as formatLocale of the i18n catalog does.
  _Locale = locale && /^ar(-|$)/i.test(locale) ? `${locale}-u-nu-latn` : locale;
}

function write(value: number, minimum: number, maximum: number): string {
  try {
    return value.toLocaleString(_Locale, { minimumFractionDigits: minimum, maximumFractionDigits: maximum });
  } catch {
    return value.toFixed(minimum);
  }
}

/** A number with exactly this many decimals. */
export function fixed(value: number, decimals: number): string {
  return write(value, decimals, decimals);
}

/** A number with at most this many decimals, without zeros at the end. */
export function atMost(value: number, decimals: number): string {
  return write(value, 0, decimals);
}

/** A share from 0 to 1 as a percentage. Every client writes the sign right behind the number, in every language. */
export function percentOf(share: number, decimals = 0): string {
  return `${atMost(share * 100, decimals)}%`;
}

/** Text of the API that holds numbers written the English way ("1,234 of 2,000 (61.7%)"), with the reader's separators. */
export function localizeNumbers(text: string): string {
  const sample = /^12(\D*)345(\D+)6$/.exec(write(12345.6, 1, 1));
  if (!sample || (sample[1] === ',' && sample[2] === '.')) return text;
  return text.replace(/(?<=\d)[.,](?=\d)/g, (separator) => (separator === ',' ? sample[1] : sample[2]));
}
