import { parseAskEvent, parseTurnState, type AskEvent } from './askEvents';
import { CLOSED_TURN_LIMIT, conversationReducer, initialConversation, isLocalMessage, mergeMessages, mergeStreamText, mergeStreamTools, proposalForMessage, showsTurnError, workCardHosts, type ConversationState } from './askConversation';
import { applyActivityEvent, applyThreadUpdate, isThreadWorking, sortThreads } from './askThreads';
import { isWorkActive, statusCounts, workProgress, workRoute } from './askWork';
import type { ConversationMessage, Conversation, ConversationView, TrackedWorkSnapshot } from 'armada-ai-client/types/models';

const thread = (id: string, extra: Partial<Conversation> = {}): Conversation => ({
  id, title: id, captainId: 'cpt_1', pinned: false, archived: false, lastMessageUtc: '2026-10-04T10:00:00Z', unreadCount: 0, ...extra,
});

const msg = (id: string, sequence: number, extra: Partial<ConversationMessage> = {}): ConversationMessage => ({
  id, conversationId: 'ath_1', sequence, role: 'Assistant', kind: 'Text', contentText: id, ...extra,
});

function loaded(messages: ConversationMessage[] = [], detail: Partial<ConversationView> = {}): ConversationState {
  return conversationReducer(initialConversation('ath_1'), {
    type: 'loaded', conversationId: 'ath_1', detail: { conversation: thread('ath_1'), trackedWork: [], pendingProposals: [], ...detail }, messages, hasMore: false,
  });
}

function ev(type: string, data: unknown): AskEvent {
  const parsed = parseAskEvent({ type, data });
  if (!parsed) throw new Error(`unparsed ${type}`);
  return parsed;
}

describe('parseAskEvent', () => {
  it('requires a thread id and normalizes PascalCase payloads', () => {
    expect(parseAskEvent({ type: 'conversation.chunk', data: { turnId: 't', delta: 'x' } })).toBeNull();
    expect(parseAskEvent({ type: 'mission.changed', data: { conversationId: 'ath_1' } })).toBeNull();
    const e = parseAskEvent({ type: 'conversation.message', data: { ConversationId: 'ath_1', Message: { Id: 'amg_1', Sequence: 3, Role: 'System', Kind: 'WorkUpdate', ContentText: 'hi' } } });
    expect(e).toMatchObject({ type: 'conversation.message', conversationId: 'ath_1', message: { id: 'amg_1', sequence: 3, kind: 'WorkUpdate' } });
  });

  it('falls back to the nested entity for the thread id', () => {
    expect(parseAskEvent({ type: 'conversation.changed', data: { conversation: { id: 'ath_9', title: 'x' } } })).toMatchObject({ conversationId: 'ath_9' });
    expect(parseAskEvent({ type: 'proposal.changed', data: { proposal: { id: 'aap_1', conversationId: 'ath_2', status: 'Pending' } } })).toMatchObject({ conversationId: 'ath_2' });
  });

  it('lowercases turn states', () => {
    expect(parseAskEvent({ type: 'turn.changed', data: { conversationId: 'a', turnId: 't', state: 'Completed', messageId: 'm' } })).toMatchObject({ state: 'completed', messageId: 'm' });
  });
});

