import type {
  Proposal,
  ConversationMessage,
  ConversationQuestionSet,
  Conversation,
  ConversationView,
  TrackedWork,
  ConversationTurnProgress,
  TrackedWorkSnapshot,
  CliPermissionRequest,
} from 'armada-ai-client/types/models';
import { applyToolEvent, type ToolEvent } from './toolEvents';
import { toolCallsToEvents } from './askFormat';
import type { AskEvent } from './askEvents';
import { applySnapshotToWork } from './askWork';
import { mergeCliRequest } from './cliPermissions';
import { mergeQuestionSet } from './conversationQuestions';

/** The assistant reply being streamed for the current captain turn. */
export interface StreamingTurn {
  turnId: string;
  text: string;
  thinking: string;
  tools: ToolEvent[];
  /** Set once `turn.changed` reports a terminal state; the persisted message then replaces the stream. */
  finished: boolean;
  finalMessageId: string | null;
}

export interface ConversationState {
  conversationId: string | null;
  thread: Conversation | null;
  /** Ordered by sequence ascending. Optimistic user messages carry `isLocal: true`. */
  messages: ConversationMessage[];
  hasMore: boolean;
  trackedWork: TrackedWork[];
  snapshots: Record<string, TrackedWorkSnapshot>;
  /** Latest known state of every proposal, by id (events can arrive before or after the message). */
  proposals: Record<string, Proposal>;
  /** Latest known state of every CLI permission request of this thread, by id (cards and socket events). */
  cliPermissions: Record<string, CliPermissionRequest>;
  /** Latest known state of every question set of this conversation, by id. */
  questionSets: Record<string, ConversationQuestionSet>;
  streaming: StreamingTurn | null;
  turnActive: boolean;
  /** Last turn failure reported by the server, shown inline until the next turn. */
  turnError: string | null;
  /**
   * Turns the socket reported finished (completed, failed, cancelled), newest last, at most CLOSED_TURN_LIMIT.
   * A fast turn can finish before the send's HTTP response returns its turnId, and a REST snapshot can be older
   * than the socket's terminal event; neither may bring a finished turn back.
   */
  closedTurnIds: string[];
  /** Messages that wait for the next answer, oldest first. */
  queuedMessageIds: string[];
  /** Why the turn under way cannot start yet, or null. */
  waitDetail: string | null;
  /** The typed reason of the wait, or null. The turn has not started while it is set. */
  waitReason: string | null;
}

/** How many finished turn ids the conversation remembers. */
export const CLOSED_TURN_LIMIT = 50;

export type ConversationReducerAction =
  | { type: 'reset'; conversationId: string | null }
  | { type: 'loaded'; conversationId: string; detail: ConversationView; messages: ConversationMessage[]; hasMore: boolean }
  | { type: 'older'; conversationId: string; messages: ConversationMessage[]; hasMore: boolean }
  | { type: 'latest'; conversationId: string; messages: ConversationMessage[] }
  | { type: 'detail'; conversationId: string; detail: ConversationView }
  | { type: 'event'; event: AskEvent }
  | { type: 'optimisticUser'; message: ConversationMessage }
  | { type: 'confirmUser'; localId: string; messageId: string | null; turnId: string | null; queued?: boolean }
  | { type: 'dropOptimistic'; localId: string }
  | { type: 'proposal'; proposal: Proposal }
  | { type: 'cliPermission'; request: CliPermissionRequest }
  | { type: 'questionSet'; questionSet: ConversationQuestionSet }
  | { type: 'snapshot'; trackedWorkId: string; snapshot: TrackedWorkSnapshot }
  | { type: 'thread'; thread: Conversation }
  | { type: 'turnEnded' };

export function initialConversation(conversationId: string | null = null): ConversationState {
  return {
    conversationId,
    thread: null,
    messages: [],
    hasMore: false,
    trackedWork: [],
    snapshots: {},
    proposals: {},
    cliPermissions: {},
    questionSets: {},
    streaming: null,
    turnActive: false,
    turnError: null,
    closedTurnIds: [],
    queuedMessageIds: [],
    waitDetail: null,
    waitReason: null,
  };
}

