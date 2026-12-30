import { camelizeKeys } from 'armada-ai-client';
import type {
  Proposal,
  ConversationMessage,
  ConversationQuestionSet,
  Conversation,
  TurnPhase,
  TrackedWork,
  TrackedWorkSnapshot,
  WebSocketMessage,
} from 'armada-ai-client/types/models';
import type { ToolEventMessage } from './toolEvents';

/**
 * Normalized WebSocket events of conversations. Every event carries the `conversationId` it belongs to, so the page can route
 * it to the open conversation or to the thread list (unread badge, working dot) without guessing.
 */
export type AskEvent =
  | { type: 'conversation.chunk'; conversationId: string; turnId: string; delta: string }
  | { type: 'conversation.thinking'; conversationId: string; turnId: string; delta: string }
  | { type: 'conversation.tool'; conversationId: string; turnId: string; tool: ToolEventMessage }
  | { type: 'turn.changed'; conversationId: string; turnId: string; state: TurnPhase; messageId: string | null; error: string | null }
  | { type: 'employee.inbox.changed'; conversationId: string; queuedMessageIds: string[]; waitReason?: string | null; waitDetail: string | null }
  | { type: 'conversation.message'; conversationId: string; message: ConversationMessage }
  | { type: 'proposal.changed'; conversationId: string; proposal: Proposal }
  | { type: 'question.asked' | 'question.closed'; conversationId: string; questionSet: ConversationQuestionSet }
  | { type: 'conversation.work'; conversationId: string; trackedWorkId: string; snapshot: TrackedWorkSnapshot | null; trackedWork: TrackedWork | null }
  | { type: 'conversation.changed'; conversationId: string; thread: Conversation };

type Payload = Record<string, unknown>;

const TURN_STATES: readonly TurnPhase[] = ['started', 'completed', 'failed', 'cancelled'];

/**
 * Parse the wire state of a turn.changed event. A missing state means 'started' (the server's first emit); a value
 * outside the known set ends the turn without an error, as 'completed' does.
 */
export function parseTurnState(value: string | null): TurnPhase {
  if (value === null) return 'started';
  const lower = value.toLowerCase();
  const known = TURN_STATES.find((s) => s === lower);
  return known ?? 'completed';
}

function str(value: unknown): string | null {
  return typeof value === 'string' && value.length > 0 ? value : null;
}

function obj<T>(value: unknown): T | null {
  return value && typeof value === 'object' && !Array.isArray(value) ? (value as T) : null;
}

/**
 * Turn a raw socket message into an AskEvent, or null when it is not a conversation event or lacks a conversation id. Payload
 * keys are camelized defensively (the hub already sends camelCase), and the conversation id falls back to the nested
 * entity's own `conversationId` / `id` when the top-level field is missing.
 */
export function parseAskEvent(msg: WebSocketMessage | null | undefined): AskEvent | null {
  if (!msg || typeof msg.type !== 'string') return null;
  const data = obj<Payload>(camelizeKeys(msg.data ?? null));
  if (!data) return null;

  const message = obj<ConversationMessage>(data.message);
  const proposal = obj<Proposal>(data.proposal);
  const thread = obj<Conversation>(data.conversation);
  const snapshot = obj<TrackedWorkSnapshot>(data.snapshot);
  const trackedWork = obj<TrackedWork>(data.trackedWork);
  const conversationId = str(data.conversationId)
    ?? str(message?.conversationId)
    ?? str(proposal?.conversationId)
    ?? str(trackedWork?.conversationId)
    ?? (msg.type === 'conversation.changed' ? str(thread?.id) : null);
  if (!conversationId) return null;

  switch (msg.type) {
    case 'conversation.chunk':
    case 'conversation.thinking': {
      const turnId = str(data.turnId);
      const delta = typeof data.delta === 'string' ? data.delta : '';
      if (!turnId || !delta) return null;
      return { type: msg.type, conversationId, turnId, delta };
    }
    case 'conversation.tool': {
      const turnId = str(data.turnId);
      if (!turnId) return null;
      return { type: 'conversation.tool', conversationId, turnId, tool: data as ToolEventMessage };
    }
    case 'turn.changed': {
      const turnId = str(data.turnId);
      if (!turnId) return null;
      return {
        type: 'turn.changed',
        conversationId,
        turnId,
        state: parseTurnState(str(data.state)),
        messageId: str(data.messageId),
        error: str(data.error) ?? str(data.errorText),
      };
    }
    case 'employee.inbox.changed':
      return {
        type: 'employee.inbox.changed',
        conversationId,
        queuedMessageIds: Array.isArray(data.queuedMessageIds) ? data.queuedMessageIds.filter((id): id is string => typeof id === 'string') : [],
        waitReason: str(data.waitReason),
        waitDetail: str(data.waitDetail),
      };
    case 'conversation.message':
      return message ? { type: 'conversation.message', conversationId, message: { ...message, conversationId: message.conversationId || conversationId } } : null;
    case 'proposal.changed':
      return proposal ? { type: 'proposal.changed', conversationId, proposal: { ...proposal, conversationId: proposal.conversationId || conversationId } } : null;
    case 'question.asked':
    case 'question.closed': {
      const questionSet = obj<ConversationQuestionSet>(data.questionSet);
      return questionSet?.id ? { type: msg.type, conversationId, questionSet } : null;
    }
    case 'conversation.work': {
      const trackedWorkId = str(data.trackedWorkId) ?? str(snapshot?.trackedWorkId) ?? str(trackedWork?.id);
      if (!trackedWorkId) return null;
      return { type: 'conversation.work', conversationId, trackedWorkId, snapshot, trackedWork };
    }
    case 'conversation.changed':
      return thread ? { type: 'conversation.changed', conversationId, thread: { ...thread, id: thread.id || conversationId } } : null;
    default:
      return null;
  }
}