describe('conversationReducer', () => {
  it('routes events by thread: another thread’s events do not touch the open conversation', () => {
    const state = loaded([msg('amg_1', 1)]);
    const other = conversationReducer(state, { type: 'event', event: ev('conversation.message', { conversationId: 'ath_2', message: msg('amg_x', 2, { conversationId: 'ath_2' }) }) });
    expect(other).toBe(state);
    const chunk = conversationReducer(state, { type: 'event', event: ev('conversation.chunk', { conversationId: 'ath_2', turnId: 't', delta: 'hi' }) });
    expect(chunk.streaming).toBeNull();
  });

  it('streams chunks, thinking, and tools for a turn, then hands over to the persisted message', () => {
    let state = loaded([msg('amg_1', 1, { role: 'User' })]);
    state = conversationReducer(state, { type: 'event', event: ev('turn.changed', { conversationId: 'ath_1', turnId: 't1', state: 'started' }) });
    expect(state.turnActive).toBe(true);
    state = conversationReducer(state, { type: 'event', event: ev('conversation.chunk', { conversationId: 'ath_1', turnId: 't1', delta: 'Hel' }) });
    state = conversationReducer(state, { type: 'event', event: ev('conversation.chunk', { conversationId: 'ath_1', turnId: 't1', delta: 'lo' }) });
    state = conversationReducer(state, { type: 'event', event: ev('conversation.thinking', { conversationId: 'ath_1', turnId: 't1', delta: 'hmm' }) });
    state = conversationReducer(state, { type: 'event', event: ev('conversation.tool', { conversationId: 'ath_1', turnId: 't1', phase: 'started', id: 'c1', name: 'enumerate' }) });
    expect(state.streaming).toMatchObject({ text: 'Hello', thinking: 'hmm' });
    expect(state.streaming?.tools[0]).toMatchObject({ id: 'c1', status: 'running' });

    state = conversationReducer(state, { type: 'event', event: ev('turn.changed', { conversationId: 'ath_1', turnId: 't1', state: 'completed', messageId: 'amg_2' }) });
    expect(state.turnActive).toBe(false);
    expect(state.streaming?.finished).toBe(true);
    state = conversationReducer(state, { type: 'event', event: ev('conversation.message', { conversationId: 'ath_1', message: msg('amg_2', 2, { contentText: 'Hello' }) }) });
    expect(state.streaming).toBeNull();
    expect(state.messages.map((m) => m.id)).toEqual(['amg_1', 'amg_2']);
  });

  it('keeps streaming when a milestone arrives mid-turn', () => {
    let state = loaded();
    state = conversationReducer(state, { type: 'event', event: ev('conversation.chunk', { conversationId: 'ath_1', turnId: 't1', delta: 'x' }) });
    state = conversationReducer(state, { type: 'event', event: ev('conversation.message', { conversationId: 'ath_1', message: msg('amg_5', 5, { role: 'System', kind: 'WorkUpdate' }) }) });
    expect(state.streaming?.text).toBe('x');
  });

  it('replaces an optimistic user message with the persisted one', () => {
    let state = loaded([msg('amg_1', 1, { role: 'User', contentText: 'same' })]);
    state = conversationReducer(state, { type: 'optimisticUser', message: msg('local-1', 2, { role: 'User', contentText: 'same', isLocal: true }) });
    expect(state.messages).toHaveLength(2);
    state = conversationReducer(state, { type: 'confirmUser', localId: 'local-1', messageId: 'amg_2', turnId: 't9' });
    expect(state.messages.map((m) => m.id)).toEqual(['amg_1', 'amg_2']);
    expect(state.streaming?.turnId).toBe('t9');
    state = conversationReducer(state, { type: 'event', event: ev('conversation.message', { conversationId: 'ath_1', message: msg('amg_2', 2, { role: 'User', contentText: 'same' }) }) });
    expect(state.messages).toHaveLength(2);
  });

  it('updates a confirm card from ask.proposal and the work card from ask.work', () => {
    const proposalMsg = msg('amg_3', 3, { kind: 'ActionProposal', proposalId: 'aap_1', proposal: { id: 'aap_1', conversationId: 'ath_1', toolName: 'dispatch', source: 'Captain', status: 'Pending' } });
    let state = loaded([proposalMsg], { trackedWork: [{ id: 'atw_1', conversationId: 'ath_1', entityType: 'Voyage', entityId: 'vyg_1', title: 'V', status: 'Open', state: 'Active' }] });
    expect(proposalForMessage(state, state.messages[0])?.status).toBe('Pending');
    state = conversationReducer(state, { type: 'event', event: ev('proposal.changed', { conversationId: 'ath_1', proposal: { id: 'aap_1', conversationId: 'ath_1', toolName: 'dispatch', source: 'Captain', status: 'Executed' } }) });
    expect(proposalForMessage(state, state.messages[0])?.status).toBe('Executed');

    const snapshot: TrackedWorkSnapshot = { entityType: 'Voyage', entityId: 'vyg_1', status: 'Complete', state: 'Succeeded', missions: [{ id: 'msn_1', status: 'Complete' }] };
    state = conversationReducer(state, { type: 'event', event: ev('conversation.work', { conversationId: 'ath_1', trackedWorkId: 'atw_1', snapshot }) });
    expect(state.snapshots.atw_1.status).toBe('Complete');
    expect(state.trackedWork[0]).toMatchObject({ status: 'Complete', state: 'Succeeded' });
  });

  it('adds tracked work it has not seen from an ask.work event', () => {
    const state = conversationReducer(loaded(), { type: 'event', event: ev('conversation.work', { conversationId: 'ath_1', trackedWorkId: 'atw_9', snapshot: { entityType: 'Job', entityId: 'job_1', status: 'Running' } }) });
    expect(state.trackedWork).toHaveLength(1);
    expect(state.trackedWork[0]).toMatchObject({ id: 'atw_9', entityType: 'Job', state: 'Active' });
  });

  it('prepends older pages in sequence order', () => {
    let state = loaded([msg('amg_5', 5), msg('amg_6', 6)]);
    state = conversationReducer(state, { type: 'older', conversationId: 'ath_1', messages: [msg('amg_3', 3), msg('amg_4', 4)], hasMore: false });
    expect(state.messages.map((m) => m.sequence)).toEqual([3, 4, 5, 6]);
    expect(state.hasMore).toBe(false);
  });

  it('respects activeTurnId when the server reports it', () => {
    let state = conversationReducer(initialConversation('ath_1'), { type: 'event', event: ev('conversation.chunk', { conversationId: 'ath_1', turnId: 't', delta: 'x' }) });
    expect(state.turnActive).toBe(true);
    state = conversationReducer(state, { type: 'loaded', conversationId: 'ath_1', detail: { conversation: thread('ath_1', { activeTurnId: null }) }, messages: [], hasMore: false });
    expect(state.turnActive).toBe(false);
    expect(state.streaming).toBeNull();
  });
});

