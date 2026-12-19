import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import type { InboxItem } from 'armada-ai-client/types/models';
import type { ShownNotification } from './nativeAdapter';
import type { PushPayload } from './payload';

/** A notification younger than this may be ahead of the list of items, so it stays. */
export const SETTLE_MS = 60 * 1000;

const NEEDS_A_PERSON = new Set<string>(Object.values(INBOX_KINDS));

/** Pure: whether a withdrawal is about this notification: the same item, sent to the same device. */
export function isWithdrawnBy(shown: PushPayload | null, withdrawal: PushPayload): boolean {
  return !!shown?.entityId && shown.entityId === withdrawal.entityId && shown.deviceId === withdrawal.deviceId;
}

/**
 * Pure: whether a notification is about an item that no longer needs the person: it came for this device, its kind is
 * one of Needs You, it is not brand new, and the items that were just read do not hold it.
 */
export function isSettled(shown: ShownNotification, payload: PushPayload | null, deviceId: string, items: readonly Pick<InboxItem, 'id' | 'entityId' | 'href'>[], nowMs: number): boolean {
  if (!payload?.entityId || payload.deviceId !== deviceId || !NEEDS_A_PERSON.has(payload.kind)) return false;
  if (nowMs - shown.shownAt < SETTLE_MS) return false;
  return !items.some((item) => item.id === payload.entityId || item.entityId === payload.entityId || (!!item.href && item.href === payload.path));
}
