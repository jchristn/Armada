/**
 * The pseudo-locale: English text with accented letters, brackets and a third more length. A page read in it shows a
 * sentence that never went through the catalog (no brackets) and a layout that only fits English (cut-off text). It
 * is generated, so the catalog holds no strings for it, and no language picker lists it outside a development build.
 * The TUI has the same transformation in PseudoLocale.cs, and both are tested with the same samples.
 */
export const PSEUDO_LOCALE = 'en-XA';

const PLAIN = 'abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ';
const ACCENTED = '\u00e1\u0180\u00e7\u0111\u00e9\u0192\u011d\u0125\u00ed\u0135\u0137\u013c\u0271\u00f1\u00f3\u00fe\u01eb\u0159\u0161\u0165\u00fa\u1e7d\u0175\u1e8b\u00fd\u017e\u00c1\u0181\u00c7\u0110\u00c9\u0191\u011c\u0124\u00cd\u0134\u0136\u013b\u1e40\u00d1\u00d3\u00de\u01ea\u0158\u0160\u0164\u00da\u1e7c\u0174\u1e8a\u00dd\u017d';

function accent(text: string): string {
  let result = '';
  for (const letter of text) {
    const index = PLAIN.indexOf(letter);
    result += index < 0 ? letter : ACCENTED[index];
  }
  return result;
}

/** The text in the pseudo-locale. `{{placeholders}}` and the syntax of ICU plurals stay as they are. */
export function pseudoLocalize(text: string): string {
  const trimmed = text.trim();
  if (!trimmed) return text;
  let result = '';
  let depth = 0;
  let letters = 0;
  let i = 0;
  while (i < trimmed.length) {
    // Text stands outside braces or inside a plural branch (an even depth). At an odd depth it is plural syntax.
    const isText = depth % 2 === 0;
    if (isText && trimmed.startsWith('{{', i)) {
      const end = trimmed.indexOf('}}', i);
      if (end >= 0) {
        result += trimmed.slice(i, end + 2);
        i = end + 2;
        continue;
      }
    }
    const letter = trimmed[i];
    if (letter === '{') depth++;
    if (letter === '}' && depth > 0) depth--;
    if (isText && letter !== '{' && letter !== '}') {
      result += accent(letter);
      letters++;
    } else {
      result += letter;
    }
    i++;
  }
  return `[${result}${'~'.repeat(Math.ceil(letters / 3))}]`;
}