describe('message helpers', () => {
  it('mergeMessages sorts and dedupes by id', () => {
    expect(mergeMessages([msg('b', 2), msg('a', 1)], [msg('b', 2, { contentText: 'new' })]).map((m) => `${m.id}:${m.contentText}`)).toEqual(['a:a', 'b:new']);
  });

  it('workCardHosts puts the card on the first non-milestone message', () => {
    const hosts = workCardHosts([
      msg('m1', 1, { kind: 'WorkUpdate', trackedWorkId: 'atw_1' }),
      msg('m2', 2, { kind: 'ActionResult', trackedWorkId: 'atw_1' }),
      msg('m3', 3, { kind: 'WorkUpdate', trackedWorkId: 'atw_2' }),
    ]);
    expect(hosts).toEqual({ atw_1: 'm2', atw_2: 'm3' });
  });

  it('workCardHosts never puts the card on a WorkReport while another message references the work', () => {
    expect(workCardHosts([
      msg('m1', 1, { kind: 'ActionResult', trackedWorkId: 'atw_1' }),
      msg('m2', 2, { kind: 'WorkReport', trackedWorkId: 'atw_1' }),
    ])).toEqual({ atw_1: 'm1' });
    // A report that arrives before the result in the page still does not take the card.
    expect(workCardHosts([
      msg('r', 1, { kind: 'WorkReport', trackedWorkId: 'atw_1' }),
      msg('u', 2, { kind: 'WorkUpdate', trackedWorkId: 'atw_1' }),
    ])).toEqual({ atw_1: 'u' });
    // Only when nothing else is loaded does the report carry the card, so the work stays reachable.
    expect(workCardHosts([msg('r', 1, { kind: 'WorkReport', trackedWorkId: 'atw_2' })])).toEqual({ atw_2: 'r' });
  });
});

