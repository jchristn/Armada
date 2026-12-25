/*
 * Hire and retune requests in Needs You. An employee that hires or retunes past what it may do alone files a request,
 * which arrives as a proposal item. Opening one shows the proposed definition (a hire) or the diff (a retune) with the
 * employee's reason, then asks for the decision: Approve, Approve and allow from now on, Edit Then Approve (a hire),
 * Deny with a reason the employee reads, or open the conversation it came from. The pure parts are exported for tests.
 */

import * as vscode from 'vscode';
import * as api from 'armada-ai-client';
import type { HireRequest, HireRequestRecord, InboxItem, Proposal, RetunePreview, RetuneRequest } from 'armada-ai-client/types/models';
import { t, tf } from '../../i18n';
import { describeError, serverMessage } from '../../transport/errors';
import { answerProposal, noLongerWaits, PROPOSAL_CHANGED } from '../ask/proposalAnswers';
import { showForm } from '../ops/formPanel';
import { listEmployees } from './employeeSpec';
import { FormRunner, hireBody } from './orgChanges';
import { changesMarkdown, showMarkdown } from './organizationSay';
import { CHANGE_TEXT, dutyLine, EMPLOYEE_TEXT, REQUEST_TEXT } from './organizationText';

/** The tools whose proposals are hire and retune requests. */
export const HIRE_TOOL = 'hire_employee';
export const RETUNE_TOOL = 'retune_employee';

/** A request about the organization. */
export type OrgRequestKind = 'hire' | 'retune';

/**
 * Whether a Needs You item may be a hire or retune request: a proposal that lacks Hire or Retune authority and can be
 * approved (a request for the authority itself cannot). The proposal's tool, read when it is opened, decides.
 */
export function requestKind(item: Pick<InboxItem, 'kind' | 'id' | 'missingKind' | 'options'>): OrgRequestKind | undefined {
  if (item.kind !== 'proposal' || !item.id) return undefined;
  if (item.options && !item.options.includes('approve')) return undefined;
  return item.missingKind === 'Hire' ? 'hire' : item.missingKind === 'Retune' ? 'retune' : undefined;
}

/** The employee and the retune a retune request's arguments ask for, or undefined when they cannot be read. */
export function retuneArguments(text: string | null | undefined): { employeeId: string; request: RetuneRequest } | undefined {
  if (!text) return undefined;
  let raw: unknown;
  try {
    raw = JSON.parse(text);
  } catch {
    return undefined;
  }
  if (!raw || typeof raw !== 'object') return undefined;
  // The employee sent the tool's arguments; match their names in any case, as the server does.
  const args: Record<string, unknown> = {};
  for (const [key, value] of Object.entries(raw as Record<string, unknown>)) args[key.charAt(0).toLowerCase() + key.slice(1)] = value;
  const employeeId = typeof args.employeeId === 'string' ? args.employeeId : '';
  if (!employeeId) return undefined;
  const request: RetuneRequest = {};
  for (const key of ['promptTemplateName', 'instructions', 'additionalInstructions', 'duties', 'routing', 'skillIds', 'vesselId', 'fleetId', 'reason', 'evidence', 'trial'] as const) {
    if (args[key] !== undefined && args[key] !== null) (request as Record<string, unknown>)[key] = args[key];
  }
  return { employeeId, request };
}

const section = (heading: string, body: string | null | undefined): string => (body && body.trim() ? `### ${heading}\n\n${body.trim()}` : '');

/** A hire request as a document: who asks, why, and the definition it proposes. */
export function hireRequestMarkdown(record: HireRequestRecord, managerName?: string, templateName?: string): string {
  const hire = record.hire ?? {};
  // The server's summary names the manager by id.
  const summary = managerName && hire.parentEmployeeId ? record.summary.replaceAll(hire.parentEmployeeId, managerName) : record.summary;
  const fields = [
    [t(REQUEST_TEXT.name), hire.name ?? ''],
    [t(REQUEST_TEXT.title), hire.title ?? ''],
    // A hire without a manager reports to the employee that asked for it (HiringService), never to a person.
    [t(REQUEST_TEXT.manager), managerName ?? hire.parentEmployeeId ?? record.employeeName ?? t(REQUEST_TEXT.hirer)],
    [t(CHANGE_TEXT.template), templateName ?? hire.templateId ?? ''],
  ].filter(([, value]) => value).map(([label, value]) => `- **${label}**: ${value}`);
  return [
    `# ${t(REQUEST_TEXT.hireRequest)}: ${summary}`,
    record.employeeName ? tf(REQUEST_TEXT.askedBy, { name: record.employeeName }) : '',
    section(t(REQUEST_TEXT.why), record.reasonText ?? hire.reason),
    `### ${t(REQUEST_TEXT.proposed)}\n\n${fields.join('\n')}`,
    hire.duties?.length ? `**${t(CHANGE_TEXT.dutiesList)}**\n\n${hire.duties.map((d) => `- ${dutyLine(d)}`).join('\n')}` : '',
    section(t(CHANGE_TEXT.instructions), hire.instructions),
  ].filter(Boolean).join('\n\n') + '\n';
}

