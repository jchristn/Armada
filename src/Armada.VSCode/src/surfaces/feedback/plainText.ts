/*
 * What agents write (findings, positions, questions) is outside text. VS Code gets it as plain text only: a plain text
 * document, a diagnostic's message, or a quick pick row, never as Markdown and never in a command link.
 */

import * as vscode from 'vscode';

/** Longest text shown on one line of a picker or a problem. */
const MAX_LINE = 400;

/** One line of plain text without control characters, with `$(name)` kept from drawing an icon. */
export function plainLine(text: string | null | undefined, max = MAX_LINE): string {
  const line = (text ?? '').replace(/[\u0000-\u001f\u007f\u200b-\u200f\u202a-\u202e\u2066-\u2069]+/g, ' ').replace(/\$\(/g, '$ (').trim();
  return line.length > max ? `${line.slice(0, max - 3)}...` : line;
}

/** Opens text as a plain text document, where no link or markup of an agent does anything. */
export async function showPlainText(content: string): Promise<void> {
  const document = await vscode.workspace.openTextDocument({ language: 'plaintext', content });
  await vscode.window.showTextDocument(document, { preview: true, viewColumn: vscode.ViewColumn.Active });
}

/** A heading and its text, or nothing when there is no text. */
export function part(heading: string, text: string | null | undefined): string {
  return text?.trim() ? `${heading}\n${text.trim()}` : '';
}