export function isLocalMessage(message: ConversationMessage): boolean {
  return message.isLocal === true;
}

/** Merge incoming messages by id (incoming wins), drop optimistic copies the server has now persisted, sort. */
export function mergeMessages(existing: ConversationMessage[], incoming: ConversationMessage[]): ConversationMessage[] {
  const byId = new Map<string, ConversationMessage>();
  for (const message of existing) byId.set(message.id, message);
  for (const message of incoming) {
    if (!message || !message.id) continue;
    const next: ConversationMessage = { ...byId.get(message.id), ...message };
    // Only an optimistic copy is local; a server copy of the same id replaces that state.
    if (message.isLocal !== true) delete next.isLocal;
    byId.set(message.id, next);
  }
  let merged = [...byId.values()];
  // An optimistic user message is superseded by a persisted user message with the same text at or after its
  // position (an earlier identical question does not count).
  const persistedUsers = incoming.filter((m) => m && m.id && !isLocalMessage(m) && m.role === 'User');
  merged = merged.filter((m) => !(isLocalMessage(m) && persistedUsers.some((p) => (p.contentText ?? '').trim() === (m.contentText ?? '').trim() && p.sequence >= m.sequence)));
  merged.sort((a, b) => (a.sequence - b.sequence) || (isLocalMessage(a) ? 1 : 0) - (isLocalMessage(b) ? 1 : 0));
  return merged;
}

const TERMINAL_PROPOSAL = new Set(['executed', 'failed', 'rejected', 'expired']);

/**
 * Merge two copies of a proposal; a decided proposal never goes back to Pending/Approved from a stale copy. The named place
 * a permission does not reach comes only with the read of the pending list, so a copy without it (an event) keeps it.
 */
export function mergeProposal(prev: Proposal | undefined, next: Proposal): Proposal {
  if (!prev) return next;
  const prevDone = TERMINAL_PROPOSAL.has(String(prev.status).toLowerCase());
  const nextDone = TERMINAL_PROPOSAL.has(String(next.status).toLowerCase());
  if (prevDone && !nextDone) return { ...next, ...prev };
  const merged = { ...prev, ...next };
  if (!next.missingPlace && prev.missingPlace) merged.missingPlace = prev.missingPlace;
  return merged;
}

function indexProposals(state: Record<string, Proposal>, messages: ConversationMessage[], extra?: Proposal[] | null): Record<string, Proposal> {
  const next = { ...state };
  for (const message of messages) {
    if (message.proposal?.id) next[message.proposal.id] = mergeProposal(next[message.proposal.id], message.proposal);
  }
  for (const proposal of extra ?? []) if (proposal?.id) next[proposal.id] = mergeProposal(next[proposal.id], proposal);
  return next;
}

function indexCliPermissions(state: Record<string, CliPermissionRequest>, messages: ConversationMessage[], extra?: CliPermissionRequest[] | null): Record<string, CliPermissionRequest> {
  let next: Record<string, CliPermissionRequest> | null = null;
  const add = (request: CliPermissionRequest | null | undefined) => {
    if (!request?.id) return;
    next = next ?? { ...state };
    next[request.id] = mergeCliRequest(next[request.id], request);
  };
  for (const message of messages) add(message.cliPermissionRequest);
  for (const request of extra ?? []) add(request);
  return next ?? state;
}

function indexQuestionSets(state: Record<string, ConversationQuestionSet>, messages: ConversationMessage[], extra?: ConversationQuestionSet | null): Record<string, ConversationQuestionSet> {
  const found = [...messages.map((message) => message.questionSet), extra].filter((set): set is ConversationQuestionSet => !!set?.id);
  if (found.length === 0) return state;
  const next = { ...state };
  for (const set of found) next[set.id] = mergeQuestionSet(next[set.id], set);
  return next;
}

