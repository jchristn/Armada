import type { A2AStreamUpdate, AgentTaskState } from '../types/models.ts';

/** Reading the answers of an A2A 1.0 stream. The protocol's own JSON, so no key is converted. */

interface A2APart { text?: string | null }
interface A2AMessage { parts?: A2APart[] | null; taskId?: string | null; contextId?: string | null; metadata?: A2AMetadata | null }
interface A2AStatus { state?: string | null; message?: A2AMessage | null }
interface A2AMetadata { armadaCode?: string | null }
/** One google.rpc.ErrorInfo of an error: `data` over JSON-RPC, `details` over HTTP+JSON. */
interface A2AErrorInfo { metadata?: A2AMetadata | null }
interface A2AEvent {
  task?: { id?: string | null; contextId?: string | null; status?: A2AStatus | null; metadata?: A2AMetadata | null } | null;
  statusUpdate?: { taskId?: string | null; contextId?: string | null; status?: A2AStatus | null; metadata?: A2AMetadata | null } | null;
  artifactUpdate?: { taskId?: string | null; contextId?: string | null; artifact?: { parts?: A2APart[] | null } | null } | null;
  message?: A2AMessage | null;
}

const STATES: Record<string, AgentTaskState> = {
  TASK_STATE_SUBMITTED: 'Submitted',
  TASK_STATE_WORKING: 'Working',
  TASK_STATE_INPUT_REQUIRED: 'InputRequired',
  TASK_STATE_AUTH_REQUIRED: 'AuthRequired',
  TASK_STATE_COMPLETED: 'Completed',
  TASK_STATE_FAILED: 'Failed',
  TASK_STATE_CANCELED: 'Canceled',
  TASK_STATE_REJECTED: 'Rejected',
};

const textOf = (parts: A2APart[] | null | undefined) => (parts ?? []).map((part) => part.text ?? '').filter(Boolean).join('\n') || null;

/** One event of the stream as an update, or null when it says nothing a person would read. */
export function a2aStreamUpdate(json: string): A2AStreamUpdate | null {
  const event = JSON.parse(json) as A2AEvent;
  if (event.artifactUpdate) {
    const { taskId, contextId, artifact } = event.artifactUpdate;
    return { taskId: taskId ?? null, contextId: contextId ?? null, state: null, text: textOf(artifact?.parts), artifact: true, code: null };
  }
  const step = event.statusUpdate ?? event.task;
  if (step) {
    const taskId = (event.statusUpdate ? event.statusUpdate.taskId : event.task?.id) ?? null;
    return { taskId, contextId: step.contextId ?? null, state: STATES[step.status?.state ?? ''] ?? null, text: textOf(step.status?.message?.parts), artifact: false, code: step.status?.message?.metadata?.armadaCode ?? step.metadata?.armadaCode ?? null };
  }
  if (event.message) return { taskId: event.message.taskId ?? null, contextId: event.message.contextId ?? null, state: null, text: textOf(event.message.parts), artifact: true, code: null };
  return null;
}

/** Split server-sent events: the data of every whole event in `buffer`, and the rest that is still arriving. */
export function splitServerEvents(buffer: string): { data: string[]; rest: string } {
  const blocks = buffer.replace(/\r\n/g, '\n').split('\n\n');
  const rest = blocks.pop() ?? '';
  const data = blocks.map((block) => block.split('\n').filter((line) => line.startsWith('data:')).map((line) => line.slice(5).trimStart()).join('\n')).filter(Boolean);
  return { data, rest };
}

/** The message and Armada's code of an A2A error answer, or nulls when it is none. */
export function a2aError(text: string): { message: string | null; code: string | null } {
  try {
    const error = (JSON.parse(text) as { error?: { message?: string | null; data?: A2AErrorInfo[] | null; details?: A2AErrorInfo[] | null } }).error;
    return { message: error?.message ?? null, code: (error?.details ?? error?.data)?.find((info) => info.metadata?.armadaCode)?.metadata?.armadaCode ?? null };
  } catch {
    return { message: null, code: null };
  }
}
