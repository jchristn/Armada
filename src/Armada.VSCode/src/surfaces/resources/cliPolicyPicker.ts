import * as vscode from 'vscode';
import type { CliPermissionPolicy } from 'armada-ai-client/types/models';
import { t, tf } from '../../i18n';

/** Asks for the CLI tool permission policy of a captain or an employee; undefined when the person closes the list. */
export async function pickCliPolicy(name: string, inheritLabel: string): Promise<{ value: CliPermissionPolicy | null } | undefined> {
  return vscode.window.showQuickPick([
    { label: t('Ask in Armada'), description: t('tool calls wait for approval in Needs You'), value: 'ApproveInArmada' as const },
    { label: t('Refuse'), description: t('tool calls that need permission are refused'), value: 'Refuse' as const },
    { label: t('Bypass'), description: t('the CLI runs tools without asking'), value: 'Bypass' as const },
    { label: inheritLabel, value: null },
  ], { title: tf('CLI tool permissions for {{name}}', { name }) });
}