function upsertWork(list: TrackedWork[], work: TrackedWork): TrackedWork[] {
  const idx = list.findIndex((w) => w.id === work.id);
  if (idx === -1) return [...list, work];
  const copy = [...list];
  copy[idx] = { ...copy[idx], ...work };
  return copy;
}

function indexWork(list: TrackedWork[], snapshots: Record<string, TrackedWorkSnapshot>, messages: ConversationMessage[]) {
  let work = list;
  const snaps = { ...snapshots };
  for (const message of messages) {
    if (message.trackedWork?.id) work = upsertWork(work, message.trackedWork);
  }
  for (const item of work) if (item.snapshot && !snaps[item.id]) snaps[item.id] = item.snapshot;
  return { work, snaps };
}

/** Whether a newly arrived message is the persisted form of the stream on screen. */
function closesStream(streaming: StreamingTurn | null, message: ConversationMessage): boolean {
  if (!streaming) return false;
  if (streaming.finalMessageId && message.id === streaming.finalMessageId) return true;
  return streaming.finished && message.role === 'Assistant' && (message.kind === 'Text' || message.kind === 'Error');
}

function emptyStream(turnId: string): StreamingTurn {
  return { turnId, text: '', thinking: '', tools: [], finished: false, finalMessageId: null };
}

/** Longest overlap searched when joining a snapshot with text streamed after it (chunks arriving during one load). */
const STREAM_OVERLAP_LIMIT = 4096;

/**
 * Join text the server had streamed when it took a snapshot with the text this page received over the socket for the
 * same turn. The socket copy is a contiguous run of chunks that started arriving before the snapshot was requested, so
 * it either lies inside the snapshot, or overlaps its end and continues past it.
 */
export function mergeStreamText(snapshot: string, live: string): string {
  if (!live) return snapshot;
  if (!snapshot) return live;
  if (live.startsWith(snapshot)) return live;
  if (snapshot.endsWith(live) || snapshot.startsWith(live)) return snapshot;
  for (let k = Math.min(live.length - 1, snapshot.length, STREAM_OVERLAP_LIMIT); k > 0; k--) {
    if (snapshot.endsWith(live.slice(0, k))) return snapshot + live.slice(k);
  }
  if (snapshot.includes(live)) return snapshot;
  return snapshot + live;
}

/** Merge a snapshot's tool calls with the socket's copies (by call id); a finished call never goes back to running. */
export function mergeStreamTools(snapshot: ToolEvent[], live: ToolEvent[]): ToolEvent[] {
  const merged = [...snapshot];
  for (const tool of live) {
    const idx = merged.findIndex((t) => t.id === tool.id);
    if (idx === -1) { merged.push(tool); continue; }
    const prior = merged[idx];
    if (tool.status === 'running' && prior.status !== 'running') continue;
    merged[idx] = { ...prior, ...tool, arguments: tool.arguments ?? prior.arguments ?? null, result: tool.result ?? prior.result ?? null, elapsedMs: tool.elapsedMs ?? prior.elapsedMs ?? null };
  }
  return merged;
}

/**
 * Restore what a running turn streamed before this page was opened (navigating away and back, a reload, a reconnect)
 * from the server's snapshot, merged with whatever the socket already delivered. Nothing is restored when the reply is
 * already persisted (its message carries the text and tool calls), so the cards are never shown twice.
 */
function hydrateStream(stream: StreamingTurn, progress: ConversationTurnProgress, messages: ConversationMessage[]): StreamingTurn {
  if (progress.turnId !== stream.turnId || stream.finished) return stream;
  const reply = progress.messageId ? messages.find((m) => m.id === progress.messageId) : undefined;
  if (reply && ((reply.contentText ?? '').trim() || (reply.toolCalls?.length ?? 0) > 0 || (reply.toolCallCount ?? 0) > 0)) return stream;
  return {
    ...stream,
    text: mergeStreamText(progress.text ?? '', stream.text),
    thinking: mergeStreamText(progress.thinkingText ?? '', stream.thinking),
    tools: mergeStreamTools(toolCallsToEvents(progress.toolCalls), stream.tools),
  };
}

