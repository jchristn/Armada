/*
 * One-time wakes: an employee wakes once, at a time a person or the employee itself chose, to look at something again. Here a
 * person sees what wakes an employee next, sets such a wake, finds the ones that wait, and cancels one.
 */

import * as vscode from 'vscode';
import { cancelWake, enumerateWakes, getNextWake, getWake, scheduleWake } from 'armada-ai-client';
import type { NextWake, Wake } from 'armada-ai-client/types/models';
import { wakeWord } from '@dashboard/lib/executiveRecords';
import { idleOrdersText, intervalText, isListeningWake, nextWakeText, ONE_TIME_DELAYS, oneTimeWakeBody, oneTimeWakeError, oneTimeWakeForm, oneTimeWakeNote, WAKE_SOURCE_TEXT } from '@dashboard/lib/standingOrders';
import { t, tf } from '../../i18n';
import { describeError } from '../../transport/errors';
import { listEmployees } from '../organization/employeeSpec';
import { moment, say } from './executivePages';
import { relative } from './recordTree';

/** Waiting wakes offered at once. */
const WAITING_SHOWN = 100;

/** When an employee wakes next and why, with what could wake it but does not yet. */
export function wakesNext(next: NextWake): string {
  return [nextWakeText(say, next, relative), idleOrdersText(say, next)].filter(Boolean).join(' ');
}

/** What the commands need from the rest of the extension. */
export interface OneTimeWakeHooks {
  requireConnected: () => Promise<boolean>;
  openWake: (id: string) => Promise<void>;
  /** A wake was set or cancelled: its page is out of date. */
  onChanged: (wakeId: string) => void;
}

interface Target {
  id: string;
  name: string;
}

/** The employee a command was given: its id, a row of the Organization view, or the one the person picks. */
async function resolveEmployee(arg: unknown, title: string): Promise<Target | undefined> {
  const given = typeof arg === 'string' ? arg : (arg as { node?: { employee?: Target } } | undefined)?.node?.employee?.id;
  const employees = (await listEmployees(true)).filter((employee) => employee.runtimeKind !== 'Remote');
  if (given) return employees.find((employee) => employee.id === given) ?? { id: given, name: given };
  return (await vscode.window.showQuickPick(employees.map((employee) => ({ label: employee.name, description: employee.title ?? '', employee })), { title, matchOnDescription: true }))?.employee;
}

/** A local time such as 2027-01-04 09:00, as the shared form reads it. */
const typedTime = (text: string): string => text.trim().replace(/^(\d{4}-\d{2}-\d{2}) +(\d{1,2}:\d{2})$/, (_, day: string, time: string) => `${day}T${time.padStart(5, '0')}`);

async function schedule(arg: unknown, hooks: OneTimeWakeHooks): Promise<void> {
  const employee = await resolveEmployee(arg, t('Wake which employee once?'));
  if (!employee) return;
  const title = tf('Wake {{name}} once', { name: employee.name });
  const note = await vscode.window.showInputBox({ title, prompt: t('What it should look at or do'), ignoreFocusOut: true, validateInput: (text) => { const wrong = oneTimeWakeError({ ...oneTimeWakeForm(), note: text }); return wrong ? t(wrong) : undefined; } });
  if (!note?.trim()) return;
  const when = await vscode.window.showQuickPick([
    ...ONE_TIME_DELAYS.map((minutes) => ({ label: tf('In {{time}}', { time: intervalText(say, minutes) }), after: String(minutes) })),
    { label: t('At a time I choose'), after: 'at' },
  ], { title, placeHolder: t('When'), ignoreFocusOut: true });
  if (!when) return;
  const form = { note, after: when.after, at: '' };
  if (when.after === 'at') {
    const at = await vscode.window.showInputBox({ title, prompt: t('Time'), placeHolder: '2027-01-04 09:00', ignoreFocusOut: true, validateInput: (text) => { const wrong = oneTimeWakeError({ ...form, at: typedTime(text) }); return wrong ? t(wrong) : undefined; } });
    if (!at) return;
    form.at = typedTime(at);
  }
  const wake = await scheduleWake(oneTimeWakeBody(form, employee.id));
  hooks.onChanged(wake.id);
  const open = t('Open|verb');
  if ((await vscode.window.showInformationMessage(`Armada: ${tf('It wakes {{when}}.', { when: moment(wake.dueUtc) })}`, open)) === open) await hooks.openWake(wake.id);
}

