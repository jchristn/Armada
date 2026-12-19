/*
 * Changing the organization from the Organization view: hiring (with a template, and a preview of what the hire would
 * do before anything is created), moving an employee under another manager (the authority it would lose is shown
 * before it is confirmed), retuning (a new revision with a diff and a reason, optionally tried first), its trials, and
 * talking with any employee on the open workspace's vessel, or sending it a message with the code selected in the editor.
 * The pure parts are exported for tests.
 */

import * as vscode from 'vscode';
import * as api from 'armada-ai-client';
import { fetchAllPages } from 'armada-ai-client/paging';
import type { Duty, Employee, EmployeeTemplate, HirePreview, HireRequest, MovePreview, OrganizationRefusal, RetunePreview, RetuneRequest, RetuneTrial } from 'armada-ai-client/types/models';
import { isFinalTask, withoutOutsideMarks } from '@dashboard/lib/agentTasks';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { FormChangeHandler, FormSpec, showForm } from '../ops/formPanel';
import { employeeDescription, listEmployees } from './employeeSpec';
import { resolveEmployee } from './organizationTree';
import { fieldName, permission, stateWords, trialTitle } from './organizationSay';
import { CHANGE_TEXT, DUTY_TEXT, EMPLOYEE_TEXT, REQUEST_TEXT, SEND_TEXT } from './organizationText';

/** Shows a form and resolves with what its submit returned (showForm; tests pass their own). */
export type FormRunner = <T>(spec: FormSpec, onSubmit: (values: Record<string, string>) => Promise<{ error: string } | { result: T }>, onChange?: FormChangeHandler) => Promise<T | undefined>;

/** Host dependencies of the organization changes. */
export interface OrgChangeDeps {
  /** True when connected, after offering to connect. */
  requireConnected(): Promise<boolean>;
  /** Opens a conversation with an employee, on a vessel when one is given, and sends the message when there is one. */
  openConversation(request: { title: string; employeeId: string; vesselId?: string; message?: string }): Promise<void>;
  /** The vessel whose repository is open in the workspace. */
  workspaceVesselId(): Promise<string | undefined>;
  /** The organization changed (the view reloads). */
  onChanged(): void;
  /** The form runner; showForm when left out. */
  form?: FormRunner;
  /** Time between two looks at a task that was sent, in milliseconds; 2000 when left out. */
  pollMs?: number;
}

const DUTIES = Object.keys(DUTY_TEXT) as Duty[];
const EFFECT_TEXT: Record<string, string> = {
  Activates: CHANGE_TEXT.effectActivates,
  StartsTrial: CHANGE_TEXT.effectStartsTrial,
  StartsShadowRun: CHANGE_TEXT.effectStartsShadowRun,
  WritesProjectOverride: CHANGE_TEXT.effectWritesProjectOverride,
  BecomesRequest: CHANGE_TEXT.effectBecomesRequest,
  Refused: CHANGE_TEXT.effectRefused,
};
const OUTCOME_TEXT: Record<string, string> = { Hired: CHANGE_TEXT.outcomeHired, Requested: CHANGE_TEXT.outcomeRequested, Refused: CHANGE_TEXT.outcomeRefused };

const trimmed = (value: string | undefined): string | null => (value ?? '').trim() || null;

/**
 * Reads a comma- or space-separated list of duties, in any case.
 * @returns The duties, or null when the text is empty.
 * @throws Error naming a duty that is not in the catalog.
 */
export function parseDuties(text: string | undefined): Duty[] | null {
  const names = (text ?? '').split(/[\s,;]+/).filter(Boolean);
  if (!names.length) return null;
  return names.map((name) => {
    const duty = DUTIES.find((d) => d.toLowerCase() === name.toLowerCase());
    if (!duty) throw new Error(tf('Unknown duty "{{name}}". Use: {{duties}}.', { name, duties: DUTIES.join(', ') }));
    return duty;
  });
}

/** The hire a filled-in hire form asks for. */
export function hireBody(values: Record<string, string>): HireRequest {
  return {
    name: trimmed(values.name),
    title: trimmed(values.title),
    templateId: trimmed(values.templateId),
    duties: parseDuties(values.duties),
    parentEmployeeId: trimmed(values.parentEmployeeId),
    instructions: trimmed(values.instructions),
    reason: trimmed(values.reason),
  };
}