function isClosedTurn(state: ConversationState, turnId: string | null | undefined): boolean {
  return !!turnId && state.closedTurnIds.includes(turnId);
}

function closeTurn(list: string[], turnId: string): string[] {
  const next = list.filter((id) => id !== turnId);
  next.push(turnId);
  return next.length > CLOSED_TURN_LIMIT ? next.slice(next.length - CLOSED_TURN_LIMIT) : next;
}

function queueOf(detail: ConversationView): Pick<ConversationState, 'queuedMessageIds' | 'waitDetail' | 'waitReason'> {
  return { queuedMessageIds: (detail.queue ?? []).map((q) => q.messageId), waitDetail: detail.activeTurn?.waitDetail ?? null, waitReason: detail.activeTurn?.waitReason ?? null };
}

/**
 * Whether the live alert of a failed turn is shown. A failed turn arrives both as a live event and as a saved Error
 * message; the alert stays until that error appears in this turn (after the last user message), even when an older
 * turn failed for the same reason.
 */
export function showsTurnError(messages: ConversationMessage[], turnError: string | null, turnActive: boolean): boolean {
  if (!turnError || turnActive) return false;
  for (let i = messages.length - 1; i >= 0; i--) {
    const message = messages[i];
    if (message.role === 'User') break;
    if (message.kind === 'Error' && message.contentText === turnError) return false;
  }
  return true;
}

/** A reply was asked for and nothing of it can be read yet: the captain thinks, or the turn waits to start. */
export function awaitsReply(turnActive: boolean, streaming: StreamingTurn | null): boolean {
  return turnActive && (!streaming || (!streaming.text && streaming.tools.length === 0));
}

