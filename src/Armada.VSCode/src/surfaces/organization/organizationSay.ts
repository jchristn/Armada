/*
 * The organization in words a person reads: permissions, states and fields by name instead of the server's identifiers,
 * what a retirement does, who changed a definition and why, and a definition change as the lines that differ.
 * Pure but for readPeople and showMarkdown.
 */

import * as vscode from 'vscode';
import * as api from 'armada-ai-client';
import { fetchAllPages } from 'armada-ai-client/paging';
import type { DefinitionChange, EmployeeRevision, RetirePreview, RetuneTrial } from 'armada-ai-client/types/models';
import { permissionName } from '@dashboard/lib/approvals';
import { t, tf } from '../../i18n';
import { SAY_TEXT } from './organizationText';

/** A permission's name ("Merge finished work"), or the server's word for one this build does not know. */
export function permission(kind: string | null | undefined): string {
  return permissionName(t, kind);
}

/** A state as words: the catalog's translation, or the name split into words ("InProgress" reads "In progress"). */
export function stateWords(name: string | null | undefined): string {
  if (!name) return '';
  const translated = t(name);
  return translated === name ? name.replace(/([a-z])([A-Z])/g, (_, a: string, b: string) => `${a} ${b.toLowerCase()}`) : translated;
}

/** What a field of an employee's definition is called. */
const FIELD_TEXT: Record<string, string> = {
  PromptTemplateContent: SAY_TEXT.instructions,
  PromptTemplateName: SAY_TEXT.promptTemplate,
  DefaultCaptainId: SAY_TEXT.defaultCaptain,
  CaptainPriorities: SAY_TEXT.captainPriorities,
  Ladder: SAY_TEXT.ladder,
  SelectionStrategy: SAY_TEXT.strategy,
  PriorityAvailability: SAY_TEXT.availability,
  PriorityExhaustion: SAY_TEXT.exhaustion,
  StageBudgetMinutes: SAY_TEXT.stageBudget,
  OverrunAction: SAY_TEXT.overrun,
};

/** The field of a definition change in words. */
export function fieldName(field: string): string {
  return FIELD_TEXT[field] ? t(FIELD_TEXT[field]) : stateWords(field);
}

const linesOf = (text: string | null | undefined): string[] => (text ? text.replace(/\r\n/g, '\n').split('\n') : []);

/**
 * The lines that differ between two texts as diff lines, with one unchanged line before and after them, so a small
 * change in long instructions stays short.
 */
export function diffLines(before: string | null | undefined, after: string | null | undefined): string[] {
  const old = linesOf(before);
  const next = linesOf(after);
  let start = 0;
  while (start < old.length && start < next.length && old[start] === next[start]) start += 1;
  if (start === old.length && start === next.length) return [];
  let end = 0;
  while (end < old.length - start && end < next.length - start && old[old.length - 1 - end] === next[next.length - 1 - end]) end += 1;
  return [
    ...old.slice(Math.max(0, start - 1), start).map((line) => `  ${line}`),
    ...old.slice(start, old.length - end).map((line) => `- ${line}`),
    ...next.slice(start, next.length - end).map((line) => `+ ${line}`),
    ...old.slice(old.length - end, old.length - end + 1).map((line) => `  ${line}`),
  ];
}

/** A fence longer than any run of backticks in the text, so instructions that hold a code block stay inside it. */
function fence(lines: string[]): string {
  const longest = Math.max(2, ...lines.flatMap((line) => (line.match(/`+/g) ?? []).map((run) => run.length)));
  return '`'.repeat(longest + 1);
}

/** Definition changes as a markdown diff: each field's name, then its old lines with "-" and its new lines with "+". */
export function changesMarkdown(changes: DefinitionChange[]): string {
  return changes.map((change) => {
    const lines = diffLines(change.before, change.after);
    const mark = fence(lines);
    return [`#### ${fieldName(change.field)}`, `${mark}diff`, ...lines, mark].join('\n');
  }).join('\n\n');
}

/** The confirmation of a retirement: what stops with the employee and who takes its direct reports. */
export function retireConfirmation(preview: RetirePreview): { message: string; detail: string } {
  const name = preview.employeeName;
  const list = (heading: string, rows: string[]): string => [heading, ...rows.map((row) => `- ${row}`)].join('\n');
  return {
    message: tf(SAY_TEXT.retireQuestion, { name }),
    detail: [
      tf(SAY_TEXT.retireEffect, { name }),
      preview.openWork.length ? list(t(SAY_TEXT.openWork), preview.openWork.map((work) => `${t(work.kind)}: ${work.title || work.id} (${stateWords(work.status)})`)) : '',
      preview.directReports.length
        ? list(tf(SAY_TEXT.reportsMove, { successor: preview.successorName ?? preview.successorId ?? t(SAY_TEXT.treeTop) }), preview.directReports.map((report) => [report.name, report.title].filter(Boolean).join(', ')))
        : t(SAY_TEXT.noReports),
      preview.authority.length ? list(t(SAY_TEXT.permissionsStop), preview.authority.map((item) => (item.employeeId === preview.employeeId ? permission(item.kind) : `${item.employeeName}: ${permission(item.kind)}`))) : '',
      preview.standingOrders.length ? tf(SAY_TEXT.standingOrders, { count: preview.standingOrders.length }) : '',
      preview.secretGrants.length ? tf(SAY_TEXT.secretGrants, { count: preview.secretGrants.length }) : '',
    ].filter(Boolean).join('\n\n'),
  };
}

/** Opens text as a Markdown document in the active column. */
export async function showMarkdown(content: string): Promise<void> {
  const document = await vscode.workspace.openTextDocument({ language: 'markdown', content });
  await vscode.window.showTextDocument(document, { preview: true, viewColumn: vscode.ViewColumn.Active });
}

/** Names by id of the people and employees that may have changed a definition. */
export type Names = ReadonlyMap<string, string>;

/** The people of the tenant by id; empty when the caller may not read them. */
export async function readPeople(): Promise<Map<string, string>> {
  try {
    const users = await fetchAllPages((page) => api.listUsers(page), { maxResults: 500 });
    return new Map(users.objects.map((user) => [user.id, [user.firstName, user.lastName].filter(Boolean).join(' ') || user.email]));
  } catch {
    return new Map();
  }
}

/** Who made a revision: a person, an employee a person asked, an employee on its own, or Armada. */
export function changedBy(revision: Pick<EmployeeRevision, 'origin' | 'authorEmployeeId' | 'authorUserId' | 'directedByUserId'>, names: Names): string {
  const person = (id: string): string => names.get(id) ?? t(SAY_TEXT.aPerson);
  if (revision.authorEmployeeId) {
    const name = names.get(revision.authorEmployeeId) ?? revision.authorEmployeeId;
    if (revision.directedByUserId) return tf(SAY_TEXT.askedBy, { name, person: person(revision.directedByUserId) });
    return revision.origin === 'SelfInitiated' ? tf(SAY_TEXT.onItsOwn, { name }) : name;
  }
  return revision.authorUserId ? person(revision.authorUserId) : 'Armada';
}

/** A trial's kind and where it stands ("Shadow run of revision 4: Finished, better"). */
export function trialTitle(trial: RetuneTrial): string {
  const outcome = trial.outcome && trial.outcome !== trial.state ? stateWords(trial.outcome) : '';
  return tf(SAY_TEXT.trialLine, {
    kind: t(trial.kind === 'Shadow' ? SAY_TEXT.shadowRun : SAY_TEXT.trial), number: trial.revisionNumber, state: [stateWords(trial.state), outcome].filter(Boolean).join(', '),
  });
}