/** What a hire would do, as the form's live line says it. */
export function hirePreviewText(preview: HirePreview): string {
  const cut = preview.authority.filter((line) => line.cut).map((line) => tf(CHANGE_TEXT.authorityCut, { kind: permission(line.asked.kind), why: line.why ?? '' }));
  return [t(OUTCOME_TEXT[preview.outcome] ?? preview.outcome), preview.message ?? '', ...cut].filter(Boolean).join(' ');
}

/** Why an organization change was refused, in one sentence per refusal. */
export function refusalText(refusals: OrganizationRefusal[]): string {
  return refusals.map((r) => r.message).join(' ');
}

/** The confirmation of a move: who moves, from where to where, and the authority it would lose. */
export function moveConfirmation(preview: MovePreview): { message: string; detail: string } {
  const top = t(CHANGE_TEXT.treeTop);
  const lost = preview.authorityLost.map((a) => `- ${a.employeeName}: ${permission(a.kind)} (${a.reason})`);
  return {
    message: tf(CHANGE_TEXT.moveConfirm, { name: preview.employeeName, from: preview.fromManagerName ?? top, to: preview.toManagerName ?? top }),
    detail: [tf(CHANGE_TEXT.moving, { count: preview.moving }), lost.length ? `${t(CHANGE_TEXT.authorityLost)}\n${lost.join('\n')}` : t(CHANGE_TEXT.noAuthorityLost)].join('\n\n'),
  };
}

/**
 * The retune a filled-in retune form asks for. Duties are sent only when they differ from the current ones.
 * @throws Error naming a duty that is not in the catalog.
 */
export function retuneBody(values: Record<string, string>, currentDuties: Duty[]): RetuneRequest {
  const body: RetuneRequest = {};
  const duties = parseDuties(values.duties);
  if (duties && [...duties].sort().join(',') !== [...currentDuties].sort().join(',')) body.duties = duties;
  const instructions = trimmed(values.instructions);
  if (instructions) body.instructions = instructions;
  const additional = trimmed(values.additionalInstructions);
  if (additional) body.additionalInstructions = additional;
  const reason = trimmed(values.reason);
  if (reason) body.reason = reason;
  if (values.trial === 'Trial' || values.trial === 'Shadow') body.trial = { kind: values.trial };
  return body;
}

/** Whether a retune changes anything (a reason or a trial alone does not). */
export function retuneChanges(body: RetuneRequest): boolean {
  return !!(body.duties || body.instructions || body.additionalInstructions || body.promptTemplateName || body.routing || body.skillIds);
}

/** What a retune would do, as the form's live line says it. */
export function retunePreviewText(preview: RetunePreview): string {
  const fields = preview.changes.map((c) => fieldName(c.field)).join(', ');
  return [t(EFFECT_TEXT[preview.effect] ?? preview.effect), fields ? `${t(REQUEST_TEXT.changes)}: ${fields}.` : '', refusalText(preview.refusals)].filter(Boolean).join(' ');
}

function trialCounts(trial: RetuneTrial): string {
  if (!trial.candidateRuns && !trial.baselineRuns) return t(CHANGE_TEXT.trialNoRuns);
  return tf(CHANGE_TEXT.trialCounts, { candidatePassed: trial.candidatePassed, candidateRuns: trial.candidateRuns, baselinePassed: trial.baselinePassed, baselineRuns: trial.baselineRuns });
}

/** A trial as a page: what it tests, where it stands and why, without the server's bookkeeping. */
export function trialPage(trial: RetuneTrial): Record<string, unknown> {
  return {
    state: [stateWords(trial.state), trial.outcome && trial.outcome !== trial.state ? stateWords(trial.outcome) : ''].filter(Boolean).join(', '),
    missions: trialCounts(trial), summary: trial.summary, reason: trial.reason, started: trial.createdUtc, finished: trial.finishedUtc, id: trial.id,
  };
}