/** Pure reducer for the open conversation. Events for other threads are ignored. */
export function conversationReducer(state: ConversationState, action: ConversationReducerAction): ConversationState {
  switch (action.type) {
    case 'reset':
      return initialConversation(action.conversationId);

    case 'loaded': {
      if (action.conversationId !== state.conversationId) return state;
      // Keep optimistic messages that the server has not persisted yet (a send racing the initial load).
      const messages = mergeMessages(state.messages.filter(isLocalMessage), action.messages);
      const { work, snaps } = indexWork(action.detail.trackedWork ?? [], state.snapshots, messages);
      const thread = action.detail.conversation;
      // `activeTurnId` is optional in the contract: when the server reports it, it is authoritative; when it is
      // absent, keep what the socket already told us.
      const reportsTurn = !!thread && Object.prototype.hasOwnProperty.call(thread, 'activeTurnId');
      // A snapshot taken before the socket reported the turn finished must not revive it.
      const reported = thread?.activeTurnId ?? null;
      const activeTurn = isClosedTurn(state, reported) ? null : reported;
      let streaming = state.streaming && !state.streaming.finished ? state.streaming : null;
      let turnActive = state.turnActive;
      if (reportsTurn) {
        turnActive = !!activeTurn;
        streaming = activeTurn ? (streaming?.turnId === activeTurn ? streaming : emptyStream(activeTurn)) : null;
      }
      const progress = action.detail.activeTurn;
      if (streaming && progress?.turnId && !isClosedTurn(state, progress.turnId)) streaming = hydrateStream(streaming, progress, messages);
      return {
        ...state,
        thread,
        messages,
        hasMore: action.hasMore,
        trackedWork: work,
        snapshots: snaps,
        proposals: indexProposals(state.proposals, messages, action.detail.pendingProposals),
        cliPermissions: indexCliPermissions(state.cliPermissions, messages, action.detail.pendingCliPermissions),
        questionSets: indexQuestionSets(state.questionSets, messages, action.detail.openQuestions),
        streaming,
        turnActive,
        ...queueOf(action.detail),
      };
    }

    case 'older': {
      if (action.conversationId !== state.conversationId) return state;
      const messages = mergeMessages(state.messages, action.messages);
      const { work, snaps } = indexWork(state.trackedWork, state.snapshots, action.messages);
      return { ...state, messages, hasMore: action.hasMore, trackedWork: work, snapshots: snaps, proposals: indexProposals(state.proposals, action.messages), cliPermissions: indexCliPermissions(state.cliPermissions, action.messages), questionSets: indexQuestionSets(state.questionSets, action.messages) };
    }

    case 'latest': {
      if (action.conversationId !== state.conversationId) return state;
      const messages = mergeMessages(state.messages, action.messages);
      const { work, snaps } = indexWork(state.trackedWork, state.snapshots, action.messages);
      let streaming = state.streaming;
      if (streaming?.finished) streaming = null;
      return { ...state, messages, trackedWork: work, snapshots: snaps, proposals: indexProposals(state.proposals, action.messages), cliPermissions: indexCliPermissions(state.cliPermissions, action.messages), questionSets: indexQuestionSets(state.questionSets, action.messages), streaming };
    }

    case 'detail': {
      if (action.conversationId !== state.conversationId) return state;
      let work = state.trackedWork;
      for (const item of action.detail.trackedWork ?? []) work = upsertWork(work, item);
      const snaps = { ...state.snapshots };
      for (const item of work) if (item.snapshot) snaps[item.id] = item.snapshot;
      return {
        ...state,
        thread: action.detail.conversation ?? state.thread,
        trackedWork: work,
        snapshots: snaps,
        proposals: indexProposals(state.proposals, [], action.detail.pendingProposals),
        cliPermissions: indexCliPermissions(state.cliPermissions, [], action.detail.pendingCliPermissions),
        questionSets: indexQuestionSets(state.questionSets, [], action.detail.openQuestions),
        ...queueOf(action.detail),
      };
    }

    case 'optimisticUser':
      return { ...state, messages: mergeMessages(state.messages, [action.message]), turnActive: true, turnError: null };

    case 'confirmUser': {
      const messages = state.messages.map((m) => (m.id === action.localId && action.messageId ? { ...m, id: action.messageId, isLocal: undefined } : m));
      const deduped = mergeMessages([], messages);
      // The socket already reported this turn finished (a reply faster than the send's round trip): keep it ended.
      if (isClosedTurn(state, action.turnId)) return { ...state, messages: deduped };
      const streaming = action.turnId && (!state.streaming || state.streaming.turnId !== action.turnId)
        ? (state.streaming && !state.streaming.finished && state.streaming.text === '' ? { ...state.streaming, turnId: action.turnId } : emptyStream(action.turnId))
        : state.streaming;
      // The message waits for the next answer; the event that empties the queue may have come first.
      const queuedMessageIds = action.queued && action.messageId && !state.queuedMessageIds.includes(action.messageId) && state.streaming
        ? [...state.queuedMessageIds, action.messageId]
        : state.queuedMessageIds;
      return { ...state, messages: deduped, streaming, turnActive: !!action.turnId || state.turnActive, queuedMessageIds };
    }

    case 'dropOptimistic':
      return { ...state, messages: state.messages.filter((m) => m.id !== action.localId), turnActive: !!state.streaming && !state.streaming.finished };

    case 'proposal':
      return { ...state, proposals: { ...state.proposals, [action.proposal.id]: mergeProposal(state.proposals[action.proposal.id], action.proposal) } };

    case 'cliPermission':
      if (action.request.conversationId && action.request.conversationId !== state.conversationId) return state;
      return { ...state, cliPermissions: { ...state.cliPermissions, [action.request.id]: mergeCliRequest(state.cliPermissions[action.request.id], action.request) } };

    case 'questionSet':
      if (action.questionSet.conversationId !== state.conversationId) return state;
      return { ...state, questionSets: indexQuestionSets(state.questionSets, [], action.questionSet) };

    case 'snapshot': {
      const work = state.trackedWork.map((w) => (w.id === action.trackedWorkId ? applySnapshotToWork(w, action.snapshot) : w));
      return { ...state, snapshots: { ...state.snapshots, [action.trackedWorkId]: action.snapshot }, trackedWork: work };
    }

    case 'thread':
      if (action.thread.id !== state.conversationId) return state;
      return { ...state, thread: { ...state.thread, ...action.thread } };

    case 'turnEnded':
      return { ...state, turnActive: false, streaming: state.streaming && (state.streaming.text || state.streaming.tools.length > 0) ? { ...state.streaming, finished: true } : null };

    case 'event':
      return applyEvent(state, action.event);

    default:
      return state;
  }
}

