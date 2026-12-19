import type { AgentTask, AgentTaskCallerKind, AgentTaskEvent, AgentTaskKind, AgentTaskState } from 'armada-ai-client/types/models';

/** Agent tasks as the clients show them: their states in words, and what a history step carries. No React and no DOM. */

export const AGENT_TASKS_PATH = '/activity?source=tasks';

export function agentTaskHref(id: string): string {
  return `/agent-tasks/${encodeURIComponent(id)}`;
}

/** The tasks of one employee. */
export function employeeTasksHref(employeeId: string): string {
  return `${AGENT_TASKS_PATH}&employee=${encodeURIComponent(employeeId)}`;
}

export const AGENT_TASK_STATES: readonly AgentTaskState[] = ['Submitted', 'Working', 'InputRequired', 'AuthRequired', 'Completed', 'Failed', 'Canceled', 'Rejected'];
export const AGENT_TASK_KINDS: readonly AgentTaskKind[] = ['Question', 'Mission', 'Voyage', 'Objective', 'Consult'];

/** The name of each state (English, translate with t()). */
export const AGENT_TASK_STATE_TEXT: Record<AgentTaskState, string> = {
  Submitted: 'Received',
  Working: 'Working',
  InputRequired: 'Needs an answer',
  AuthRequired: 'Needs approval',
  Completed: 'Completed',
  Failed: 'Failed',
  Canceled: 'Cancelled',
  Rejected: 'Refused',
};

/** What each state means (English, translate with t()). */
export const AGENT_TASK_STATE_HELP_TEXT: Record<AgentTaskState, string> = {
  Submitted: 'The employee has the task and has not started.',
  Working: 'The employee is working on it.',
  InputRequired: 'It waits for an answer from whoever asked.',
  AuthRequired: 'It waits for a person to approve an act. The request is in Needs You.',
  Completed: 'It is done, with a result.',
  Failed: 'It ended without a result.',
  Canceled: 'Somebody stopped it.',
  Rejected: 'The employee did not take it.',
};

export const AGENT_TASK_KIND_TEXT: Record<AgentTaskKind, string> = { Question: 'Question', Mission: 'Mission', Voyage: 'Voyage', Objective: 'Objective', Consult: 'A question between employees' };

export const AGENT_TASK_CALLER_TEXT: Record<AgentTaskCallerKind, string> = { Employee: 'An employee', Person: 'A person', Peer: 'A peer' };

export function isFinalTask(state: AgentTaskState): boolean {
  return state === 'Completed' || state === 'Failed' || state === 'Canceled' || state === 'Rejected';
}

/** True for a task that does nothing until somebody acts. */
export function isWaitingTask(state: AgentTaskState): boolean {
  return state === 'InputRequired' || state === 'AuthRequired';
}

interface EventPayload { role?: string | null; name?: string | null; parts?: { text?: string | null }[] | null }

function payloadOf(event: Pick<AgentTaskEvent, 'payload'>): EventPayload {
  try {
    return (JSON.parse(event.payload ?? '{}') as EventPayload | null) ?? {};
  } catch {
    return {};
  }
}

/** A step of the history in words: the whole text of a message or result, or the note of a state. */
export function eventText(event: Pick<AgentTaskEvent, 'text' | 'payload'>): string | null {
  return (payloadOf(event).parts ?? []).map((part) => part.text ?? '').filter(Boolean).join('\n') || event.text;
}

/** True for a message of whoever asked; false for one of the employee. */
export function eventIsCaller(event: Pick<AgentTaskEvent, 'payload'>): boolean {
  return payloadOf(event).role === 'ROLE_USER';
}

/** A result of a task with its name; `outside` when an agent outside Armada wrote it. */
export interface TaskArtifact { id: string; name: string | null; text: string; outside: boolean }

/** The marks Armada puts around text from outside, for the models that read it. A person gets the text and a sentence instead. */
const OUTSIDE_MARK = /\[UNTRUSTED [0-9a-f]{12}(?: \| [^\]\n]*)?\][ \n]?|[ \n]?\[\/UNTRUSTED [0-9a-f]{12}\]/g;

/** A text without the marks around its outside parts. */
export function withoutOutsideMarks(text: string): string {
  return text.replace(OUTSIDE_MARK, '');
}

function artifactOf(id: string, name: string | null, marked: string): TaskArtifact {
  const text = withoutOutsideMarks(marked);
  return { id, name, text, outside: text !== marked };
}

/** The results of a task: each artifact of its history, or the result text when the history keeps none. */
export function taskArtifacts(task: Pick<AgentTask, 'id' | 'resultText'>, events: readonly AgentTaskEvent[]): TaskArtifact[] {
  const found: TaskArtifact[] = [];
  for (const event of events) {
    if (event.kind !== 'Artifact') continue;
    found.push(artifactOf(event.id, payloadOf(event).name ?? null, eventText(event) ?? event.payload ?? ''));
  }
  if (found.length === 0 && task.resultText) found.push(artifactOf(task.id, null, task.resultText));
  return found;
}