/** A trial in a pick list. */
export function trialItem(trial: RetuneTrial): { label: string; description: string; detail: string } {
  return {
    label: trialTitle(trial),
    description: new Date(trial.createdUtc).toLocaleString(),
    detail: [trialCounts(trial), trial.summary ?? ''].filter(Boolean).join(' \u00b7 '),
  };
}

function managerOptions(employees: Employee[], except?: string): Array<{ value: string; label: string }> {
  return [{ value: '', label: t(EMPLOYEE_TEXT.noManager) }, ...employees.filter((e) => e.id !== except).map((e) => ({ value: e.id, label: e.name }))];
}

async function hire(deps: OrgChangeDeps, managerId: string | undefined): Promise<void> {
  const [employees, templates] = await Promise.all([
    listEmployees(true),
    fetchAllPages((page) => api.enumerateEmployeeTemplates(page), { maxResults: 200 }).then((p) => p.objects).catch((): EmployeeTemplate[] => []),
  ]);
  const run = deps.form ?? showForm;
  let asked = '';
  const spec: FormSpec = {
    title: t(CHANGE_TEXT.hireTitle),
    intro: t(CHANGE_TEXT.hireIntro),
    submitLabel: t(CHANGE_TEXT.hireSubmit),
    liveLabel: t(CHANGE_TEXT.preview),
    fields: [
      { key: 'name', label: 'Name', type: 'text', required: true },
      { key: 'title', label: 'Title', type: 'text' },
      { key: 'templateId', label: CHANGE_TEXT.template, type: 'select', value: '', options: [{ value: '', label: t(CHANGE_TEXT.noTemplate) }, ...templates.map((tpl) => ({ value: tpl.id, label: tpl.title ? `${tpl.name} (${tpl.title})` : tpl.name }))], hint: CHANGE_TEXT.templateHint },
      { key: 'duties', label: CHANGE_TEXT.dutiesList, type: 'text', hint: CHANGE_TEXT.dutiesListHint },
      { key: 'parentEmployeeId', label: EMPLOYEE_TEXT.manager, type: 'select', value: managerId ?? '', options: managerOptions(employees), hint: EMPLOYEE_TEXT.managerHint },
      { key: 'instructions', label: CHANGE_TEXT.instructions, type: 'textarea', hint: CHANGE_TEXT.instructionsHint },
      { key: 'reason', label: EMPLOYEE_TEXT.reason, type: 'text', hint: EMPLOYEE_TEXT.reasonHint },
    ],
  };
  const result = await run(spec, async (values) => {
    try {
      const body = hireBody(values);
      if (!body.name) return { error: t(CHANGE_TEXT.nameRequired) };
      asked = body.name;
      return { result: await api.hireEmployee(body) };
    } catch (err) {
      return { error: describeError(err) };
    }
  }, async (values) => {
    const body = hireBody(values);
    return body.name ? hirePreviewText(await api.previewHire(body)) : undefined;
  });
  if (!result) return;
  const name = result.employee?.name ?? asked;
  void vscode.window.showInformationMessage(result.outcome === 'Requested' ? tf(CHANGE_TEXT.hireRequested, { name }) : tf(CHANGE_TEXT.hired, { name }));
  deps.onChanged();
}

async function move(deps: OrgChangeDeps, employeeId: string): Promise<void> {
  const employees = await listEmployees(true);
  const self = employees.find((e) => e.id === employeeId);
  const name = self?.name ?? employeeId;
  const picked = await vscode.window.showQuickPick([
    { label: t(EMPLOYEE_TEXT.noManager), description: '', id: '' },
    ...employees.filter((e) => e.id !== employeeId && e.id !== self?.parentEmployeeId).map((e) => ({ label: e.name, description: employeeDescription(e), id: e.id })),
  ], { title: tf(CHANGE_TEXT.moveTitle, { name }), matchOnDescription: true });
  if (!picked) return;
  const body = { managerId: picked.id || null };
  const preview = await api.previewMove(employeeId, body);
  if (preview.refusals.length) {
    void vscode.window.showWarningMessage(tf(CHANGE_TEXT.refused, { reasons: refusalText(preview.refusals) }));
    return;
  }
  const confirm = moveConfirmation(preview);
  const button = t(CHANGE_TEXT.moveButton);
  if ((await vscode.window.showWarningMessage(confirm.message, { modal: true, detail: confirm.detail }, button)) !== button) return;
  await api.moveEmployee(employeeId, body);
  void vscode.window.showInformationMessage(tf(CHANGE_TEXT.moved, { name, to: preview.toManagerName ?? t(CHANGE_TEXT.treeTop) }));
  deps.onChanged();
}