/** A retune request as a document: who asks, why, the effect, and the diff of each changed field. */
export function retuneRequestMarkdown(proposal: Proposal, employeeName: string, preview: RetunePreview | undefined, previewError?: string): string {
  return [
    `# ${t(REQUEST_TEXT.retuneRequest)}: ${employeeName}`,
    proposal.summaryText ?? '',
    section(t(REQUEST_TEXT.why), proposal.reasonText),
    preview ? `### ${t(REQUEST_TEXT.changes)}\n\n${preview.explanation ? `${preview.explanation}\n\n` : ''}${changesMarkdown(preview.changes)}` : '',
    previewError ? tf(REQUEST_TEXT.previewUnavailable, { error: previewError }) : '',
  ].filter(Boolean).join('\n\n') + '\n';
}

/** The hire an edited hire request asks for: the edits over the hire that was asked. */
export function editedHire(asked: HireRequest, values: Record<string, string>): HireRequest {
  const edited = hireBody(values);
  return { ...asked, ...edited, templateId: asked.templateId ?? null, duties: edited.duties ?? asked.duties ?? null };
}

type Choice = 'approve' | 'allow' | 'edit' | 'deny' | 'conversation';

async function decide(kind: OrgRequestKind, proposal: Proposal, why?: string | null, allow = false): Promise<Choice | undefined> {
  const items: Array<{ label: string; detail?: string; choice: Choice }> = [
    { label: `$(check) ${t(REQUEST_TEXT.approve)}`, detail: t(REQUEST_TEXT.approveHint), choice: 'approve' },
    // The same answer as on the dashboard and in the TUI: it grants what the request lacked, after its own confirmation.
    ...(allow ? [{ label: `$(check-all) ${t(REQUEST_TEXT.allow)}`, detail: t(REQUEST_TEXT.allowHint), choice: 'allow' as const }] : []),
    ...(kind === 'hire' ? [{ label: `$(edit) ${t(REQUEST_TEXT.edit)}`, detail: t(REQUEST_TEXT.editHint), choice: 'edit' as const }] : []),
    { label: `$(close) ${t(REQUEST_TEXT.deny)}`, detail: t(REQUEST_TEXT.denyHint), choice: 'deny' },
    ...(proposal.conversationId ? [{ label: `$(comment-discussion) ${t(REQUEST_TEXT.openConversation)}`, choice: 'conversation' as const }] : []),
  ];
  return (await vscode.window.showQuickPick(items, {
    title: t(REQUEST_TEXT.decide),
    // The list covers the top of the request behind it, which is where the reason is.
    placeHolder: (why || proposal.reasonText)?.replace(/\s+/g, ' ').trim() || proposal.summaryText || undefined,
    ignoreFocusOut: true,
  }))?.choice;
}

async function editHire(record: HireRequestRecord, run: FormRunner): Promise<HireRequest | undefined> {
  const hire = record.hire ?? {};
  const employees = await listEmployees(true);
  return run<HireRequest>({
    title: t(REQUEST_TEXT.editTitle),
    intro: record.summary,
    submitLabel: t(REQUEST_TEXT.editSubmit),
    fields: [
      { key: 'name', label: 'Name', type: 'text', required: true, value: hire.name ?? '' },
      { key: 'title', label: 'Title', type: 'text', value: hire.title ?? '' },
      { key: 'duties', label: CHANGE_TEXT.dutiesList, type: 'text', value: (hire.duties ?? []).join(', '), hint: CHANGE_TEXT.dutiesListHint },
      { key: 'parentEmployeeId', label: EMPLOYEE_TEXT.manager, type: 'select', value: hire.parentEmployeeId ?? '', options: [{ value: '', label: t(REQUEST_TEXT.hirer) }, ...employees.map((e) => ({ value: e.id, label: e.name }))] },
      { key: 'instructions', label: CHANGE_TEXT.instructions, type: 'textarea', value: hire.instructions ?? '', hint: CHANGE_TEXT.instructionsHint },
      { key: 'reason', label: EMPLOYEE_TEXT.reason, type: 'text', value: hire.reason ?? '' },
    ],
  }, async (values) => {
    try {
      const edited = editedHire(hire, values);
      return edited.name ? { result: edited } : { error: t(CHANGE_TEXT.nameRequired) };
    } catch (err) {
      return { error: describeError(err) };
    }
  });
}