describe('showsTurnError', () => {
  const msg = (overrides: Partial<ConversationMessage>): ConversationMessage => ({ id: 'm', conversationId: 'c', sequence: 1, role: 'Assistant', kind: 'Text', contentText: '', ...overrides }) as ConversationMessage;
  it('hides the live alert once this turn saved the same error, and shows it for a new turn', () => {
    const saved = msg({ role: 'System', kind: 'Error', contentText: 'boom' });
    expect(showsTurnError([saved], 'boom', false)).toBe(false);
    expect(showsTurnError([saved, msg({ role: 'User', contentText: 'again' })], 'boom', false)).toBe(true);
    expect(showsTurnError([saved], 'other', false)).toBe(true);
    expect(showsTurnError([saved], 'boom', true)).toBe(false);
    expect(showsTurnError([], null, false)).toBe(false);
  });
});

describe('thread list helpers', () => {
  it('orders pinned first, then by most recent message', () => {
    const sorted = sortThreads([
      thread('old', { lastMessageUtc: '2026-10-01T00:00:00Z' }),
      thread('pinned-old', { pinned: true, lastMessageUtc: '2026-09-01T00:00:00Z' }),
      thread('new', { lastMessageUtc: '2026-10-04T00:00:00Z' }),
    ]);
    expect(sorted.map((t) => t.id)).toEqual(['pinned-old', 'new', 'old']);
  });

  it('applies ask.thread updates: unread on other threads, zero on the open one, removal when archived', () => {
    const list = [thread('a'), thread('b')];
    const filter = { search: '', includeArchived: false };
    expect(applyThreadUpdate(list, thread('b', { unreadCount: 2 }), filter, 'a').find((t) => t.id === 'b')?.unreadCount).toBe(2);
    expect(applyThreadUpdate(list, thread('a', { unreadCount: 2 }), filter, 'a').find((t) => t.id === 'a')?.unreadCount).toBe(0);
    expect(applyThreadUpdate(list, thread('b', { archived: true }), filter, 'a').map((t) => t.id)).toEqual(['a']);
    expect(applyThreadUpdate(list, thread('c', { lastMessageUtc: '2026-10-05T00:00:00Z' }), filter, 'a')[0].id).toBe('c');
    expect(applyThreadUpdate(list, thread('d', { title: 'zzz' }), { search: 'abc', includeArchived: false }, 'a')).toHaveLength(2);
  });

  it('tracks live working state from ask.work', () => {
    const t = thread('a', { activeWorkCount: 0 });
    let activity = applyActivityEvent({}, ev('conversation.work', { conversationId: 'a', trackedWorkId: 'w1', snapshot: { entityType: 'Voyage', entityId: 'v', status: 'InProgress', state: 'Active' } }));
    expect(isThreadWorking(t, activity)).toBe(true);
    activity = applyActivityEvent(activity, ev('conversation.work', { conversationId: 'a', trackedWorkId: 'w1', snapshot: { entityType: 'Voyage', entityId: 'v', status: 'Complete', state: 'Succeeded' } }));
    expect(isThreadWorking(t, activity)).toBe(false);
    expect(isThreadWorking(thread('b', { activeWorkCount: 2 }), activity)).toBe(true);
  });
});