async function retune(deps: OrgChangeDeps, employeeId: string): Promise<void> {
  const employee = await api.getEmployee(employeeId);
  const current = (employee.duties ?? []) as Duty[];
  const run = deps.form ?? showForm;
  const spec: FormSpec = {
    title: tf(CHANGE_TEXT.retuneTitle, { name: employee.name }),
    intro: t(CHANGE_TEXT.retuneIntro),
    submitLabel: t(CHANGE_TEXT.retuneSubmit),
    liveLabel: t(CHANGE_TEXT.preview),
    fields: [
      { key: 'duties', label: CHANGE_TEXT.dutiesList, type: 'text', value: current.join(', '), hint: CHANGE_TEXT.dutiesListHint },
      { key: 'instructions', label: CHANGE_TEXT.instructions, type: 'textarea', hint: CHANGE_TEXT.newInstructionsHint },
      { key: 'additionalInstructions', label: CHANGE_TEXT.additionalInstructions, type: 'textarea', hint: CHANGE_TEXT.additionalInstructionsHint },
      {
        key: 'trial', label: CHANGE_TEXT.trial, type: 'select', value: '',
        options: [{ value: '', label: t(CHANGE_TEXT.trialNone) }, { value: 'Trial', label: t(CHANGE_TEXT.trialShare) }, { value: 'Shadow', label: t(CHANGE_TEXT.trialShadow) }],
      },
      { key: 'reason', label: EMPLOYEE_TEXT.reason, type: 'text', required: true, hint: EMPLOYEE_TEXT.reasonHint },
    ],
  };
  const result = await run(spec, async (values) => {
    try {
      const body = retuneBody(values, current);
      if (!retuneChanges(body)) return { error: t(CHANGE_TEXT.nothingChanges) };
      if (!body.reason) return { error: t(CHANGE_TEXT.reasonRequired) };
      return { result: await api.retuneEmployee(employeeId, body) };
    } catch (err) {
      return { error: describeError(err) };
    }
  }, async (values) => {
    const body = retuneBody(values, current);
    return retuneChanges(body) ? retunePreviewText(await api.previewRetune(employeeId, body)) : t(CHANGE_TEXT.nothingChanges);
  });
  if (!result) return;
  const name = employee.name;
  const message = result.proposalId ? tf(CHANGE_TEXT.retuneRequested, { name })
    : result.trial ? tf(CHANGE_TEXT.trialStarted, { name })
      : tf(CHANGE_TEXT.retuned, { name, number: result.revision?.number ?? '' });
  void vscode.window.showInformationMessage(message);
  deps.onChanged();
}

async function trials(employeeId: string): Promise<void> {
  const employee = await api.getEmployee(employeeId);
  const page = await api.enumerateTrials({ employeeId, maxResults: 50 });
  const list = page.objects ?? [];
  if (!list.length) {
    void vscode.window.showInformationMessage(tf(CHANGE_TEXT.noTrials, { name: employee.name }));
    return;
  }
  const picked = await vscode.window.showQuickPick(list.map((trial) => ({ ...trialItem(trial), trial })), { title: tf(CHANGE_TEXT.trials, { name: employee.name }), matchOnDetail: true });
  if (!picked) return;
  const trial = picked.trial;
  if (trial.state === 'Running') {
    const action = await vscode.window.showQuickPick([{ label: t(CHANGE_TEXT.stopTrial), stop: true }, { label: t(CHANGE_TEXT.showTrial), stop: false }], { title: picked.label });
    if (!action) return;
    if (action.stop) {
      const reason = await vscode.window.showInputBox({ title: t(CHANGE_TEXT.stopTrial), prompt: t(CHANGE_TEXT.stopTrialHint), ignoreFocusOut: true });
      if (reason === undefined) return;
      await api.stopTrial(trial.id, reason.trim() || null);
      void vscode.window.showInformationMessage(t(CHANGE_TEXT.trialStopped));
      return;
    }
  }
  await vscode.commands.executeCommand('armada.showResult', picked.label, trialPage(trial));
}

