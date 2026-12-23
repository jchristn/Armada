/*
 * Answering what an employee asks for approval, from the chat and from the Needs You view: Approve, Deny with an
 * optional reason, Approve and allow from now on (shown first, then confirmed; the Admiral asks for the password
 * again through the elevation prompt), and Snooze. When the connection breaks before the Admiral confirms an answer,
 * the item is read again, so the person learns whether the answer arrived instead of guessing.
 */

import * as vscode from 'vscode';
import { answerInboxItem, ApiError, apiErrorCode, getInboxItem, NetworkError, snoozeInboxItem, TimeoutError } from 'armada-ai-client';
import { answeredDetail, answeredElsewhereText } from '@dashboard/lib/answeredElsewhere';
import { SNOOZE_CHOICES, scopeText } from '@dashboard/lib/approvals';
import type { InboxAnswerRequest, Proposal } from 'armada-ai-client/types/models';
import { describeError } from '../../transport/errors';
import { signedInUserId } from '../../transport/hostClient';
import { t, tf, TemplateParams } from '../../i18n';

/** An answer to a request. */
export type ProposalAnswer = 'approve' | 'deny' | 'allow' | 'snooze';

/** What became of an answer. */
export type AnswerOutcome = 'sent' | 'cancelled' | 'gone' | 'failed' | 'unknown';

/** The words the shared libraries take: a key with optional values. */
export function translate(key: string, params?: TemplateParams): string {
  return params ? tf(key, params) : t(key);
}

/** The code of an approval refused because the proposal asks for something else than when it was read. */
export const PROPOSAL_CHANGED = 'ProposalChanged';

/** Whether an error says the item no longer waits: someone answered it, or it expired. A changed proposal still waits. */
export function noLongerWaits(err: unknown): boolean {
  return err instanceof ApiError && (err.status === 404 || err.status === 409) && apiErrorCode(err) !== PROPOSAL_CHANGED;
}

/** Whether an error leaves open whether the Admiral received the answer. */
export function answerUnknown(err: unknown): boolean {
  return err instanceof NetworkError || err instanceof TimeoutError;
}

/**
 * Answers the request with this id (the proposal's id) after asking what the answer needs. `argumentsBasis` is the
 * proposal's argumentsBasis as it was shown: an approval of a proposal that asks for something else by now does not run.
 * @returns The proposal as the Admiral now has it when the answer was sent, else null, with what became of it.
 */
export async function answerProposal(itemId: string, answer: ProposalAnswer, argumentsBasis?: string | null): Promise<{ outcome: AnswerOutcome; proposal: Proposal | null }> {
  if (!itemId) return { outcome: 'cancelled', proposal: null };
  let request: InboxAnswerRequest;
  if (answer === 'snooze') return snooze(itemId);
  if (answer === 'deny') {
    const reason = await vscode.window.showInputBox({
      title: t('Deny this request?'),
      prompt: t('The employee reads this and can try another way.'),
      placeHolder: t('For example: use the test script instead.'),
      ignoreFocusOut: true,
    });
    if (reason === undefined) return { outcome: 'cancelled', proposal: null };
    request = { option: 'deny', reason: reason.trim() || null };
  } else if (answer === 'allow') {
    const confirmed = await confirmAllow(itemId);
    if (confirmed !== 'yes') return { outcome: confirmed === 'gone' ? 'gone' : 'cancelled', proposal: null };
    request = { option: 'approve_and_allow', confirm: true, ...(argumentsBasis ? { argumentsBasis } : {}) };
  } else {
    request = { option: 'approve', ...(argumentsBasis ? { argumentsBasis } : {}) };
  }
  try {
    const result = await answerInboxItem(itemId, request);
    if (result?.proposal?.status === 'Failed') void vscode.window.showWarningMessage(`Armada: ${[result.proposal.summaryText, result.proposal.errorText || t('The action failed.')].filter(Boolean).join(': ')}`);
    else void vscode.window.showInformationMessage(`Armada: ${request.option === 'deny' ? t('Denied. Nothing was run.') : t('Your answer arrived.')}`);
    return { outcome: 'sent', proposal: result?.proposal ?? null };
  } catch (err) {
    return { outcome: await explainFailure(itemId, err), proposal: null };
  }
}