describe('work helpers', () => {
  it('computes progress from mission rows, counts, or counters', () => {
    expect(workProgress({ entityType: 'Voyage', entityId: 'v', status: 'InProgress', missions: [
      { id: '1', status: 'Complete' }, { id: '2', status: 'Failed' }, { id: '3', status: 'InProgress' }, { id: '4', status: 'Pending' },
    ] })).toEqual({ total: 4, done: 2, failed: 1, percent: 50 });
    expect(workProgress({ entityType: 'Voyage', entityId: 'v', status: 'x', counts: { complete: 3, inProgress: 1 } })).toMatchObject({ total: 4, done: 3 });
    // Work that rests on its branch is finished once the voyage is; until then a later stage may still run on it.
    expect(workProgress({ entityType: 'Voyage', entityId: 'v', status: 'Complete', counts: { workProduced: 1 } })).toMatchObject({ total: 1, done: 1 });
    expect(workProgress({ entityType: 'Voyage', entityId: 'v', status: 'InProgress', counts: { workProduced: 1 } })).toMatchObject({ total: 1, done: 0 });
    expect(workProgress({ entityType: 'Job', entityId: 'j', status: 'Running', totalCount: 10, completedCount: 4 })).toMatchObject({ percent: 40 });
    expect(workProgress({ entityType: 'Job', entityId: 'j', status: 'Running' })).toBeNull();
  });

  it('counts statuses, decides activity, and links to the detail page', () => {
    expect(statusCounts({ entityType: 'Voyage', entityId: 'v', status: 'x', missions: [{ id: '1', status: 'Failed' }, { id: '2', status: 'Failed' }] })).toEqual([{ status: 'Failed', count: 2 }]);
    expect(isWorkActive({ state: 'Active' })).toBe(true);
    expect(isWorkActive({ status: 'Complete' })).toBe(false);
    expect(isWorkActive({ status: 'SomethingNew' })).toBe(true);
    expect(workRoute('Voyage', 'vyg_1')).toBe('/voyages/vyg_1');
    expect(workRoute('FleetActionRun', 'far_1')).toBe('/fleet-actions/runs/far_1');
    expect(workRoute('VesselImportBatch', 'vib_1')).toBe('/vessels/import?batch=vib_1');
  });
});

describe('optimistic messages (isLocal flag, not an id prefix)', () => {
  it('identifies optimistic messages by the flag only', () => {
    expect(isLocalMessage(msg('local-1', 1, { role: 'User' }))).toBe(false);
    expect(isLocalMessage(msg('tmp_9', 1, { role: 'User', isLocal: true }))).toBe(true);
  });

  it('replaces an optimistic message whose id has no special prefix', () => {
    let state = loaded([msg('amg_1', 1)]);
    state = conversationReducer(state, { type: 'optimisticUser', message: msg('pending-a', 2, { role: 'User', contentText: 'hi', isLocal: true }) });
    state = conversationReducer(state, { type: 'event', event: ev('conversation.message', { conversationId: 'ath_1', message: msg('amg_2', 2, { role: 'User', contentText: 'hi' }) }) });
    expect(state.messages.map((m) => m.id)).toEqual(['amg_1', 'amg_2']);
    expect(state.messages.some(isLocalMessage)).toBe(false);
  });

  it('a persisted message with a local-looking id is not dropped as optimistic', () => {
    let state = loaded([msg('local-7', 1, { role: 'User', contentText: 'same' })]);
    state = conversationReducer(state, { type: 'event', event: ev('conversation.message', { conversationId: 'ath_1', message: msg('amg_2', 2, { role: 'User', contentText: 'same' }) }) });
    expect(state.messages.map((m) => m.id)).toEqual(['local-7', 'amg_2']);
  });

  it('clears the flag when the server confirms the message id', () => {
    let state = loaded();
    state = conversationReducer(state, { type: 'optimisticUser', message: msg('pending-b', 1, { role: 'User', isLocal: true }) });
    state = conversationReducer(state, { type: 'confirmUser', localId: 'pending-b', messageId: 'amg_1', turnId: null });
    expect(state.messages[0].id).toBe('amg_1');
    expect(isLocalMessage(state.messages[0])).toBe(false);
  });
});