/** True for an employee whose work an agent outside Armada does: it takes tasks, and holds no conversation here. */
const isRemote = (employee: Pick<Employee, 'runtimeKind'>): boolean => employee.runtimeKind === 'Remote';

async function talk(deps: OrgChangeDeps, employeeId: string): Promise<void> {
  const employee = await api.getEmployee(employeeId);
  if (isRemote(employee)) return sendTask(deps, employee, undefined);
  const vesselId = await deps.workspaceVesselId();
  await deps.openConversation({ title: tf(CHANGE_TEXT.talkTitle, { name: employee.name }), employeeId, vesselId });
}

/** Asks what to send; undefined when the person left the box. */
async function askMessage(employee: Employee, prompt: string): Promise<string | undefined> {
  const text = await vscode.window.showInputBox({ title: tf(SEND_TEXT.title, { name: employee.name }), prompt, ignoreFocusOut: true, validateInput: (value) => (value.trim() ? undefined : t(SEND_TEXT.empty)) });
  return text?.trim() || undefined;
}

/** Sends a remote employee a task and opens the answer. Cancelling the progress stops the watching, not the task. */
async function sendTask(deps: OrgChangeDeps, employee: Employee, excerpt: EditorExcerpt | undefined): Promise<void> {
  const name = employee.name;
  const text = await askMessage(employee, excerpt ? tf(excerpt.text ? SEND_TEXT.promptOutsideSelection : SEND_TEXT.promptOutsideFile, { name, file: excerpt.file }) : tf(SEND_TEXT.promptOutside, { name }));
  if (!text) return;
  const sent = await api.createAgentTask({ employee: employee.id, text: messageWithExcerpt(text, excerpt), title: text.split('\n')[0].slice(0, 200) });
  const task = await vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title: tf(SEND_TEXT.waiting, { name }), cancellable: true }, async (_progress, token) => {
    let current = sent;
    while (!isFinalTask(current.state) && !token.isCancellationRequested) {
      await new Promise((resolve) => setTimeout(resolve, deps.pollMs ?? 2000));
      current = (await api.getAgentTask(sent.id)).task;
    }
    return current;
  });
  if (task.state === 'Completed') {
    await vscode.commands.executeCommand('armada.showResult', tf(SEND_TEXT.answer, { name }), { note: t(SEND_TEXT.outside), answer: withoutOutsideMarks(task.resultText ?? ''), question: text, id: task.id });
  } else if (isFinalTask(task.state)) {
    void vscode.window.showWarningMessage(`Armada: ${tf(SEND_TEXT.failed, { name, reason: task.errorText ?? task.state })}`);
  } else {
    void vscode.window.showInformationMessage(`Armada: ${tf(SEND_TEXT.goesOn, { name })}`);
  }
}

/** What goes with a message from the editor: the file, and the lines selected in it. */
export interface EditorExcerpt {
  file: string;
  language: string;
  /** The selected text; empty sends only the path. */
  text: string;
  /** First and last line of the selection, counted from 1. */
  first: number;
  last: number;
}

