import { useCallback, useEffect, useRef, useState } from 'react';
import { enumerateConversations } from 'armada-ai-client';
import { readPages } from 'armada-ai-client/paging';
import type { Conversation } from 'armada-ai-client/types/models';
import { useWebSocket } from '../context/WebSocketContext';
import { parseAskEvent } from './askEvents';
import { INBOX_POLL_INTERVAL_MS } from './inboxSummary';

/** The enumerate route caps page size at 100. */
const ASK_UNREAD_PAGE_SIZE = 100;

/** Upper bound on pages read per refresh, so a huge history cannot turn one poll into a long crawl. */
const ASK_UNREAD_MAX_PAGES = 10;

/** Delay that coalesces a burst of Ask socket events into one refresh. */
export const ASK_UNREAD_SOCKET_DEBOUNCE_MS = 500;

/** Number of non-archived conversations with at least one unread message. */
export function countUnreadAskThreads(threads: readonly Conversation[] | null | undefined): number {
  if (!Array.isArray(threads)) return 0;
  return threads.filter((thread) => !!thread && !thread.archived && (thread.unreadCount ?? 0) > 0).length;
}

/** Read every non-archived Ask thread page and count the conversations with unread messages. */
export async function loadAskUnreadCount(): Promise<number> {
  const pages = await readPages((page) => enumerateConversations({ ...page, includeArchived: false }), { maxResults: ASK_UNREAD_PAGE_SIZE, maxPages: ASK_UNREAD_MAX_PAGES });
  return countUnreadAskThreads(pages.flatMap((page) => (Array.isArray(page?.objects) ? page.objects : [])));
}

/**
 * Live count of Ask Armada conversations with unread messages, for the sidebar badge. Polls the thread list on
 * the same interval as the Needs You badge and refreshes shortly after Ask thread, message or turn events arrive.
 * A failed load reports 0.
 */
export function useAskUnreadCount(): number {
  const { subscribe } = useWebSocket();
  const [count, setCount] = useState(0);
  const debounceRef = useRef<number | null>(null);

  const load = useCallback(async () => {
    try {
      setCount(await loadAskUnreadCount());
    } catch {
      setCount(0);
    }
  }, []);

  useEffect(() => {
    void load();
    const timer = window.setInterval(() => { void load(); }, INBOX_POLL_INTERVAL_MS);
    return () => window.clearInterval(timer);
  }, [load]);

  useEffect(() => {
    const unsubscribe = subscribe((msg) => {
      const event = parseAskEvent(msg);
      if (!event || (event.type !== 'conversation.changed' && event.type !== 'conversation.message' && event.type !== 'turn.changed')) return;
      if (debounceRef.current !== null) return;
      debounceRef.current = window.setTimeout(() => {
        debounceRef.current = null;
        void load();
      }, ASK_UNREAD_SOCKET_DEBOUNCE_MS);
    });
    return () => {
      unsubscribe();
      if (debounceRef.current !== null) {
        window.clearTimeout(debounceRef.current);
        debounceRef.current = null;
      }
    };
  }, [subscribe, load]);

  return count;
}