describe('a turn that finishes before the send returns', () => {
  /** Optimistic send, then the whole turn arrives on the socket before the send's HTTP response. */
  function fastTurn(): ConversationState {
    let state = loaded();
    state = conversationReducer(state, { type: 'optimisticUser', message: msg('local-1', 1, { role: 'User', contentText: 'hi', isLocal: true }) });
    expect(state.turnActive).toBe(true);
    state = conversationReducer(state, { type: 'event', event: ev('turn.changed', { conversationId: 'ath_1', turnId: 't1', state: 'started' }) });
    state = conversationReducer(state, { type: 'event', event: ev('conversation.message', { conversationId: 'ath_1', message: msg('amg_1', 1, { role: 'User', contentText: 'hi' }) }) });
    state = conversationReducer(state, { type: 'event', event: ev('conversation.chunk', { conversationId: 'ath_1', turnId: 't1', delta: 'Hello' }) });
    state = conversationReducer(state, { type: 'event', event: ev('conversation.message', { conversationId: 'ath_1', message: msg('amg_2', 2, { contentText: 'Hello' }) }) });
    state = conversationReducer(state, { type: 'event', event: ev('turn.changed', { conversationId: 'ath_1', turnId: 't1', state: 'completed', messageId: 'amg_2' }) });
    return state;
  }

  it('stays ended and shows the reply when the turn id arrives after the completion', () => {
    let state = fastTurn();
    state = conversationReducer(state, { type: 'confirmUser', localId: 'local-1', messageId: 'amg_1', turnId: 't1' });
    expect(state.turnActive).toBe(false);
    expect(state.streaming).toBeNull();
    expect(state.messages.map((m) => m.id)).toEqual(['amg_1', 'amg_2']);
  });

  it('ignores late stream events for the finished turn', () => {
    let state = fastTurn();
    state = conversationReducer(state, { type: 'event', event: ev('conversation.chunk', { conversationId: 'ath_1', turnId: 't1', delta: 'late' }) });
    expect(state.turnActive).toBe(false);
    expect(state.streaming).toBeNull();
  });

  it('a snapshot loaded before the completion does not revive the turn', () => {
    let state = fastTurn();
    state = conversationReducer(state, {
      type: 'loaded', conversationId: 'ath_1', detail: { conversation: thread('ath_1', { activeTurnId: 't1' }), trackedWork: [] }, messages: [], hasMore: false,
    });
    expect(state.turnActive).toBe(false);
    expect(state.streaming).toBeNull();
  });

  it('a later turn still becomes active from the send response', () => {
    let state = fastTurn();
    state = conversationReducer(state, { type: 'confirmUser', localId: 'local-1', messageId: 'amg_1', turnId: 't1' });
    state = conversationReducer(state, { type: 'optimisticUser', message: msg('local-2', 3, { role: 'User', contentText: 'again', isLocal: true }) });
    state = conversationReducer(state, { type: 'confirmUser', localId: 'local-2', messageId: 'amg_3', turnId: 't2' });
    expect(state.turnActive).toBe(true);
    expect(state.streaming?.turnId).toBe('t2');
  });

  it('remembers a bounded number of finished turns', () => {
    let state = loaded();
    for (let i = 0; i < CLOSED_TURN_LIMIT + 5; i++) {
      state = conversationReducer(state, { type: 'event', event: ev('turn.changed', { conversationId: 'ath_1', turnId: `t${i}`, state: 'completed' }) });
    }
    expect(state.closedTurnIds).toHaveLength(CLOSED_TURN_LIMIT);
    expect(state.closedTurnIds[CLOSED_TURN_LIMIT - 1]).toBe(`t${CLOSED_TURN_LIMIT + 4}`);
  });
});

describe('ask.turn state parsing', () => {
  it('maps wire states to the typed union', () => {
    expect(parseTurnState(null)).toBe('started');
    expect(parseTurnState('Completed')).toBe('completed');
    expect(parseTurnState('failed')).toBe('failed');
    expect(parseTurnState('cancelled')).toBe('cancelled');
    expect(parseTurnState('something-new')).toBe('completed');
  });
});

