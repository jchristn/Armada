import { inboxItemHref } from '@dashboard/lib/conversationQuestions';
import type { Translate } from '@dashboard/lib/deploymentApprovalLabel';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { serverWords, type ServerWords } from '@dashboard/lib/serverWords';
import { appPathFromLink, isRootLink } from '../navigation/deepLinks';
import { matchRoute } from '../navigation/routeMatch';
import { LEGACY_PUSH_KINDS } from '../contract/legacy/push';
import { pushCategories, type PushCategory } from './types';

/**
 * Validation of what arrives in a push. A push payload is outside input (anyone holding the Expo token could send
 * one when the Expo project has no access token), so nothing from it is trusted: the link must map to a known app
 * route, ids must look like Armada ids, and only the kinds the server sends are acted on.
 */

/** iOS category id the server sets on actionable pushes; registered with Approve and Deny actions. */
export const APPROVE_DENY_CATEGORY = 'armada_approve_deny';
export const ACTION_APPROVE = 'armada.approve';
export const ACTION_DENY = 'armada.deny';

/** data.kind values: every kind of inbox item, and what happens without waiting for the person (PushNotificationKinds). */
export const PUSH_KINDS = [
  ...Object.values(INBOX_KINDS),
  'voyage_finished',
  // A mission moved up to the next captain on its employee's tier-up ladder, and a mission whose recovery policy ran out
  // (resumes, repairs, and tier-ups spent). Both open the mission; never Approve / Deny.
  'tiered_up',
  'recovery_exhausted',
  // A runtime login signed out or expired, or its automatic renewal failed twice (1.6.0, push category RuntimeLogin).
  // Both open the login; never Approve / Deny.
  'login_signed_out',
  'login_renewal_failed',
  // A brief opens as a page; a standing order that Armada paused opens the order. A wake that ended in Attention is an
  // inbox kind (wake_attention). None carry Approve / Deny: the order is answered on its card.
  'brief',
  'standing_order_paused',
  // A release was published, or failed or stopped until a person acts. Both open the release. Its approval is an inbox kind
  // and is never answered from the notification: it needs the number, the changes and the person's own check.
  'release_published',
  'release_failed',
  // Silent: another device answered the item, so what this one shows for it is taken away (PushContext).
  'withdrawn',
  'test',
] as const;

export type PushKind = (typeof PUSH_KINDS)[number];

/** Kinds that carry Approve / Deny. */
export const ACTIONABLE_KINDS: readonly PushKind[] = ['proposal', 'cli_permission'];

/** App-only screens a link may open besides the dashboard routes (same list as app/+native-intent.tsx). */
export const APP_ONLY_ROUTES = ['/approvals', '/inbox', '/notification-center', '/more', '/preferences', '/profiles'];

export interface PushPayload {
  kind: PushKind;
  /** Validated app path to open, or null when the link was missing or not acceptable. */
  path: string | null;
  entityId: string | null;
  conversationId: string | null;
  deviceId: string | null;
  category: PushCategory | 'Test' | null;
  /** The notification's body as a catalog key with its values, for wording it in the app's language. */
  words?: ServerWords;
}

/**
 * The catalog key and values of a push, or null. Outside input like the rest of the payload: the key is only ever
 * looked up, and the values are shown as plain text, so both are limited to short strings.
 */
function parseWords(key: unknown, params: unknown): ServerWords | null {
  if (typeof key !== 'string' || !key || key.length > 400) return null;
  const values: Record<string, string> = {};
  if (params && typeof params === 'object' && !Array.isArray(params)) {
    for (const [name, value] of Object.entries(params).slice(0, 16)) {
      if (typeof value === 'string') values[name] = value.slice(0, 400);
    }
  }
  return { key, params: values };
}

/** The notification's sentence in the app's language, or null for a push from an older server. */
export function pushText(t: Translate, payload: PushPayload): string | null {
  return payload.words?.key ? serverWords(t, payload.words, payload.words.key) : null;
}

// Prefix, underscore, then the PrettyId body, which itself may contain '_' and '-' (for example pdv_muyliuwq_Fg2p67toB2W).
const ID_PATTERN = /^[a-z]{2,4}_[A-Za-z0-9_-]{1,96}$/;

function idOrNull(value: unknown, prefix?: string): string | null {
  if (typeof value !== 'string' || !ID_PATTERN.test(value)) return null;
  if (prefix && !value.startsWith(`${prefix}_`)) return null;
  return value;
}

/**
 * Map a link from a push to an app path, or null when it is unsafe, names no known screen, or names no page at all
 * (a test push links to "/": it just opens the app).
 */
export function appPathForPushLink(link: unknown): string | null {
  if (typeof link !== 'string' || link.length > 2048 || /[\u0000-\u001f\u007f]/.test(link) || isRootLink(link)) return null;
  try {
    const mapped = appPathFromLink(link);
    if (!mapped) return null;
    const pathOnly = mapped.split(/[?#]/)[0];
    if (!matchRoute(pathOnly) && !APP_ONLY_ROUTES.includes(pathOnly)) return null;
    return mapped;
  } catch {
    // Never let a malformed link (for example bad percent-encoding) drop the whole push: it just opens the app.
    return null;
  }
}

/** Parse a notification's data object; null when it is not an Armada push. */
export function parsePushData(data: unknown): PushPayload | null {
  if (!data || typeof data !== 'object' || Array.isArray(data)) return null;
  const record = data as Record<string, unknown>;
  const kind = typeof record.kind === 'string' ? LEGACY_PUSH_KINDS[record.kind] ?? record.kind : null;
  if (typeof kind !== 'string' || !(PUSH_KINDS as readonly string[]).includes(kind)) return null;
  const words = parseWords(record.messageKey, record.messageParams);
  const path = appPathForPushLink(record.url);
  const entityId = idOrNull(record.entityId);
  const category = record.category === 'Test' ? 'Test' : pushCategories([record.category])[0] ?? null;
  return {
    kind: kind as PushKind,
    // Questions open their conversation at the card.
    path: path && !path.includes('?') ? inboxItemHref({ kind, entityId, href: path }) : path,
    entityId,
    conversationId: idOrNull(record.conversationId ?? record.threadId, 'ath'),
    deviceId: idOrNull(record.deviceId, 'pdv'),
    category,
    ...(words ? { words } : {}),
  };
}

export type PushResponseAction = 'open' | 'approve' | 'deny';

/** Which action a notification response asks for; unknown action identifiers are treated as a plain open. */
export function responseAction(actionIdentifier: string | null | undefined): PushResponseAction {
  if (actionIdentifier === ACTION_APPROVE) return 'approve';
  if (actionIdentifier === ACTION_DENY) return 'deny';
  return 'open';
}

/** True when Approve / Deny can be performed for this payload (the right kind and the ids the routes need). */
export function canAct(payload: PushPayload): boolean {
  if (payload.kind === 'proposal') return !!payload.entityId && payload.entityId.startsWith('aap_');
  if (payload.kind === 'cli_permission') return !!payload.entityId && payload.entityId.startsWith('cpr_');
  return false;
}
