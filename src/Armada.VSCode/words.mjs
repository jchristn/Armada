// Writes the extension's words that cannot come from the Admiral at run time, from the shared translation catalog
// (src/Armada.Core/Resources/i18n):
//
//   package.nls.<locale>.json   the command titles, settings, views and welcome texts of package.json. VS Code reads
//                               them in its own display language. package.nls.json is the English source: edit it.
//   src/offlineWords.json       the words of connecting and signing in, used until an Admiral's catalog is read.
//
//   node words.mjs            writes the files (npm run words)
//   node words.mjs --check    changes nothing; lists what is missing or out of date and exits 1 (run by npm test)
import * as fs from 'node:fs';
import * as path from 'node:path';
import { fileURLToPath } from 'node:url';
import ts from 'typescript';

const root = path.dirname(fileURLToPath(import.meta.url));
const check = process.argv.includes('--check');
const readCatalog = (name) => JSON.parse(fs.readFileSync(path.resolve(root, '..', 'Armada.Core', 'Resources', 'i18n', `${name}.json`), 'utf8'));
const catalog = readCatalog('index');
catalog.locales = Object.fromEntries(catalog.supportedLocales.filter((meta) => meta.code !== 'en').map((meta) => [meta.code, readCatalog(meta.code)]));

/** VS Code's names for the catalog's locales. */
const VSCODE_LOCALES = { 'zh-Hans': 'zh-cn', 'zh-Hant': 'zh-tw', 'yue-Hant': 'zh-hk', 'pt-BR': 'pt-br' };

/** The sources whose words are needed before an Admiral answers. */
const OFFLINE_SOURCES = ['src/connection', 'src/transport', 'src/extension.ts', 'src/util/format.ts'];

const problems = [];
const missing = new Set();
const locales = catalog.supportedLocales.map((meta) => meta.code).filter((code) => code !== 'en');

/** The catalog's translation of one string, or undefined (recorded as missing). */
function translate(locale, text) {
  const pack = catalog.locales[locale] ?? {};
  const found = pack.phrases?.[text] ?? pack.terms?.[text];
  if (found) return found;
  if (text.endsWith('...')) {
    const base = text.slice(0, -3);
    const short = pack.phrases?.[base] ?? pack.terms?.[base];
    if (short) return `${short}...`;
  }
  missing.add(`${locale}: ${text}`);
  return text;
}

/** A contribution's text: every line on its own, only the label of a command link, and what follows "Armada: ". */
function translateContribution(locale, text) {
  return text.split('\n').map((line) => {
    const link = /^\[([^\]]+)\](\([^)]*\))$/.exec(line);
    if (link) return `[${translate(locale, link[1])}]${link[2]}`;
    if (line.startsWith('Armada: ')) return `Armada: ${translate(locale, line.slice(8))}`;
    return translate(locale, line);
  }).join('\n');
}

/** A command's title names an action, so a word that is also a state takes its action key ("Open|verb"). */
function translateNamed(locale, key, text) {
  const verb = `${text}|verb`;
  const pack = catalog.locales[locale] ?? {};
  const action = key.startsWith('command.') ? pack.phrases?.[verb] ?? pack.terms?.[verb] : undefined;
  return action ?? translateContribution(locale, text);
}

/** The strings an expression can be: a literal, or a choice between literals. */
function literals(node) {
  if (!node) return [];
  if (ts.isStringLiteralLike(node)) return [node.text];
  if (ts.isConditionalExpression(node)) return [...literals(node.whenTrue), ...literals(node.whenFalse)];
  if (ts.isParenthesizedExpression(node)) return literals(node.expression);
  if (ts.isBinaryExpression(node)) return [...literals(node.left), ...literals(node.right)];
  return [];
}

/** Every string passed to t() or tf() in a file or directory. */
function translatedStrings(entry) {
  const file = path.join(root, entry);
  if (fs.statSync(file).isDirectory()) return fs.readdirSync(file).flatMap((name) => translatedStrings(`${entry}/${name}`));
  const found = [];
  const visit = (node) => {
    if (ts.isCallExpression(node) && ts.isIdentifier(node.expression) && ['t', 'tf'].includes(node.expression.text)) found.push(...literals(node.arguments[0]));
    ts.forEachChild(node, visit);
  };
  visit(ts.createSourceFile(file, fs.readFileSync(file, 'utf8'), ts.ScriptTarget.Latest, true));
  return found;
}

/** Writes a JSON file, or in a check says that it is out of date. */
function write(name, value) {
  const file = path.join(root, name);
  const text = `${JSON.stringify(value, null, 2)}\n`;
  if (!check) fs.writeFileSync(file, text);
  else if (!fs.existsSync(file) || fs.readFileSync(file, 'utf8') !== text) problems.push(`${name} is out of date: run "npm run words"`);
}

// package.json: every text a person reads is a %key% of package.nls.json.
const manifest = JSON.parse(fs.readFileSync(path.join(root, 'package.json'), 'utf8'));
const english = JSON.parse(fs.readFileSync(path.join(root, 'package.nls.json'), 'utf8'));
const READ = new Set(['title', 'shortTitle', 'description', 'markdownDescription', 'deprecationMessage', 'enumDescriptions', 'enumItemLabels', 'name', 'contextualTitle', 'contents', 'label', 'placeholder']);
const used = new Set();
/** The product's name, and the names of the languages in themselves. */
const same = new Set(['Armada', ...catalog.supportedLocales.map((meta) => meta.nativeLabel)]);
function readText(value, where) {
  const key = /^%(.+)%$/.exec(value)?.[1];
  if (key) {
    used.add(key);
    if (!english[key]) problems.push(`package.nls.json has no "${key}" (${where})`);
  } else if (!same.has(value)) problems.push(`package.json ${where} is not localized: "${value}". Put it in package.nls.json and write its %key%`);
}
function readContributions(value, where) {
  if (Array.isArray(value)) value.forEach((item, index) => readContributions(item, `${where}[${index}]`));
  else if (value && typeof value === 'object') {
    for (const [name, child] of Object.entries(value)) {
      if (READ.has(name) && typeof child === 'string') readText(child, `${where}.${name}`);
      else if (READ.has(name) && Array.isArray(child)) child.forEach((item) => readText(item, `${where}.${name}`));
      else readContributions(child, `${where}.${name}`);
    }
  }
}
readText(manifest.description, 'description');
readContributions(manifest.contributes, 'contributes');
for (const key of Object.keys(english)) if (!used.has(key)) problems.push(`package.nls.json "${key}" is not used in package.json`);

for (const locale of locales) {
  write(`package.nls.${VSCODE_LOCALES[locale] ?? locale}.json`, Object.fromEntries(Object.entries(english).map(([key, text]) => [key, translateNamed(locale, key, text)])));
}

const offline = [...new Set(OFFLINE_SOURCES.flatMap(translatedStrings))].filter((text) => /[A-Za-z]/.test(text)).sort();
write('src/offlineWords.json', {
  defaultLocale: 'en',
  supportedLocales: catalog.supportedLocales,
  locales: Object.fromEntries(locales.map((locale) => [locale, { phrases: Object.fromEntries(offline.map((text) => [text, translate(locale, text)])) }])),
});

for (const entry of missing) problems.push(`no translation in the shared catalog: ${entry}`);
if (problems.length) {
  console.error(problems.join('\n'));
  process.exitCode = 1;
}