describe('restoring a running turn after navigating away and back', () => {
  const progress = {
    turnId: 'turn_1',
    messageId: 'amg_2',
    text: 'Two of four ',
    thinkingText: 'Checking.',
    toolCalls: [
      { id: 'atc_1', callId: 'c1', toolName: 'mcp__armada__status', argumentsText: '{"verbose":true}', resultText: '{"health":"ok"}', ok: true, elapsedMs: 12 },
      { id: 'atc_2', callId: 'c2', toolName: 'mcp__armada__enumerate', argumentsText: '{"entityType":"voyage"}', resultText: null, ok: null },
    ],
  };
  const reserved = [msg('amg_1', 1, { role: 'User', contentText: 'How is it going?' }), msg('amg_2', 2, { contentText: '' })];

  it('hydrates the stream (text, thinking, tool calls with details) from the detail snapshot', () => {
    const s = loaded(reserved, { conversation: thread('ath_1', { activeTurnId: 'turn_1' }), activeTurn: progress });
    expect(s.turnActive).toBe(true);
    expect(s.streaming).toMatchObject({ turnId: 'turn_1', text: 'Two of four ', thinking: 'Checking.', finished: false });
    expect(s.streaming?.tools).toEqual([
      { id: 'c1', name: 'mcp__armada__status', status: 'success', arguments: '{"verbose":true}', result: '{"health":"ok"}', elapsedMs: 12 },
      { id: 'c2', name: 'mcp__armada__enumerate', status: 'running', arguments: '{"entityType":"voyage"}', result: null, elapsedMs: null },
    ]);
  });

  it('merges socket events that arrived while the page loaded without duplicating cards or text', () => {
    // The page subscribed before the snapshot was taken: the socket delivered the tail of the text and the second call's
    // completion; the snapshot already holds part of that tail.
    let s = conversationReducer(initialConversation('ath_1'), { type: 'event', event: ev('conversation.chunk', { conversationId: 'ath_1', turnId: 'turn_1', delta: 'four ' }) });
    s = conversationReducer(s, { type: 'event', event: ev('conversation.chunk', { conversationId: 'ath_1', turnId: 'turn_1', delta: 'missions are done.' }) });
    s = conversationReducer(s, { type: 'event', event: ev('conversation.tool', { conversationId: 'ath_1', turnId: 'turn_1', phase: 'completed', id: 'c2', name: 'mcp__armada__enumerate', ok: true, result: '[]', elapsedMs: 30 }) });
    s = conversationReducer(s, { type: 'event', event: ev('conversation.tool', { conversationId: 'ath_1', turnId: 'turn_1', phase: 'started', id: 'c1', name: 'mcp__armada__status' }) });
    s = conversationReducer(s, {
      type: 'loaded', conversationId: 'ath_1', detail: { conversation: thread('ath_1', { activeTurnId: 'turn_1' }), trackedWork: [], pendingProposals: [], activeTurn: progress }, messages: reserved, hasMore: false,
    });
    expect(s.streaming?.text).toBe('Two of four missions are done.');
    expect(s.streaming?.tools.map((t) => [t.id, t.status, t.result ?? null])).toEqual([['c1', 'success', '{"health":"ok"}'], ['c2', 'success', '[]']]);
    expect(s.streaming?.tools[1].arguments).toBe('{"entityType":"voyage"}');
  });

  it('does not restore the stream once the reply is persisted, so the cards are not shown twice', () => {
    const filled = [reserved[0], msg('amg_2', 2, { contentText: 'Done.', toolCalls: progress.toolCalls })];
    const s = loaded(filled, { conversation: thread('ath_1', { activeTurnId: 'turn_1' }), activeTurn: progress });
    expect(s.streaming).toMatchObject({ turnId: 'turn_1', text: '', tools: [] });
  });

  it('ignores a snapshot for another turn, a finished turn, or a missing one', () => {
    expect(loaded(reserved, { conversation: thread('ath_1', { activeTurnId: 'turn_2' }), activeTurn: progress }).streaming).toMatchObject({ turnId: 'turn_2', text: '', tools: [] });
    expect(loaded(reserved, { conversation: thread('ath_1', { activeTurnId: null }), activeTurn: progress }).streaming).toBeNull();
    expect(loaded(reserved, { conversation: thread('ath_1', { activeTurnId: 'turn_1' }) }).streaming).toMatchObject({ turnId: 'turn_1', text: '', tools: [] });
    expect(loaded(reserved, { conversation: thread('ath_1', { activeTurnId: 'turn_1' }), activeTurn: { turnId: 'turn_1' } }).streaming).toMatchObject({ turnId: 'turn_1', text: '', thinking: '', tools: [] });
    let closed = conversationReducer(initialConversation('ath_1'), { type: 'event', event: ev('turn.changed', { conversationId: 'ath_1', turnId: 'turn_1', state: 'completed' }) });
    closed = conversationReducer(closed, { type: 'loaded', conversationId: 'ath_1', detail: { conversation: thread('ath_1', { activeTurnId: 'turn_1' }), activeTurn: progress }, messages: reserved, hasMore: false });
    expect(closed.streaming).toBeNull();
  });

  it('hands the restored stream over to the persisted reply when the turn completes', () => {
    let s = loaded(reserved, { conversation: thread('ath_1', { activeTurnId: 'turn_1' }), activeTurn: progress });
    s = conversationReducer(s, { type: 'event', event: ev('conversation.message', { conversationId: 'ath_1', message: msg('amg_2', 2, { contentText: 'Two of four missions are done.', toolCalls: progress.toolCalls }) }) });
    s = conversationReducer(s, { type: 'event', event: ev('turn.changed', { conversationId: 'ath_1', turnId: 'turn_1', state: 'completed', messageId: 'amg_2' }) });
    expect(s.streaming).toBeNull();
    expect(s.messages.find((m) => m.id === 'amg_2')?.toolCalls).toHaveLength(2);
  });

  it('mergeStreamText joins a snapshot with overlapping, contained, older, or newer socket text', () => {
    expect(mergeStreamText('abc', '')).toBe('abc');
    expect(mergeStreamText('', 'xyz')).toBe('xyz');
    expect(mergeStreamText('Two of four ', 'four missions')).toBe('Two of four missions');
    expect(mergeStreamText('Two of four missions', 'four ')).toBe('Two of four missions');
    expect(mergeStreamText('Two of four missions', 'Two of')).toBe('Two of four missions');
    expect(mergeStreamText('Two of', 'Two of four')).toBe('Two of four');
    expect(mergeStreamText('Two of four', ' done')).toBe('Two of four done');
  });

  it('mergeStreamTools never turns a finished call back to running', () => {
    const merged = mergeStreamTools(
      [{ id: 'c1', name: 'status', status: 'success', arguments: '{}', result: 'ok', elapsedMs: 5 }],
      [{ id: 'c1', name: 'status', status: 'running', arguments: null }, { id: 'c3', name: 'other', status: 'running' }],
    );
    expect(merged).toEqual([
      { id: 'c1', name: 'status', status: 'success', arguments: '{}', result: 'ok', elapsedMs: 5 },
      { id: 'c3', name: 'other', status: 'running' },
    ]);
  });

  it('shows a message sent during a turn as queued until the next turn takes it', () => {
    let s = conversationReducer(initialConversation('ath_1'), { type: 'event', event: { type: 'turn.changed', conversationId: 'ath_1', turnId: 'trn_1', state: 'started', messageId: null, error: null } });
    const message: ConversationMessage = { id: 'local-1', conversationId: 'ath_1', sequence: 5, role: 'User', kind: 'Text', contentText: 'and this', createdUtc: '2026-01-01T00:00:00Z', isLocal: true };
    s = conversationReducer(s, { type: 'optimisticUser', message });
    s = conversationReducer(s, { type: 'confirmUser', localId: 'local-1', messageId: 'amg_5', turnId: null, queued: true });
    expect(s.queuedMessageIds).toEqual(['amg_5']);
    expect(s.streaming?.turnId).toBe('trn_1');
    s = conversationReducer(s, { type: 'event', event: { type: 'employee.inbox.changed', conversationId: 'ath_1', queuedMessageIds: ['amg_5'], waitDetail: 'Frozen: end of month' } });
    expect(s.waitDetail).toBe('Frozen: end of month');
    s = conversationReducer(s, { type: 'event', event: { type: 'employee.inbox.changed', conversationId: 'ath_1', queuedMessageIds: [], waitDetail: null } });
    expect(s.queuedMessageIds).toEqual([]);
    expect(s.waitDetail).toBeNull();
  });

  it('keeps the running turn when a message could not be sent', () => {
    let s = conversationReducer(initialConversation('ath_1'), { type: 'event', event: { type: 'turn.changed', conversationId: 'ath_1', turnId: 'trn_1', state: 'started', messageId: null, error: null } });
    s = conversationReducer(s, { type: 'dropOptimistic', localId: 'local-1' });
    expect(s.turnActive).toBe(true);
  });
});
