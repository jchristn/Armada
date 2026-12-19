/*
 * Text to read, such as a dispute, a hire request or the output of a command, as a read-only document. An untitled
 * document would do as a display too, but VS Code takes it for unsaved work and asks to save it when it is closed.
 */

import * as vscode from 'vscode';
import { t } from '../i18n';

/** URI scheme of these documents. */
export const READ_ONLY_TEXT_SCHEME = 'armada-text';

/** Longest name on the tab. */
const MAX_NAME = 60;

const contents = new Map<string, string>();
let registered = false;
let opened = 0;

/** Serves the documents. A window that was reloaded still has the tab and no longer the text, and then says so. */
export function registerReadOnlyText(): vscode.Disposable {
  registered = true;
  const provider = vscode.workspace.registerTextDocumentContentProvider(READ_ONLY_TEXT_SCHEME, {
    provideTextDocumentContent: (uri) => contents.get(uri.path) ?? t('The text was not kept.'),
  });
  const closed = vscode.workspace.onDidCloseTextDocument((document) => {
    if (document.uri.scheme === READ_ONLY_TEXT_SCHEME) contents.delete(document.uri.path);
  });
  return new vscode.Disposable(() => {
    registered = false;
    contents.clear();
    provider.dispose();
    closed.dispose();
  });
}

/** The first line with words in it, without Markdown signs, as a name for the tab. */
export function nameOfText(content: string): string {
  for (const line of content.split('\n', 20)) {
    const name = line.replace(/[^\p{L}\p{N} .,'()-]+/gu, ' ').replace(/\s+/g, ' ').trim();
    if (name) return name.length > MAX_NAME ? `${name.slice(0, MAX_NAME - 3)}...` : name;
  }
  return 'Armada';
}

/** Opens text to read. It cannot be edited, and closing it asks nothing. */
export async function showReadOnlyText(content: string, language = 'plaintext', options: vscode.TextDocumentShowOptions = { preview: false }): Promise<void> {
  if (!registered) registerReadOnlyText();
  opened += 1;
  const uri = vscode.Uri.from({ scheme: READ_ONLY_TEXT_SCHEME, path: `/${opened}/${nameOfText(content)}` });
  contents.set(uri.path, content);
  let document = await vscode.workspace.openTextDocument(uri);
  if (document.languageId !== language) document = await vscode.languages.setTextDocumentLanguage(document, language);
  await vscode.window.showTextDocument(document, options);
}