function applyEvent(state: ConversationState, event: AskEvent): ConversationState {
  if (!state.conversationId || event.conversationId !== state.conversationId) return state;
  switch (event.type) {
    case 'conversation.chunk':
    case 'conversation.thinking':
    case 'conversation.tool': {
      // Late events for a turn that already finished are ignored, even after its stream was replaced.
      if (isClosedTurn(state, event.turnId)) return state;
      let stream = state.streaming && state.streaming.turnId === event.turnId ? state.streaming : null;
      if (!stream) {
        // A late event for a turn that already closed is ignored; otherwise start following the new turn.
        if (state.streaming && state.streaming.turnId !== event.turnId && !state.streaming.finished) {
          stream = emptyStream(event.turnId);
        } else if (state.streaming?.finished && state.streaming.turnId === event.turnId) {
          return state;
        } else {
          stream = emptyStream(event.turnId);
        }
      }
      if (event.type === 'conversation.chunk') stream = { ...stream, text: stream.text + event.delta };
      else if (event.type === 'conversation.thinking') stream = { ...stream, thinking: stream.thinking + event.delta };
      else stream = { ...stream, tools: applyToolEvent(stream.tools, event.tool) };
      return { ...state, streaming: stream, turnActive: true };
    }

    case 'turn.changed': {
      if (event.state === 'started') {
        const streaming = state.streaming && state.streaming.turnId === event.turnId ? state.streaming : emptyStream(event.turnId);
        const closedTurnIds = isClosedTurn(state, event.turnId) ? state.closedTurnIds.filter((id) => id !== event.turnId) : state.closedTurnIds;
        return { ...state, streaming, turnActive: true, turnError: null, closedTurnIds, waitDetail: null, waitReason: null };
      }
      const failed = event.state === 'failed';
      const alreadyPersisted = event.messageId ? state.messages.some((m) => m.id === event.messageId) : false;
      let streaming: StreamingTurn | null = state.streaming && state.streaming.turnId === event.turnId
        ? { ...state.streaming, finished: true, finalMessageId: event.messageId }
        : state.streaming;
      if (alreadyPersisted || (streaming && !streaming.text && streaming.tools.length === 0 && streaming.finished)) streaming = null;
      return { ...state, streaming, turnActive: false, turnError: failed ? (event.error ?? 'failed') : null, closedTurnIds: closeTurn(state.closedTurnIds, event.turnId), waitDetail: null, waitReason: null };
    }

    case 'employee.inbox.changed':
      return { ...state, queuedMessageIds: event.queuedMessageIds, waitDetail: event.waitDetail, waitReason: event.waitReason ?? null };

    case 'conversation.message': {
      const message = event.message;
      const messages = mergeMessages(state.messages, [message]);
      const { work, snaps } = indexWork(state.trackedWork, state.snapshots, [message]);
      const proposals = indexProposals(state.proposals, [message]);
      const cliPermissions = indexCliPermissions(state.cliPermissions, [message]);
      const questionSets = indexQuestionSets(state.questionSets, [message]);
      const streaming = closesStream(state.streaming, message) ? null : state.streaming;
      return { ...state, messages, trackedWork: work, snapshots: snaps, proposals, cliPermissions, questionSets, streaming };
    }

    case 'proposal.changed':
      return conversationReducer(state, { type: 'proposal', proposal: event.proposal });

    case 'question.asked':
    case 'question.closed':
      return { ...state, questionSets: indexQuestionSets(state.questionSets, [], event.questionSet) };

    case 'conversation.work': {
      let work = state.trackedWork;
      if (event.trackedWork) work = upsertWork(work, event.trackedWork);
      if (event.snapshot) {
        if (!work.some((w) => w.id === event.trackedWorkId)) {
          work = [...work, {
            id: event.trackedWorkId,
            conversationId: event.conversationId,
            entityType: event.snapshot.entityType,
            entityId: event.snapshot.entityId,
            title: event.snapshot.title,
            status: event.snapshot.status,
            state: event.snapshot.state ?? 'Active',
          }];
        }
        work = work.map((w) => (w.id === event.trackedWorkId ? applySnapshotToWork(w, event.snapshot as TrackedWorkSnapshot) : w));
        return { ...state, trackedWork: work, snapshots: { ...state.snapshots, [event.trackedWorkId]: event.snapshot } };
      }
      return { ...state, trackedWork: work };
    }

    case 'conversation.changed':
      return { ...state, thread: { ...state.thread, ...event.thread } };

    default:
      return state;
  }
}