/** Asks for one of the snooze lengths, then puts the item aside for this person. */
async function snooze(itemId: string): Promise<{ outcome: AnswerOutcome; proposal: Proposal | null }> {
  const picked = await vscode.window.showQuickPick(SNOOZE_CHOICES.map((choice) => ({ label: t(choice.label), minutes: choice.minutes })), { title: t('Put this aside') });
  if (!picked) return { outcome: 'cancelled', proposal: null };
  try {
    const result = await snoozeInboxItem(itemId, picked.minutes);
    void vscode.window.showInformationMessage(`Armada: ${tf('Put aside until {{time}}.', { time: new Date(result.untilUtc).toLocaleString() })}`);
    return { outcome: 'sent', proposal: null };
  } catch (err) {
    return { outcome: await explainFailure(itemId, err), proposal: null };
  }
}

/** Shows what approving and allowing would let the employee do from now on, and asks to confirm it. */
async function confirmAllow(itemId: string): Promise<'yes' | 'no' | 'gone'> {
  let allow;
  let peer: string | null | undefined;
  try {
    const detail = await getInboxItem(itemId);
    peer = detail?.waitingPeerName;
    allow = detail?.options.some((option) => option.name === 'approve_and_allow') ? detail.proposal?.standingAllow ?? null : null;
  } catch (err) {
    if (noLongerWaits(err)) {
      void vscode.window.showInformationMessage(`Armada: ${t('This no longer waits for an answer.')}`);
      return 'gone';
    }
    void vscode.window.showErrorMessage(`Armada: ${t('This request could not be read.')} ${describeError(err)}`);
    return 'no';
  }
  if (!allow) {
    void vscode.window.showInformationMessage(`Armada: ${t('Not available')}`);
    return 'no';
  }
  const lines = [
    t('It does this now, and does not ask you again for what is listed here.'),
    `${allow.kindText}: ${scopeText(translate, allow.scopes)}`,
    tf('Requests like this so far: {{approved}} approved, {{denied}} denied.', { approved: allow.approvedBefore, denied: allow.deniedBefore }),
    tf('You can take this back at any time on the page of {{name}}, under Permissions.', { name: allow.employeeName }),
  ];
  if (peer) lines.push(tf('What you allow here, {{name}} can have it do from now on too, and nobody is asked.', { name: peer }));
  const yes = t('Approve and allow');
  const choice = await vscode.window.showWarningMessage(t('Approve and allow from now on'), { modal: true, detail: lines.join('\n\n') }, yes);
  return choice === yes ? 'yes' : 'no';
}

/** Who answered first, what and when, or null when the Admiral does not say. */
function answeredFirst(err: unknown): string | null {
  const given = answeredDetail(err);
  if (given?.code === 'Stale') return answeredElsewhereText(translate, given, null);
  return given ? `${answeredElsewhereText(translate, given, signedInUserId())} (${new Date(given.answeredUtc!).toLocaleString()})` : null;
}

/** Says what an answer that failed means, reading the item again when the connection broke before a reply. */
export async function explainFailure(itemId: string, err: unknown): Promise<AnswerOutcome> {
  if (apiErrorCode(err) === PROPOSAL_CHANGED) {
    void vscode.window.showWarningMessage(`Armada: ${t('This request changed after you read it, so nothing ran. Open it again to read what it asks now.')}`);
    return 'failed';
  }
  if (noLongerWaits(err)) {
    void vscode.window.showInformationMessage(`Armada: ${answeredFirst(err) ?? t('This no longer waits for an answer.')}`);
    return 'gone';
  }
  if (!answerUnknown(err)) {
    void vscode.window.showErrorMessage(`Armada: ${t('The answer was not saved. Try again.')} ${describeError(err)}`);
    return 'failed';
  }
  try {
    await getInboxItem(itemId);
    void vscode.window.showWarningMessage(`Armada: ${t('Your answer did not arrive. Nothing was decided.')}`);
    return 'failed';
  } catch (again) {
    if (noLongerWaits(again)) {
      void vscode.window.showInformationMessage(`Armada: ${t('Your answer arrived.')}`);
      return 'sent';
    }
    void vscode.window.showWarningMessage(`Armada: ${t('Not confirmed yet')}. ${t('The connection broke before Armada confirmed whether your answer arrived. Look at Needs You once it is back.')}`);
    return 'unknown';
  }
}
