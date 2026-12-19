/*
 * Finds the strings the chat, the extension's webviews and the commands around them show, by reading their sources:
 * the literal argument of every t() and tf(), and the labels, titles, notes and hints that a page translates when it
 * draws them. Used by i18nWebviews.test.ts; not itself a test.
 */

import * as fs from 'fs';
import * as path from 'path';
import * as ts from 'typescript';

/** Properties whose text a detail page or a form translates when it draws them. */
const DRAWN = new Set(['title', 'label', 'note', 'empty', 'failed', 'name', 'placeholder', 'submitLabel', 'intro', 'hint', 'summary']);

/** The literal text of an expression: a string, or a choice between strings. */
function literals(node: ts.Node | undefined): string[] {
  if (!node) return [];
  if (ts.isStringLiteralLike(node)) return [node.text];
  if (ts.isConditionalExpression(node)) return [...literals(node.whenTrue), ...literals(node.whenFalse)];
  if (ts.isParenthesizedExpression(node) || ts.isAsExpression(node)) return literals(node.expression);
  if (ts.isBinaryExpression(node)) return [...literals(node.left), ...literals(node.right)];
  return [];
}

/** True for text a person reads, not an identifier, a command id or a route. */
const readable = (text: string): boolean => /[A-Za-z]/.test(text) && !/^[a-z]+[A-Za-z]*$/.test(text) && !/^(armada[.:]|\/|https?:|__|\$\()/.test(text) && text !== 'Armada';

/** The display strings of one source file. `drawn` also takes the labels its page translates itself. */
export function displayStrings(file: string, drawn: boolean): string[] {
  const source = ts.createSourceFile(file, fs.readFileSync(file, 'utf8'), ts.ScriptTarget.Latest, true, path.extname(file) === '.tsx' ? ts.ScriptKind.TSX : ts.ScriptKind.TS);
  const found = new Set<string>();
  const visit = (node: ts.Node): void => {
    if (ts.isCallExpression(node)) {
      const called = ts.isIdentifier(node.expression) ? node.expression.text : ts.isPropertyAccessExpression(node.expression) ? node.expression.name.text : '';
      if (called === 't' || called === 'tf') literals(node.arguments[0]).forEach((text) => found.add(text));
      else if (drawn && called === 'section') literals(node.arguments[0]).forEach((text) => found.add(text));
      else if (drawn && called === 'table' && node.arguments[0] && ts.isArrayLiteralExpression(node.arguments[0])) {
        for (const row of node.arguments[0].elements) if (ts.isArrayLiteralExpression(row)) literals(row.elements[0]).filter(readable).forEach((text) => found.add(text));
      }
    }
    if (drawn && ts.isPropertyAssignment(node) && DRAWN.has(node.name.getText())) literals(node.initializer).filter(readable).forEach((text) => found.add(text));
    ts.forEachChild(node, visit);
  };
  visit(source);
  return [...found].filter(Boolean);
}
