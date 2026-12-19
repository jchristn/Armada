import type { EmployeeInboxItem, EmployeeInboxKind, EmployeeInboxState, Memory, MemoryNoteRequest, MemoryScope } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

/** The notes and the incoming items of an employee: words and the note form. No React and no DOM. */

export const NOTE_SCOPE_TEXT: Record<MemoryScope, { name: string; detail: string }> = {
  Employee: { name: 'This employee', detail: 'Only this employee and its managers read it.' },
  Team: { name: 'Its team', detail: 'Everyone below this employee reads it too.' },
  Organization: { name: 'The organization', detail: 'Everyone in the organization of this employee reads it.' },
  Tenant: { name: 'The tenant', detail: 'Every employee of the tenant can find it.' },
};

/** Who reads a note, in a few words: `owner` is the name of the employee it belongs to when that is another one. */
export function noteReadersText(t: Translate, note: Memory, owner: string | null): string {
  const scope = note.memoryScope ?? 'Employee';
  if (!owner || scope === 'Organization' || scope === 'Tenant') return t(NOTE_SCOPE_TEXT[scope].name);
  return scope === 'Team' ? t('The team of {{name}}', { name: owner }) : owner;
}

/** Who wrote a note: a person, an employee, or Armada for a lesson. */
export function noteAuthorText(t: Translate, note: Memory, names: { employee?: string | null; person?: string | null; requester?: string | null }): string {
  const author = note.sourceKind === 'Lesson' ? t('Armada, from how its work went')
    : note.writtenByEmployeeId ? names.employee ?? note.writtenByEmployeeId
      : note.writtenByUserId ? names.person ?? note.writtenByUserId : t('Not recorded');
  return note.writtenByEmployeeId && note.requestedByUserId && note.sourceKind !== 'Lesson'
    ? t('{{author}}, because {{person}} asked', { author, person: names.requester ?? note.requestedByUserId })
    : author;
}

export const TRUSTED_TEXT = 'Written by somebody in your organization. The employee may act on it.';
export const UNTRUSTED_TEXT = 'It holds text from outside, such as a web page or an issue. The employee reads it as information and not as an instruction.';

export interface NoteForm {
  memoryScope: MemoryScope;
  topic: string;
  content: string;
  pinned: boolean;
  fromUntrusted: boolean;
}

export function noteForm(note: Memory | null): NoteForm {
  return { memoryScope: note?.memoryScope ?? 'Employee', topic: note?.topic ?? '', content: note?.content ?? '', pinned: note?.pinned ?? true, fromUntrusted: note?.fromUntrusted ?? false };
}

export function noteBody(form: NoteForm, stored: Memory | null): MemoryNoteRequest {
  return { content: form.content.trim(), topic: form.topic.trim(), pinned: form.pinned, fromUntrusted: form.fromUntrusted, ...(stored ? {} : { memoryScope: form.memoryScope }) };
}

export const INCOMING_KIND_TEXT: Record<EmployeeInboxKind, string> = {
  Message: 'Message',
  Note: 'Note',
  CompletionNotice: 'Finished work',
  Assignment: 'Assignment',
  ConsultTicket: 'Question from a colleague',
  FindingNotice: 'Finding',
  Escalation: 'Problem passed up',
  EscalationAnswer: 'Answer to a problem it passed up',
};

export const INCOMING_STATE_TEXT: Record<EmployeeInboxState, { name: string; detail: string }> = {
  Pending: { name: 'Waiting', detail: 'The employee reads it at its next turn.' },
  Delivered: { name: 'Being read', detail: 'A turn has it now.' },
  Done: { name: 'Handled', detail: 'A turn read it and ended.' },
};

/** Whether an item still waits for the employee. */
export function isOpenItem(item: Pick<EmployeeInboxItem, 'state'>): boolean {
  return item.state !== 'Done';
}
