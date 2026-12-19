import * as vscode from 'vscode';
import { getSnoozedInbox, snoozeInboxItem } from 'armada-ai-client';
import { t, tf } from '../../i18n';
import { plainLine } from '../feedback/plainText';
import { inboxDetail, inboxTitle } from './inboxWords';

/** Lists what the person put aside and brings back what they pick. True when something came back. */
export async function bringBack(): Promise<boolean> {
  const aside = (await getSnoozedInbox()).filter((item) => item.id);
  if (aside.length === 0) {
    void vscode.window.showInformationMessage(t('Nothing is put aside.'));
    return false;
  }
  const picked = await vscode.window.showQuickPick(
    aside.map((item) => ({ label: plainLine(inboxTitle(item), 120), detail: plainLine(inboxDetail(item), 300), id: item.id as string })),
    { title: tf('Put aside ({{count}})', { count: aside.length }), placeHolder: t('Bring back'), canPickMany: true },
  );
  if (!picked?.length) return false;
  for (const row of picked) await snoozeInboxItem(row.id, 0);
  return true;
}
