import { act, renderHook, waitFor } from '@testing-library/react';
import type { Conversation, EnumerationResult, WebSocketMessage } from 'armada-ai-client/types/models';

const enumerateConversations = vi.fn();
let socketHandler: ((msg: WebSocketMessage) => void) | null = null;

vi.mock('armada-ai-client', async (importOriginal) => ({
  ...(await importOriginal<typeof import('armada-ai-client')>()),
  enumerateConversations: (...args: unknown[]) => enumerateConversations(...args),
}));

vi.mock('../context/WebSocketContext', () => ({
  useWebSocket: () => ({
    subscribe: (handler: (msg: WebSocketMessage) => void) => {
      socketHandler = handler;
      return () => { socketHandler = null; };
    },
  }),
}));

import { countUnreadAskThreads, useAskUnreadCount } from './useAskUnreadCount';

function thread(id: string, unreadCount?: number, archived = false): Conversation {
  return { id, archived, ...(unreadCount === undefined ? {} : { unreadCount }) } as Conversation;
}

function page(objects: Conversation[], continuationToken?: string): EnumerationResult<Conversation> {
  return { success: true, totalRecords: objects.length, objects, totalMs: 1, continuationToken };
}

describe('countUnreadAskThreads', () => {
  it('counts conversations, not messages, and ignores 0, undefined and archived threads', () => {
    expect(countUnreadAskThreads([
      thread('a', 5),
      thread('b', 1),
      thread('c', 0),
      thread('d'),
      thread('e', 3, true),
    ])).toBe(2);
  });

  it('returns 0 for missing input', () => {
    expect(countUnreadAskThreads(undefined)).toBe(0);
    expect(countUnreadAskThreads(null)).toBe(0);
    expect(countUnreadAskThreads([])).toBe(0);
  });
});

describe('useAskUnreadCount', () => {
  beforeEach(() => {
    enumerateConversations.mockReset();
    socketHandler = null;
  });

  it('counts threads with unreadCount > 0 from the non-archived thread list', async () => {
    enumerateConversations.mockResolvedValue(page([thread('a', 2), thread('b', 0), thread('c'), thread('d', 7)]));
    const { result } = renderHook(() => useAskUnreadCount());
    await waitFor(() => expect(result.current).toBe(2));
    expect(enumerateConversations).toHaveBeenCalledWith({ maxResults: 100, includeArchived: false });
  });

  it('reads every page of the thread list', async () => {
    enumerateConversations
      .mockResolvedValueOnce(page([thread('a', 1)], 'page_2'))
      .mockResolvedValueOnce(page([thread('b', 4), thread('c', 0)]));
    const { result } = renderHook(() => useAskUnreadCount());
    await waitFor(() => expect(result.current).toBe(2));
    expect(enumerateConversations).toHaveBeenCalledTimes(2);
    expect(enumerateConversations).toHaveBeenLastCalledWith({ maxResults: 100, continuationToken: 'page_2', includeArchived: false });
  });

  it('returns 0 when the API fails', async () => {
    enumerateConversations.mockResolvedValueOnce(page([thread('a', 1)]));
    const { result } = renderHook(() => useAskUnreadCount());
    await waitFor(() => expect(result.current).toBe(1));

    enumerateConversations.mockRejectedValue(new Error('boom'));
    await act(async () => {
      socketHandler?.({ type: 'conversation.changed', data: { conversationId: 'a', conversation: { id: 'a', unreadCount: 0 } } } as WebSocketMessage);
      await new Promise((resolve) => setTimeout(resolve, 600));
    });
    expect(result.current).toBe(0);
  });

  it('returns 0 when the first load fails', async () => {
    enumerateConversations.mockRejectedValue(new Error('offline'));
    const { result } = renderHook(() => useAskUnreadCount());
    await waitFor(() => expect(enumerateConversations).toHaveBeenCalled());
    expect(result.current).toBe(0);
  });

  it('treats an empty or malformed result as 0', async () => {
    enumerateConversations.mockResolvedValue({} as EnumerationResult<Conversation>);
    const { result } = renderHook(() => useAskUnreadCount());
    await waitFor(() => expect(enumerateConversations).toHaveBeenCalled());
    expect(result.current).toBe(0);
  });

  it('refreshes after an Ask thread event and ignores unrelated events', async () => {
    enumerateConversations.mockResolvedValue(page([]));
    const { result } = renderHook(() => useAskUnreadCount());
    await waitFor(() => expect(enumerateConversations).toHaveBeenCalledTimes(1));

    await act(async () => {
      socketHandler?.({ type: 'mission.changed', data: { id: 'msn_1' } } as WebSocketMessage);
      await new Promise((resolve) => setTimeout(resolve, 600));
    });
    expect(enumerateConversations).toHaveBeenCalledTimes(1);

    enumerateConversations.mockResolvedValue(page([thread('a', 3)]));
    await act(async () => {
      socketHandler?.({ type: 'conversation.changed', data: { conversationId: 'a', conversation: { id: 'a', unreadCount: 3 } } } as WebSocketMessage);
      await new Promise((resolve) => setTimeout(resolve, 600));
    });
    await waitFor(() => expect(result.current).toBe(1));
    expect(enumerateConversations).toHaveBeenCalledTimes(2);
  });
});
