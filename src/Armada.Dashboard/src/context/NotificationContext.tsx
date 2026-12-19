import { createContext, useContext, useState, useCallback, useEffect, useRef, type ReactNode } from 'react';
import { useWebSocket } from './WebSocketContext';
import { useLocale } from './LocaleContext';
import type { WebSocketMessage } from 'armada-ai-client/types/models';
import { raisesToast, type Severity } from '../lib/notificationSeverity';
import {
  MAX_NOTIFICATIONS,
  TOAST_TIMEOUT_MS,
  buildEntityNotification,
  entityChangeDedupe,
  entityChangeFromMessage,
  loginNotificationDedupe,
  loginNotificationFromMessage,
  newNotificationId,
  prependNotification,
  type Notification,
} from '../lib/notificationEvents';

// ── Types ──

export type { Severity, Notification };

export interface Toast {
  id: number;
  severity: Severity;
  message: string;
  onClick?: () => void;
  /** Optional in-app link shown in the toast, for example "View results" of a started evaluation. */
  link?: ToastLink;
}

export interface ToastLink {
  label: string;
  to: string;
}

interface NotificationState {
  notifications: Notification[];
  unreadCount: number;
  toasts: Toast[];
  markRead: (id: string) => void;
  markAllRead: () => void;
  clearHistory: () => void;
  dismissToast: (id: number) => void;
  pushToast: (severity: Severity, message: string, link?: ToastLink) => void;
}

const NotificationContext = createContext<NotificationState | null>(null);

// ── localStorage keys ──

const STORAGE_KEY = 'armada_notifications';

function loadStoredNotifications(): Notification[] {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (raw) return JSON.parse(raw) as Notification[];
  } catch {
    // ignore
  }
  return [];
}

function saveNotifications(notifications: Notification[]) {
  try {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(notifications.slice(0, MAX_NOTIFICATIONS)));
  } catch {
    // ignore
  }
}

/** The event time when that string is a usable time. Otherwise the browser time. */
function notificationTimestamp(timestamp: string | undefined): string {
  if (typeof timestamp === 'string') {
    const trimmed = timestamp.trim();
    if (trimmed.length > 0 && !Number.isNaN(Date.parse(trimmed))) return trimmed;
  }
  return new Date().toISOString();
}

// ── Provider ──

export function NotificationProvider({ children }: { children: ReactNode }) {
  const { subscribe } = useWebSocket();
  const { t } = useLocale();

  const [notifications, setNotifications] = useState<Notification[]>(loadStoredNotifications);
  const [toasts, setToasts] = useState<Toast[]>([]);
  const toastCounterRef = useRef(0);
  // Track last-seen states to avoid duplicate notifications for the same state
  const lastSeenRef = useRef<Map<string, string>>(new Map());

  // Persist notifications to localStorage whenever they change
  useEffect(() => {
    saveNotifications(notifications);
  }, [notifications]);

  const unreadCount = notifications.filter(n => !n.read).length;

  // ── Subscribe to WebSocket state-change messages; each new state raises a notification, and a toast when it concerns a person ──

  useEffect(() => {
    const unsubscribe = subscribe((msg: WebSocketMessage) => {
      const loginNotification = loginNotificationFromMessage(msg, t, newNotificationId(), notificationTimestamp(msg.timestamp));
      if (loginNotification) {
        const { key, seen } = loginNotificationDedupe(loginNotification, msg);
        if (lastSeenRef.current.get(key) === seen) return;
        lastSeenRef.current.set(key, seen);
        setNotifications(prev => prependNotification(prev, loginNotification));
        const loginToastId = ++toastCounterRef.current;
        setToasts(prev => [...prev, { id: loginToastId, severity: loginNotification.severity, message: loginNotification.message }]);
        setTimeout(() => setToasts(prev => prev.filter(t => t.id !== loginToastId)), TOAST_TIMEOUT_MS);
        return;
      }
      if (msg.type === 'login.changed') {
        // A login that verifies again clears its dedupe entry so a later sign-out raises a new notification.
        const data = msg.data as { loginId?: string } | undefined;
        if (data?.loginId) lastSeenRef.current.delete(`RuntimeLogin:${data.loginId}:login.changed`);
        return;
      }
      const entry = entityChangeFromMessage(msg, t);
      if (!entry) return;
      const { key, seen } = entityChangeDedupe(entry);
      if (lastSeenRef.current.get(key) === seen) return;
      lastSeenRef.current.set(key, seen);

      const notification = buildEntityNotification(entry, t, newNotificationId(), notificationTimestamp(msg.timestamp));
      setNotifications(prev => prependNotification(prev, notification));

      if (!raisesToast(entry.kind, entry.status, entry.verificationStatus)) return;
      const toastId = ++toastCounterRef.current;
      const toast: Toast = { id: toastId, severity: notification.severity, message: notification.message };
      setToasts(prev => [...prev, toast]);
      setTimeout(() => {
        setToasts(prev => prev.filter(t => t.id !== toastId));
      }, TOAST_TIMEOUT_MS);
    });
    return unsubscribe;
  }, [subscribe, t]);

  // ── Actions ──

  const markRead = useCallback((id: string) => {
    setNotifications(prev => prev.map(n => n.id === id ? { ...n, read: true } : n));
  }, []);

  const markAllRead = useCallback(() => {
    setNotifications(prev => prev.map(n => ({ ...n, read: true })));
  }, []);

  const clearHistory = useCallback(() => {
    setNotifications([]);
    lastSeenRef.current.clear();
  }, []);

  const dismissToast = useCallback((id: number) => {
    setToasts(prev => prev.filter(t => t.id !== id));
  }, []);

  const pushToast = useCallback((severity: Severity, message: string, link?: ToastLink) => {
    const toastId = ++toastCounterRef.current;
    const toast: Toast = link ? { id: toastId, severity, message, link } : { id: toastId, severity, message };
    setToasts(prev => [...prev, toast]);
    setTimeout(() => {
      setToasts(prev => prev.filter(t => t.id !== toastId));
    }, TOAST_TIMEOUT_MS);
  }, []);

  return (
    <NotificationContext.Provider value={{
      notifications,
      unreadCount,
      toasts,
      markRead,
      markAllRead,
      clearHistory,
      dismissToast,
      pushToast,
    }}>
      {children}
    </NotificationContext.Provider>
  );
}

export function useNotifications(): NotificationState {
  const ctx = useContext(NotificationContext);
  if (!ctx) throw new Error('useNotifications must be used within NotificationProvider');
  return ctx;
}

/** The notification state, or null outside a NotificationProvider (components that also render in isolation). */
export function useOptionalNotifications(): NotificationState | null {
  return useContext(NotificationContext);
}
