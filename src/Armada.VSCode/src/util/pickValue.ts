import * as vscode from 'vscode';
import { humanize } from '../surfaces/ops/presentation';

/** Asks for one of Armada's fixed values, shown in words of the display language. Resolves the value itself, or undefined. */
export async function pickValue<T extends string>(values: readonly T[], options: vscode.QuickPickOptions): Promise<T | undefined> {
  return (await vscode.window.showQuickPick(values.map((value) => ({ label: humanize(value), value })), options))?.value;
}