async function waiting(hooks: OneTimeWakeHooks): Promise<void> {
  const wakes = (await enumerateWakes({ status: 'Waiting', source: 'Once', maxResults: WAITING_SHOWN })).objects ?? [];
  if (!wakes.length) {
    void vscode.window.showInformationMessage(`Armada: ${t('No one-time wake waits. Set one, or ask an employee to look at something later.')}`);
    return;
  }
  const names = new Map((await listEmployees().catch(() => [])).map((employee) => [employee.id, employee.name]));
  const picked = await vscode.window.showQuickPick(wakes.map((wake) => ({ label: names.get(wake.employeeId) ?? wake.employeeId, description: relative(wake.dueUtc), detail: oneTimeWakeNote(say, wake), id: wake.id })), { title: t('One-time wakes'), matchOnDetail: true });
  if (picked) await hooks.openWake(picked.id);
}

async function cancel(arg: unknown, hooks: OneTimeWakeHooks): Promise<void> {
  const id = typeof arg === 'string' ? arg : (arg as { wake?: Wake } | undefined)?.wake?.id;
  if (!id) return;
  const wake = await getWake(id);
  const go = t('Cancel the wake');
  if ((await vscode.window.showWarningMessage(t('Cancel this wake?'), { modal: true, detail: [oneTimeWakeNote(say, wake), t('The employee does not wake for it. You can set a new one at any time.')].filter(Boolean).join('\n\n') }, go)) !== go) return;
  await cancelWake(id);
  void vscode.window.showInformationMessage(`Armada: ${t('The wake is cancelled.')}`);
  hooks.onChanged(id);
}

/** The latest wakes for what was written in the channels an employee listens to; the one that is picked opens. */
async function heard(employee: Target, hooks: OneTimeWakeHooks): Promise<void> {
  const title = t(WAKE_SOURCE_TEXT.Chat);
  const wakes = ((await enumerateWakes({ employeeId: employee.id, source: 'Chat', maxResults: WAITING_SHOWN })).objects ?? []).filter(isListeningWake);
  if (!wakes.length) {
    void vscode.window.showInformationMessage(`${employee.name}: ${t('No wake yet')}`);
    return;
  }
  const picked = await vscode.window.showQuickPick(wakes.map((wake) => ({ label: relative(wake.startedUtc ?? wake.dueUtc), description: t(wakeWord(wake).text), detail: wake.condition ?? wake.summary ?? '', id: wake.id })), { title: `${employee.name}: ${title}`, matchOnDetail: true });
  if (picked) await hooks.openWake(picked.id);
}

async function next(arg: unknown, hooks: OneTimeWakeHooks): Promise<void> {
  const employee = await resolveEmployee(arg, t('When it wakes'));
  if (!employee) return;
  const once = t('Wake it once');
  const found = await getNextWake(employee.id);
  const written = t(WAKE_SOURCE_TEXT.Chat);
  const chosen = await vscode.window.showInformationMessage(`${employee.name}: ${wakesNext(found)}`, ...(found.channels > 0 ? [once, written] : [once]));
  if (chosen === written) await heard(employee, hooks);
  if (chosen === once) await vscode.commands.executeCommand('armada.wake.schedule', employee.id);
}

/** Registers the commands of one-time wakes. */
export function registerOneTimeWakes(hooks: OneTimeWakeHooks): vscode.Disposable[] {
  const register = (command: string, fn: (arg: unknown) => Promise<unknown>): vscode.Disposable => vscode.commands.registerCommand(command, async (arg: unknown) => {
    try {
      if (await hooks.requireConnected()) await fn(arg);
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${describeError(err)}`);
    }
  });
  return [
    register('armada.wake.schedule', (arg) => schedule(arg, hooks)),
    register('armada.wake.waiting', () => waiting(hooks)),
    register('armada.wake.cancel', (arg) => cancel(arg, hooks)),
    register('armada.wake.next', (arg) => next(arg, hooks)),
  ];
}
