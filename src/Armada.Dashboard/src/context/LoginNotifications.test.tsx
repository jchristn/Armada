import { describe, expect, it, vi } from 'vitest';
import { act, render } from '@testing-library/react';
import type { WebSocketMessage } from 'armada-ai-client/types/models';
import { NotificationProvider, useNotifications, type Notification } from './NotificationContext';
import { loginNotificationFromMessage } from '../lib/notificationEvents';
import { notificationRoute } from '../lib/routing';

const listeners: Array<(msg: WebSocketMessage) => void> = [];
vi.mock('./WebSocketContext', () => ({
  useWebSocket: () => ({ subscribe: (cb: (msg: WebSocketMessage) => void) => { listeners.push(cb); return () => {}; } }),
}));
const t = (text: string, params?: Record<string, string | number | null | undefined>) =>
  Object.entries(params ?? {}).reduce((acc, [k, v]) => acc.split(`{{${k}}}`).join(String(v)), text);
vi.mock('./LocaleContext', () => ({ useLocale: () => ({ t }) }));

let latest: Notification[] = [];
function Probe() { latest = useNotifications().notifications; return null; }
function emit(msg: unknown) { act(() => { for (const l of listeners) l(msg as WebSocketMessage); }); }
const changed = (status: string) => ({ type: 'login.changed', data: { loginId: 'rlg_1', name: 'personal@example.com', runtime: 'ClaudeCode', kind: 'StatusChanged', status } });

describe('runtime login notifications', () => {
  it('builds a notification for a sign-out, an expiry and a failed renewal, and none for routine changes', () => {
    const out = loginNotificationFromMessage(changed('SignedOut') as WebSocketMessage, t, 'n1', '2026-11-28T00:00:00Z');
    expect(out).toMatchObject({ severity: 'error', title: 'Runtime login signed out', kind: 'RuntimeLogin', entityId: 'rlg_1' });
    expect(out?.message).toBe('Login "personal@example.com" needs to sign in again. Its captains wait until it is verified.');
    expect(loginNotificationFromMessage(changed('Expired') as WebSocketMessage, t, 'n2', '')?.title).toBe('Runtime login expired');
    expect(loginNotificationFromMessage(changed('SignedIn') as WebSocketMessage, t, 'n3', '')).toBeNull();
    const renewal = loginNotificationFromMessage({ type: 'login.renewal_failed', data: { entityId: 'rlg_2', message: 'Renewal failed for work@example.net' } } as WebSocketMessage, t, 'n4', '');
    expect(renewal).toMatchObject({ severity: 'warning', entityId: 'rlg_2', message: 'Renewal failed for work@example.net' });
    expect(loginNotificationFromMessage({ type: 'login.renewal_failed', data: {} } as WebSocketMessage, t, 'n5', '')).toBeNull();
    expect(notificationRoute(out!)).toBe('/captains/logins/rlg_1');
  });

  it('raises one notification per sign-out, and again after the login verifies and signs out later', () => {
    localStorage.clear();
    latest = [];
    render(<NotificationProvider><Probe /></NotificationProvider>);
    emit(changed('SignedOut'));
    emit(changed('SignedOut'));
    expect(latest).toHaveLength(1);
    emit(changed('SignedIn'));
    expect(latest).toHaveLength(1);
    emit(changed('SignedOut'));
    expect(latest).toHaveLength(2);
    emit({ type: 'login.renewal_failed', data: { id: 'evt_1', entityId: 'rlg_1', message: 'Renewal failed twice.' } });
    expect(latest).toHaveLength(3);
    expect(latest[0].severity).toBe('warning');
  });
});
