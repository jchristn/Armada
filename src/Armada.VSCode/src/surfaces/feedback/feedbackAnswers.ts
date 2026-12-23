/*
 * Answering the feedback loop from Needs You: an escalation with its options as rows and the recommended one marked, a
 * dispute with both positions and a decision that binds both, and a guard's freeze with what tripped in one sentence.
 * Every answer goes through the inbox, so it is the same act as on the dashboard and the phone.
 */

import * as vscode from 'vscode';
import { answerInboxItem, getEmployee } from 'armada-ai-client';
import { DISPUTE_CHOICES, FINDING_SEVERITY_TEXT } from '@dashboard/lib/feedback';
import { disputeSides, FREEZE_ACTION_TEXT, isFeedbackKind, limitToPass } from '@dashboard/lib/feedbackWords';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import type { Dispute, Escalation, InboxAnswerRequest, InboxItem } from 'armada-ai-client/types/models';
import { t, tf } from '../../i18n';
import { answerProposal, explainFailure } from '../ask/proposalAnswers';
import { inboxDetail, inboxTitle } from '../ops/inboxWords';
import { part, plainLine, showPlainText } from './plainText';

interface Row extends vscode.QuickPickItem {
  /** Asks for what the answer needs; undefined when the person left. */
  request?: () => Promise<InboxAnswerRequest | undefined>;
  other?: 'snooze' | 'page';
}

const WORDS = {
  whole: 'Both sides are in the editor. Your decision counts for both, and it is final.',
  answerWords: 'Answer in words',
  snooze: 'Put this aside',
  page: 'Open the page',
} as const;

/** Asks for a text that may not stay empty. */
async function askText(title: string, prompt: string, value?: string, valid: (text: string) => string | undefined = () => undefined): Promise<string | undefined> {
  const text = await vscode.window.showInputBox({ title, prompt, value, ignoreFocusOut: true, validateInput: (entered) => (entered.trim() ? valid(entered.trim()) : t('Write something first.')) });
  return text?.trim() || undefined;
}

function escalationRows(escalation: Escalation): Row[] {
  const rows = escalation.options.map((option, index): Row => ({
    label: plainLine(option.label),
    description: escalation.recommendation === index + 1 ? `$(star-full) ${t('Recommended')}` : undefined,
    detail: plainLine(option.detail) || undefined,
    // An answer cannot be taken back, so a click in the list only chooses: it is sent after Send the answer, as the
    // dashboard and the phone ask first.
    request: async () => {
      const send = t('Send the answer');
      const asked = await vscode.window.showWarningMessage(plainLine(option.label), { modal: true, detail: plainLine(escalation.question) }, send);
      return asked === send ? { option: 'choose', choice: String(index + 1) } : undefined;
    },
  }));
  return [...rows, {
    label: `$(edit) ${t(WORDS.answerWords)}`,
    request: async () => {
      const reason = await askText(t(WORDS.answerWords), plainLine(escalation.question));
      return reason ? { option: 'answer', reason } : undefined;
    },
  }];
}

/** The question with its context and options as a plain text page, for a question that does not fit in a picker. */
export function escalationText(item: InboxItem, escalation: Escalation): string {
  return [
    item.askedBy ? tf('{{name}} asks', { name: item.askedBy }) : '',
    escalation.question,
    part(t('What it needs to know'), escalation.context),
    ...escalation.options.map((option, index) => `${index + 1}. ${option.label}${escalation.recommendation === index + 1 ? ` (${t('Recommended')})` : ''}${option.detail ? `\n   ${option.detail}` : ''}`),
  ].filter(Boolean).join('\n\n') + '\n';
}

/** Both positions of a dispute as a plain text page. */
export function disputeText(dispute: Dispute, author: string, addressee: string, held = ''): string {
  return [
    dispute.subject,
    held,
    t(dispute.blocking ? FINDING_SEVERITY_TEXT.Blocking : FINDING_SEVERITY_TEXT.NonBlocking),
    part(`${t('Raised the finding')}: ${author}`, dispute.author.text || t('Gave no reason.')),
    part(t('What it points to'), dispute.author.evidence),
    part(`${t('Does not agree')}: ${addressee}`, dispute.addressee.text || t('Gave no reason.')),
    part(t('What it points to'), dispute.addressee.evidence),
  ].filter(Boolean).join('\n\n') + '\n';
}