/** 'changed' when the request changed after it was read, so nothing ran and it is to be shown again. */
async function decideHire(record: HireRequestRecord, choice: Choice, run: FormRunner): Promise<'done' | 'changed'> {
  try {
    if (choice === 'deny') {
      const reason = await vscode.window.showInputBox({ title: t('Deny this request?'), prompt: t('The employee reads this and can try another way.'), ignoreFocusOut: true });
      if (reason === undefined) return 'done';
      await api.denyHireRequest(record.id, reason.trim() || null);
      void vscode.window.showInformationMessage(t(REQUEST_TEXT.denied));
      return 'done';
    }
    const edited = choice === 'edit' ? await editHire(record, run) : undefined;
    if (choice === 'edit' && !edited) return 'done';
    const decided = await api.approveHireRequest(record.id, { ...(edited ? { hire: edited } : {}), argumentsBasis: record.argumentsBasis ?? null });
    // The result of a tool is often the created record as JSON, which says nothing to a person.
    const said = decided.resultText?.trim();
    void vscode.window.showInformationMessage(tf(REQUEST_TEXT.approved, { result: said && !/^[[{]/.test(said) ? said : decided.summary || record.summary }));
  } catch (err) {
    // The Admiral says what changed and that nothing ran; the request is then shown as it reads now.
    if (api.apiErrorCode(err) === PROPOSAL_CHANGED) {
      void vscode.window.showWarningMessage(`Armada: ${serverMessage(err) ?? t('This request changed after you read it, so nothing ran. Open it again to read what it asks now.')}`);
      return 'changed';
    }
    if (noLongerWaits(err)) void vscode.window.showInformationMessage(`Armada: ${t('This no longer waits for an answer.')}`);
    else void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
  }
  return 'done';
}

/**
 * Opens a hire or retune request from Needs You: shows it, then asks for the decision and sends it.
 * @returns false when the item is not such a request after all (the caller opens it the usual way).
 */
export async function reviewRequest(item: InboxItem, run: FormRunner = showForm, again = true): Promise<boolean> {
  if (!item.id) return false;
  let detail;
  try {
    detail = await api.getInboxItem(item.id);
  } catch (err) {
    if (noLongerWaits(err)) {
      void vscode.window.showInformationMessage(`Armada: ${t('This no longer waits for an answer.')}`);
      return true;
    }
    throw err;
  }
  const proposal = detail?.proposal;
  if (!proposal || (proposal.toolName !== HIRE_TOOL && proposal.toolName !== RETUNE_TOOL)) return false;
  const allow = !!detail?.options?.some((option) => option.name === 'approve_and_allow');
  if (proposal.toolName === HIRE_TOOL) {
    const record = await api.getHireRequest(proposal.id);
    let managerName: string | undefined;
    if (record.hire?.parentEmployeeId) managerName = await api.getEmployee(record.hire.parentEmployeeId).then((e) => e.name).catch(() => undefined);
    const templateName = record.hire?.templateId ? await api.getEmployeeTemplate(record.hire.templateId).then((tpl) => tpl.title || tpl.name).catch(() => undefined) : undefined;
    await showMarkdown(hireRequestMarkdown(record, managerName, templateName));
    const choice = await decide('hire', proposal, record.reasonText ?? record.hire?.reason, allow);
    if (choice === 'conversation') await vscode.commands.executeCommand('armada.conversations.open', proposal.conversationId);
    else if (choice === 'allow') await answerProposal(item.id, 'allow', record.argumentsBasis ?? proposal.argumentsBasis);
    else if (choice && (await decideHire(record, choice, run)) === 'changed' && again) return reviewRequest(item, run, false);
    return true;
  }
  const args = retuneArguments(proposal.argumentsText);
  let preview: RetunePreview | undefined;
  let previewError: string | undefined;
  let employeeName = args?.employeeId ?? '';
  if (args) {
    try {
      preview = await api.previewRetune(args.employeeId, args.request);
      employeeName = preview.employeeName;
    } catch (err) {
      previewError = describeError(err);
    }
  } else {
    previewError = t(REQUEST_TEXT.unreadable);
  }
  await showMarkdown(retuneRequestMarkdown(proposal, employeeName, preview, previewError));
  const choice = await decide('retune', proposal, undefined, allow);
  if (choice === 'conversation') await vscode.commands.executeCommand('armada.conversations.open', proposal.conversationId);
  else if (choice === 'approve' || choice === 'deny' || choice === 'allow') await answerProposal(item.id, choice, proposal.argumentsBasis);
  return true;
}
