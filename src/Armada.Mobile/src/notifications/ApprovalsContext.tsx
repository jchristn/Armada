import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { AppState } from 'react-native';
import { getInbox } from 'armada-ai-client';
import {
  INBOX_POLL_INTERVAL_MS,
  shouldRefreshInboxOnSocket,
  summarizeInbox,
  type InboxCountState,
} from '@dashboard/lib/inboxSummary';
import type { InboxItem } from 'armada-ai-client/types/models';
import { inboxItemTitle } from '@dashboard/lib/deploymentApprovalLabel';
import { isFeedbackKind } from '@dashboard/lib/feedbackWords';
import { getOpenAskThread } from '../ask/openThread';
import { approvalKey, newApprovalItems } from '../approvals/approvalToasts';
import { useDecisionLedger, type DecisionLedger } from '../approvals/useDecisionLedger';
import { useAuth } from '../auth/AuthContext';
import { useLocale } from '../i18n/LocaleContext';
import { useSocket } from '../socket/SocketContext';
import { useNotifications } from './NotificationContext';

export interface ApprovalsState extends InboxCountState, Omit<DecisionLedger, 'noteGone'> {
  refresh: () => Promise<void>;
  /** False until the items were read once since sign-in, so an empty list is not mistaken for an empty inbox. */
  loaded: boolean;
}

const ApprovalsContext = createContext<ApprovalsState | null>(null);

/**
 * Needs You: the same items and count the dashboard sidebar shows (shared lib/inboxSummary), polled on
 * the dashboard's interval while the app is in the foreground and refreshed (throttled) on WebSocket activity and
 * on every reconnect or return to the foreground. A new item that waits on a decision raises an in-app toast that opens
 * the screen. Every answer goes through the decision ledger, which says whether it was sent, waits, failed, or came second.
 */
export function ApprovalsProvider({ children, enabled }: { children: ReactNode; enabled: boolean }) {
  const { subscribe, reconnectCount } = useSocket();
  const { pushToast } = useNotifications();
  const { t } = useLocale();
  const { user } = useAuth();
  const [items, setItems] = useState<InboxItem[]>([]);
  const [loaded, setLoaded] = useState(false);
  const lastLoadRef = useRef(0);
  const seenRef = useRef<Map<string, InboxItem> | null>(null);
  const tRef = useRef(t);
  // Read through refs so a new toast (which re-renders the notification provider) does not restart the poll.
  const pushToastRef = useRef(pushToast);
  useEffect(() => { tRef.current = t; pushToastRef.current = pushToast; }, [t, pushToast]);

  const loadRef = useRef<() => Promise<void>>(() => Promise.resolve());
  const ledger = useDecisionLedger({
    enabled,
    userId: user?.user?.id ?? null,
    reconnectCount,
    toast: useCallback((severity, message, path) => pushToastRef.current(severity, message, path), []),
    onSettled: useCallback(() => { void loadRef.current(); }, []),
  });
  const { noteGone } = ledger;

  const load = useCallback((): Promise<void> => getInbox()
    .then((result) => {
      lastLoadRef.current = Date.now();
      const list = Array.isArray(result) ? result : [];
      const before = seenRef.current;
      for (const item of newApprovalItems(before ? new Set(before.keys()) : null, list, getOpenAskThread())) {
        const title = inboxItemTitle(tRef.current, item);
        const asks = isFeedbackKind(item.kind);
        pushToastRef.current(item.severity === 'Critical' ? 'error' : 'warning', asks ? title : tRef.current('Approval needed: {{title}}', { title }), asks && item.id ? `/inbox?item=${encodeURIComponent(item.id)}` : '/inbox');
      }
      seenRef.current = new Map(list.map((item) => [approvalKey(item), item]));
      const now = seenRef.current;
      if (before) noteGone([...before.values()].filter((item) => !now.has(approvalKey(item))));
      setItems(list);
      setLoaded(true);
    })
    .catch(() => {
      // Best-effort: a failed poll leaves the last known count in place.
    }), [noteGone]);
  useEffect(() => { loadRef.current = load; }, [load]);

  useEffect(() => {
    if (!enabled) { seenRef.current = null; return undefined; }
    void load();
    const timer = setInterval(() => {
      if (AppState.currentState === 'active') void load();
    }, INBOX_POLL_INTERVAL_MS);
    return () => clearInterval(timer);
  }, [enabled, load, reconnectCount]);

  useEffect(() => {
    if (!enabled) return undefined;
    return subscribe(() => {
      if (shouldRefreshInboxOnSocket(lastLoadRef.current, Date.now())) void load();
    });
  }, [enabled, subscribe, load]);

  // Signed out: nothing is counted (the last session's items are not shown).
  const { decisions, decisionFor, decide, retryDecision, dismissDecision, noteHidden } = ledger;
  const value = useMemo<ApprovalsState>(() => ({
    ...summarizeInbox(enabled ? items : []), loaded: enabled && loaded, refresh: load, decisions, decisionFor, decide, retryDecision, dismissDecision, noteHidden,
  }), [enabled, items, loaded, load, decisions, decisionFor, decide, retryDecision, dismissDecision, noteHidden]);
  return <ApprovalsContext.Provider value={value}>{children}</ApprovalsContext.Provider>;
}

export function useApprovals(): ApprovalsState {
  const ctx = useContext(ApprovalsContext);
  if (!ctx) throw new Error('useApprovals must be used within ApprovalsProvider');
  return ctx;
}