async function disputeRows(item: InboxItem, dispute: Dispute): Promise<Row[]> {
  const names = new Map(await Promise.all(disputeSides(dispute).map(async (id): Promise<[string, string]> => [id, await getEmployee(id).then((employee) => employee.name).catch(() => '')])));
  const author = names.get(dispute.author.employeeId ?? '') || item.messageParams?.author || t('A person');
  const addressee = names.get(dispute.addressee.employeeId ?? '') || item.messageParams?.addressee || t('A person');
  await showPlainText(disputeText(dispute, author, addressee, dispute.holderEmployeeId ? inboxDetail(item) : ''));
  return DISPUTE_CHOICES.map((choice) => ({
    label: t(choice.label),
    detail: t(choice.help),
    request: async () => {
      const reason = await askText(t(choice.label), t('Why? Both read this.'));
      return reason ? { option: choice.option, reason } : undefined;
    },
  }));
}

function freezeRows(item: InboxItem): Row[] {
  const takes = (option: string): boolean => (item.options ?? ['release']).includes(option);
  const close = t('End this work');
  const passes = limitToPass(item);
  return [
    { label: `$(play) ${t('Let it go on')}`, detail: t(FREEZE_ACTION_TEXT.release), request: async () => ({ option: 'release' }) },
    ...(takes('raise_limit') ? [{
      label: `$(arrow-up) ${t('Go on with a higher limit')}`, detail: t(FREEZE_ACTION_TEXT.raise_limit),
      request: async () => {
        const limit = await askText(tf('New limit (more than {{limit}})', { limit: passes }), inboxDetail(item), undefined, (text) => (/^[1-9]\d{0,8}$/.test(text) && Number(text) > passes ? undefined : tf('Enter a whole number above {{limit}}.', { limit: passes })));
        return limit ? { option: 'raise_limit', choice: limit } : undefined;
      },
    }] : []),
    ...(takes('close_lineage') ? [{
      label: `$(trash) ${close}`, detail: t(FREEZE_ACTION_TEXT.close_lineage),
      request: async () => ((await vscode.window.showWarningMessage(t('End this work?'), { modal: true, detail: t(FREEZE_ACTION_TEXT.close_lineage) }, close)) === close ? { option: 'close_lineage' } : undefined),
    }] : []),
  ];
}

/** Whether this item is answered here. */
export function isFeedbackItem(item: InboxItem): boolean {
  return isFeedbackKind(item.kind) && !!item.id;
}

/**
 * Shows an escalation, a dispute or a guard's freeze and takes the answer.
 * @param item The item; isFeedbackItem must hold for it.
 * @param openPage Opens the item's page, when pages can be opened.
 * @returns True when something changed, so the list must be read again.
 */
export async function answerFeedback(item: InboxItem, openPage: () => Promise<void>): Promise<boolean> {
  const id = item.id ?? '';
  let rows: Row[];
  let placeHolder: string;
  if (item.kind === INBOX_KINDS.escalation) {
    if (!item.escalation) return false;
    // A question with background is read as a page first; the picker alone would cut it off.
    if (item.escalation.context || item.escalation.question.length > 120) await showPlainText(escalationText(item, item.escalation));
    rows = escalationRows(item.escalation);
    placeHolder = plainLine(item.escalation.question);
  } else if (item.kind === INBOX_KINDS.dispute) {
    if (!item.dispute) return false;
    rows = await disputeRows(item, item.dispute);
    placeHolder = t(WORDS.whole);
  } else {
    rows = freezeRows(item);
    placeHolder = inboxDetail(item);
  }
  const picked = await vscode.window.showQuickPick<Row>([
    ...rows,
    { label: `$(clock) ${t(WORDS.snooze)}`, other: 'snooze' },
    { label: `$(link-external) ${t(WORDS.page)}`, other: 'page' },
  ], { title: plainLine(inboxTitle(item), 120), placeHolder, ignoreFocusOut: true, matchOnDetail: true });
  if (!picked) return false;
  if (picked.other === 'page') {
    await openPage();
    return false;
  }
  if (picked.other === 'snooze') return (await answerProposal(id, 'snooze')).outcome !== 'cancelled';
  const request = await picked.request?.();
  if (!request) return false;
  try {
    await answerInboxItem(id, request);
    void vscode.window.showInformationMessage(`Armada: ${t('Your answer arrived.')}`);
  } catch (err) {
    await explainFailure(id, err);
  }
  return true;
}