/** A message with its excerpt: the words, then the path and lines, then the code in a fence no line of it closes. */
export function messageWithExcerpt(message: string, excerpt: EditorExcerpt | undefined): string {
  if (!excerpt) return message;
  if (!excerpt.text.trim()) return `${message}\n\n\`${excerpt.file}\``;
  const longest = Math.max(2, ...(excerpt.text.match(/`+/g) ?? []).map((run) => run.length));
  const mark = '`'.repeat(longest + 1);
  return `${message}\n\n\`${excerpt.file}:${excerpt.first}${excerpt.last > excerpt.first ? `-${excerpt.last}` : ''}\`\n${mark}${excerpt.language}\n${excerpt.text.replace(/\s+$/, '')}\n${mark}`;
}

/** The selection of the active editor, or the file alone when the command came from the editor's menu. */
function editorExcerpt(fromEditor: boolean): EditorExcerpt | undefined {
  const editor = vscode.window.activeTextEditor;
  if (!editor || (editor.selection.isEmpty && !fromEditor)) return undefined;
  const { document, selection } = editor;
  // A selection that ends at the start of a line does not hold that line.
  const last = selection.end.character === 0 && selection.end.line > selection.start.line ? selection.end.line : selection.end.line + 1;
  return { file: vscode.workspace.asRelativePath(document.uri), language: document.languageId, text: selection.isEmpty ? '' : document.getText(selection), first: selection.start.line + 1, last };
}

/** Asks what to send, then sends it: in a new conversation on the open vessel, or as a task to an employee outside Armada. */
async function send(deps: OrgChangeDeps, arg: unknown): Promise<void> {
  const excerpt = editorExcerpt(arg instanceof vscode.Uri);
  const employeeId = await resolveEmployee(arg, (e) => e.status !== 'Retired');
  if (!employeeId) return;
  const employee = await api.getEmployee(employeeId);
  if (isRemote(employee)) return sendTask(deps, employee, excerpt);
  const text = await askMessage(employee, excerpt ? tf(excerpt.text ? SEND_TEXT.promptSelection : SEND_TEXT.promptFile, { file: excerpt.file }) : t(SEND_TEXT.prompt));
  if (!text) return;
  const vesselId = await deps.workspaceVesselId();
  const title = text.length > 60 ? `${text.slice(0, 59)}\u2026` : text;
  await deps.openConversation({ title, employeeId: employee.id, vesselId, message: messageWithExcerpt(text, excerpt) });
}

/** Leaves a message that an employee reads at its next run. One outside Armada has no run here, so it gets a task instead. */
async function leaveMessage(deps: OrgChangeDeps, employeeId: string): Promise<void> {
  const employee = await api.getEmployee(employeeId);
  if (isRemote(employee)) return sendTask(deps, employee, undefined);
  const body = await vscode.window.showInputBox({ title: tf('Leave a message for {{name}}', { name: employee.name }), prompt: t('It reads this at its next run. To get an answer while you wait, talk with it instead.'), ignoreFocusOut: true, validateInput: (value) => (value.trim() ? undefined : t(SEND_TEXT.empty)) });
  if (!body?.trim()) return;
  await api.sendMessage({ to: [employee.id], body: body.trim() });
  void vscode.window.showInformationMessage(`Armada: ${tf('{{name}} reads your message at its next run.', { name: employee.name })}`);
}

/** Registers the commands that change the organization: hire, move, retune, trials, talk, leave a message and send. */
export function registerOrgChanges(deps: OrgChangeDeps): vscode.Disposable[] {
  if (!deps) throw new Error('deps is required');
  const register = (command: string, fn: (arg: unknown) => Promise<unknown>): vscode.Disposable => vscode.commands.registerCommand(command, async (arg: unknown) => {
    try {
      if (!(await deps.requireConnected())) return;
      await fn(arg);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  });
  const onEmployee = (fn: (employeeId: string) => Promise<void>) => async (arg: unknown): Promise<void> => {
    const employeeId = await resolveEmployee(arg);
    if (employeeId) await fn(employeeId);
  };
  return [
    // From a row, the hire goes under that employee; from the title bar or the palette, the form asks.
    register('armada.employee.hire', async (arg) => hire(deps, arg === undefined ? undefined : await resolveEmployee(arg))),
    register('armada.employee.move', onEmployee((id) => move(deps, id))),
    register('armada.employee.retune', onEmployee((id) => retune(deps, id))),
    register('armada.employee.trials', onEmployee((id) => trials(id))),
    register('armada.employee.talk', async (arg) => {
      const employeeId = await resolveEmployee(arg, (e) => e.status !== 'Retired');
      if (employeeId) await talk(deps, employeeId);
    }),
    register('armada.employee.leaveMessage', async (arg) => {
      const employeeId = await resolveEmployee(arg, (e) => e.status === 'Active');
      if (employeeId) await leaveMessage(deps, employeeId);
    }),
    register('armada.employee.send', (arg) => send(deps, arg)),
  ];
}
