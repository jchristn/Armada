/*
 * Choosing whom to talk to: a quick pick of the executives, a page at a time, with a row that opens the page to create
 * one. The chat starts a new conversation with the executive picked.
 */

import * as vscode from 'vscode';
import { enumerateExecutives } from 'armada-ai-client';
import type { Employee } from 'armada-ai-client/types/models';
import { t, tf } from '../../i18n';

/** How many executives the picker reads at a time. */
const PAGE_SIZE = 25;

/** The address of the page that creates an executive. */
export const NEW_EXECUTIVE_PATH = '/executives/new';

/** An executive's name with its title, as a person reads it. */
export function executiveText(executive: Pick<Employee, 'name'> & { title?: string | null }): string {
  return executive.title ? `${executive.name}, ${executive.title}` : executive.name;
}

/** True while an executive's work is frozen. */
export function executiveFrozen(executive: Pick<Employee, 'status'> | null | undefined): boolean {
  return String(executive?.status ?? '') === 'Frozen';
}

type Row = vscode.QuickPickItem & { id: string };

/**
 * Asks which executive to talk to.
 * @returns The executive picked, 'new' for the create page, or undefined when the person closed the picker.
 */
export async function pickExecutive(currentId: string | null): Promise<Employee | 'new' | undefined> {
  const quickPick = vscode.window.createQuickPick<Row>();
  quickPick.title = t('Executives');
  quickPick.placeholder = t('Choose whom you talk to.');
  quickPick.matchOnDescription = true;
  quickPick.busy = true;
  const found: Employee[] = [];
  let token: string | null = null;
  let total = 0;
  const rows = (): Row[] => [
    ...found.map((e) => ({
      label: `${e.id === currentId ? '$(check) ' : ''}${e.name}`,
      description: [e.title ?? '', executiveFrozen(e) ? t('Frozen') : ''].filter(Boolean).join(' · '),
      id: e.id,
    })),
    ...(found.length < total ? [{ label: `$(ellipsis) ${tf('Show more ({{count}} left)', { count: total - found.length })}`, id: '__more', alwaysShow: true }] : []),
    { label: `$(add) ${t('New executive')}`, id: '__new', alwaysShow: true },
  ];
  const loadPage = async (): Promise<void> => {
    quickPick.busy = true;
    try {
      const page = await enumerateExecutives({ excludeRetired: true, maxResults: PAGE_SIZE, continuationToken: token });
      found.push(...(page.objects ?? []));
      total = page.totalRecords ?? found.length;
      token = page.continuationToken ?? null;
      if (!token) total = found.length;
    } catch {
      quickPick.placeholder = t('The executives could not be read.');
    }
    quickPick.busy = false;
    quickPick.items = rows();
  };
  const picked = await new Promise<string | undefined>((resolve) => {
    quickPick.onDidAccept(() => {
      const id = quickPick.selectedItems[0]?.id;
      if (id === '__more') {
        void loadPage();
        return;
      }
      resolve(id);
    });
    quickPick.onDidHide(() => resolve(undefined));
    quickPick.show();
    void loadPage();
  });
  quickPick.dispose();
  if (!picked) return undefined;
  if (picked === '__new') return 'new';
  return found.find((e) => e.id === picked);
}
