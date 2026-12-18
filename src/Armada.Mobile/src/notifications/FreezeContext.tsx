import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { AppState } from 'react-native';
import { enumerateFreezes } from 'armada-ai-client';
import type { Freeze, WebSocketMessage } from 'armada-ai-client/types/models';
import { FREEZE_EVENT_PREFIX } from '@dashboard/lib/freezes';
import { INBOX_POLL_INTERVAL_MS } from '@dashboard/lib/inboxSummary';
import { useSocket } from '../socket/SocketContext';

export interface ActiveFreezes {
  /** How many freezes hold work back now. */
  total: number;
  /** The freeze, when there is exactly one. */
  only: Freeze | null;
}

const NONE: ActiveFreezes = { total: 0, only: null };
const FreezeContext = createContext<ActiveFreezes>(NONE);

/** Whether work is frozen, read once for every screen: polled like the inbox, and again on every freeze event and reconnect. */
export function FreezeProvider({ enabled, children }: { enabled: boolean; children: ReactNode }) {
  const { subscribe, reconnectCount } = useSocket();
  const [active, setActive] = useState<ActiveFreezes>(NONE);

  // A failed read keeps what was known: the banner must not disappear while work is still held.
  const load = useCallback(() => {
    enumerateFreezes({ status: 'Active', maxResults: 1 })
      .then((page) => setActive({ total: page?.totalRecords ?? 0, only: page?.totalRecords === 1 ? page.objects[0] ?? null : null }))
      .catch(() => { /* the next event or poll reads it again */ });
  }, []);

  useEffect(() => {
    if (!enabled) return undefined;
    load();
    const timer = setInterval(() => { if (AppState.currentState === 'active') load(); }, INBOX_POLL_INTERVAL_MS);
    const unsubscribe = subscribe((msg: WebSocketMessage) => { if (typeof msg.type === 'string' && msg.type.startsWith(FREEZE_EVENT_PREFIX)) load(); });
    return () => { clearInterval(timer); unsubscribe(); };
  }, [enabled, load, subscribe, reconnectCount]);

  const value = useMemo(() => (enabled ? active : NONE), [enabled, active]);
  return <FreezeContext.Provider value={value}>{children}</FreezeContext.Provider>;
}

export function useActiveFreezes(): ActiveFreezes {
  return useContext(FreezeContext);
}
