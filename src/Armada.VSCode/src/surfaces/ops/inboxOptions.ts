import * as vscode from 'vscode';
import { answerInboxItem } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { inboxAnswers } from '@dashboard/lib/inboxAnswers';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { t, tf } from '../../i18n';
import { plainLine } from '../feedback/plainText';
import { inboxDetail, inboxTitle, translate } from './inboxWords';

const ICONS: Record<string, string> = { retry_landing: 'refresh', restart: 'refresh', cancel: 'close', resume: 'debug-continue', pause: 'debug-pause' };
const OTHER_ICON = 'circle-outline';

/**
 * Offer every option a Needs You item declares, next to its page, and send the one that is chosen. What starts or ends
 * work is asked first. Returns 'open' when the page is wanted or the item has no such option.
 */
export async function answerOption(item: InboxItem): Promise<'answered' | 'dismissed' | 'open'> {
  const answers = item.id ? inboxAnswers(translate, item) : [];
  if (answers.length === 0) return 'open';
  const order = item.kind === INBOX_KINDS.wakeAttention;
  const row = await vscode.window.showQuickPick([
    ...answers.map((answer) => ({ label: `$(${ICONS[answer.option] ?? OTHER_ICON}) ${answer.label}`, detail: plainLine(answer.question, 300), answer })),
    { label: `$(link-external) ${t(order ? 'See the standing order' : 'Open Mission')}`, detail: order ? t('What it is asked to do, and its latest wakes.') : undefined, answer: undefined },
  ], { title: plainLine(inboxTitle(item), 120), placeHolder: plainLine(inboxDetail(item), 300) });
  if (!row) return 'dismissed';
  const answer = row.answer;
  if (!answer) return 'open';
  if (answer.asks && (await vscode.window.showWarningMessage(answer.question, { modal: true }, answer.label)) !== answer.label) return 'dismissed';
  await answerInboxItem(item.id as string, { option: answer.option, ...(item.kind === INBOX_KINDS.review ? { seenUtc: item.waitingSinceUtc } : {}) });
  void vscode.window.showInformationMessage(tf('Answered "{{title}}".', { title: inboxTitle(item) }));
  return 'answered';
}