/** The proposal to render for a message: the latest event-driven copy wins over the embedded one. */
export function proposalForMessage(state: Pick<ConversationState, 'proposals'>, message: ConversationMessage): Proposal | null {
  const id = message.proposalId ?? message.proposal?.id ?? null;
  if (id && state.proposals[id]) return message.proposal ? mergeProposal(message.proposal, state.proposals[id]) : state.proposals[id];
  return message.proposal ?? null;
}

/** The CLI permission request a CliPermission card renders: the latest event-driven copy merged over the embedded one. */
export function cliRequestForMessage(state: Pick<ConversationState, 'cliPermissions'>, message: ConversationMessage): CliPermissionRequest | null {
  const embedded = message.cliPermissionRequest ?? null;
  const id = embedded?.id ?? null;
  if (id && state.cliPermissions[id]) return mergeCliRequest(embedded ?? undefined, state.cliPermissions[id]);
  if (embedded) return embedded;
  // A card whose request was not hydrated: find the request that points at this message.
  return Object.values(state.cliPermissions).find((r) => r.messageId === message.id) ?? null;
}

/** The questions a Question card renders: the latest copy, whichever way it came. */
export function questionSetForMessage(state: Pick<ConversationState, 'questionSets'>, message: ConversationMessage): ConversationQuestionSet | null {
  const embedded = message.questionSet;
  if (embedded) return state.questionSets[embedded.id] ?? embedded;
  return Object.values(state.questionSets).find((set) => set.messageId === message.id) ?? null;
}

/**
 * Which message hosts the full live card for each tracked item: the first non-milestone message that references
 * it (usually the ActionResult). Milestone (WorkUpdate) messages render compactly and link to that card, and the
 * captain's automatic report (WorkReport) of finished work hosts it only when no other message references the item.
 */
export function workCardHosts(messages: ConversationMessage[]): Record<string, string> {
  const hosts: Record<string, string> = {};
  for (const message of messages) {
    const workId = message.trackedWorkId ?? message.trackedWork?.id ?? null;
    if (!workId || hosts[workId]) continue;
    if (message.kind === 'WorkUpdate' || message.kind === 'WorkReport') continue;
    hosts[workId] = message.id;
  }
  // Items only referenced by milestones get their card on the first milestone; a report hosts only when nothing
  // else references the item (for example when older messages were not loaded).
  for (const reports of [false, true]) {
    for (const message of messages) {
      const workId = message.trackedWorkId ?? message.trackedWork?.id ?? null;
      if (!workId || hosts[workId]) continue;
      if (!reports && message.kind === 'WorkReport') continue;
      hosts[workId] = message.id;
    }
  }
  return hosts;
}
