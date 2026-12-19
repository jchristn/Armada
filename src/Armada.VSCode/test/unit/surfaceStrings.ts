/*
 * Finds text a person reads that does not pass through the shared catalog, by reading the extension's sources. Used by
 * i18nSurface.test.ts; not itself a test.
 */

import * as fs from 'fs';
import * as path from 'path';
import * as ts from 'typescript';

/** One string of a source file. `shown`: VS Code shows it as it is written, so only t() or tf() can localize it. */
export interface RawString {
  file: string;
  line: number;
  text: string;
  shown: boolean;
}

/** VS Code calls that show their text. */
const SHOWS = new Set(['showInformationMessage', 'showWarningMessage', 'showErrorMessage', 'showQuickPick', 'showInputBox', 'setStatusBarMessage', 'withProgress', 'createWebviewPanel', 'showOpenDialog', 'showSaveDialog', 'pickValue']);

/** Options of those calls, and properties of the items they return, that are text. */
const SHOWN_PROPERTIES = new Set(['title', 'prompt', 'placeHolder', 'placeholder', 'label', 'description', 'detail', 'tooltip', 'openLabel', 'saveLabel', 'message']);

/** Properties of a status bar item, a tree item, a view or a quick pick that are text. */
const SHOWN_ASSIGNMENTS = new Set(['text', 'tooltip', 'description', 'placeholder', 'title', 'name', 'message']);

/** Properties whose English text a page, a form or the resource tree translates when it draws them. */
const DRAWN = new Set(['title', 'label', 'plural', 'note', 'empty', 'submitLabel', 'intro', 'hint', 'showResult', 'summary']);

const TRANSLATES = new Set(['t', 'tf', 'keys', 'loginKey']);

const called = (call: ts.CallExpression): string => ts.isIdentifier(call.expression) ? call.expression.text : ts.isPropertyAccessExpression(call.expression) ? call.expression.name.text : '';

/** A template's own text, without its ${values}. */
const textOf = (node: ts.StringLiteralLike | ts.TemplateExpression): string => ts.isTemplateExpression(node) ? [node.head.text, ...node.templateSpans.map((span) => span.literal.text)].join(' ') : node.text;

/** Letters left once the product name, codicons, command ids and units are gone. */
const hasWords = (text: string): boolean => /[A-Za-z]{2,}/.test(text.replace(/\$\([\w~-]+\)/g, '').replace(/\bArmada\b/g, '').replace(/`[^`]*`/g, '').replace(/\b(ms|API)\b/g, ''));

/** The text between the tags of a piece of HTML (other text is returned unchanged). */
const withoutTags = (text: string): string => /<\/?[a-z!][^>]*>|="/i.test(text) ? text.replace(/<(style|script)[^>]*>[\s\S]*?<\/\1>/gi, ' ').replace(/<[^>]*>/g, ' ').replace(/[\w-]+="[^"]*"?/g, ' ').replace(/&\w+;/g, ' ') : text;

/** Ids, file names, settings, URLs and the guards of a constructor's arguments. */
const isIdentifier = (text: string): boolean => /^\s*[\w./:@~-]+\s*$/.test(text) || /^\s*(https?:|\/|\[|(nav|resource|employee):|armada(Nav|Mission|Vessel|Voyage|Captain|Merge|Inbox|Resource|Employee|Fleet)\b)/.test(text) || /^\w+(, \w+)*( and \w+)? (is|are) required$/.test(text);

/** Text with more than one word in it. */
const isProse = (text: string): boolean => /[A-Za-z]{2,}[ ,.:]+[A-Za-z]{2,}/.test(withoutTags(text)) && !isIdentifier(text);

/** Where a string is used: whether t() or tf() gets it, whether VS Code shows it, and the property it belongs to. */
function usage(node: ts.Node): { translated: boolean; shown: boolean; drawn: boolean; logged: boolean } {
  const result = { translated: false, shown: false, drawn: false, logged: false };
  let property: string | undefined;
  let child = node;
  for (let parent = node.parent; parent; child = parent, parent = parent.parent) {
    if (ts.isPropertyAssignment(parent) && parent.initializer === child && property === undefined) {
      property = parent.name.getText();
      if (DRAWN.has(property)) result.drawn = true;
    }
    if (ts.isBinaryExpression(parent) && parent.operatorToken.kind !== ts.SyntaxKind.EqualsToken && /^[=!]==?$/.test(parent.operatorToken.getText())) return result;
    if (ts.isBinaryExpression(parent) && parent.operatorToken.kind === ts.SyntaxKind.EqualsToken && parent.right === child && ts.isPropertyAccessExpression(parent.left) && SHOWN_ASSIGNMENTS.has(parent.left.name.text)) result.shown = true;
    if (ts.isElementAccessExpression(parent) && parent.argumentExpression === child) return result;
    if (ts.isCallExpression(parent) && parent.arguments.includes(child as ts.Expression)) {
      const name = called(parent);
      if (TRANSLATES.has(name)) result.translated = true;
      if (/\b(log|output|_?Log)\b/i.test(parent.expression.getText())) result.logged = true;
      if (SHOWS.has(name) && (property === undefined || SHOWN_PROPERTIES.has(property))) result.shown = name === 'createWebviewPanel' ? parent.arguments[1] === child : name !== 'pickValue' || property !== undefined;
      else if (!['map', 'filter', 'concat', 'push', 'join', 'then'].includes(name)) return result;
    }
    if (ts.isStatement(parent)) return result;
  }
  return result;
}

/** Every string of a file that could reach a person and is not given to t() or tf(). */
export function rawStrings(root: string, file: string): RawString[] {
  const source = ts.createSourceFile(file, fs.readFileSync(path.join(root, file), 'utf8'), ts.ScriptTarget.Latest, true);
  const found: RawString[] = [];
  const visit = (node: ts.Node): void => {
    if (ts.isImportDeclaration(node) || ts.isExportDeclaration(node) || ts.isLiteralTypeNode(node)) return;
    if (ts.isStringLiteralLike(node) || ts.isTemplateExpression(node)) {
      const text = textOf(node);
      const use = usage(node);
      const shown = use.shown && hasWords(text);
      if (!use.translated && !use.logged && (shown || (use.drawn && ts.isStringLiteralLike(node) && /^[A-Z][a-z]/.test(text)) || (isProse(text) && hasWords(text)))) {
        found.push({ file, line: source.getLineAndCharacterOfPosition(node.getStart()).line + 1, text: ts.isStringLiteralLike(node) ? text : node.getText().slice(1, -1), shown });
      }
    }
    ts.forEachChild(node, visit);
  };
  visit(source);
  return found;
}

/** Every TypeScript file below a directory, relative to the root. */
export function sourceFiles(root: string, directory: string): string[] {
  return fs.readdirSync(path.join(root, directory), { withFileTypes: true }).flatMap((entry) => entry.isDirectory() ? sourceFiles(root, `${directory}/${entry.name}`) : entry.name.endsWith('.ts') ? [`${directory}/${entry.name}`] : []);
}
