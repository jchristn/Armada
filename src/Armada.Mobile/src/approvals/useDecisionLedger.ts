import { useCallback, useEffect, useRef, useState } from 'react';
import { AppState } from 'react-native';
import { isApiStatus } from 'armada-ai-client';
import type { InboxItem } from 'armada-ai-client/types/models';
import { inboxItemTitle, type Translate } from '@dashboard/lib/deploymentApprovalLabel';
import { INBOX_KINDS, isApprovalKind } from '@dashboard/lib/inboxKinds';
import { useLocale } from '../i18n/LocaleContext';
import { appPathFromLink } from '../navigation/deepLinks';
import type { Severity } from '../notifications/NotificationContext';
import { answerIsUnknown, decisionKey, elsewhereText, isOpen, readItemState, readPeople, type Decision, type ItemState } from './decisions';

/** Answers kept on screen, newest first. */
const KEPT = 20;

/** How often the app asks again about an answer whose confirmation was lost, besides at every reconnect. */
export const CHECK_INTERVAL_MS = 10000;

/** An answer to give. `done` says what it did ("Approved."). */
export interface DecisionRequest<T> {
  kind: string;
  itemId: string;
  title: string;
  path?: string | null;
  done: string;
  send: () => Promise<T>;
}

export interface DecisionLedger {
  decisions: Decision[];
  decisionFor: (kind: string, itemId: string) => Decision | null;
  /** Give an answer. Resolves with what the Admiral returned, or null when it did not confirm (the ledger says why). */
  decide: <T>(request: DecisionRequest<T>) => Promise<T | null>;
  /** Send a failed answer again. */
  retryDecision: (key: string) => void;
  dismissDecision: (key: string) => void;
  /** Items that left the inbox: says who answered the ones this device did not. */
  noteGone: (items: InboxItem[]) => void;
  /** The person hid an item themselves, so it did not leave because of an answer. */
  noteHidden: (kind: string, itemId: string) => void;
}

/** Who answered first and what, with the time when it is known. */
function saidElsewhere(words: { t: Translate; formatDateTime: (utc: string) => string; userId: string | null }, state: ItemState, people: ReadonlyMap<string, string>): string {
  const text = elsewhereText(words.t, state, words.userId, people);
  return state.atUtc ? `${text} (${words.formatDateTime(state.atUtc)})` : text;
}

/** Every answer given on this device in this session, and what became of it. */
export function useDecisionLedger({ enabled, userId, reconnectCount, toast, onSettled }: {
  enabled: boolean;
  userId: string | null;
  reconnectCount: number;
  toast: (severity: Severity, message: string, path: string | null) => void;
  /** The Admiral's state changed, or turned out to be different. */
  onSettled: () => void;
}): DecisionLedger {
  const { t, formatDateTime } = useLocale();
  const [decisions, setDecisions] = useState<Decision[]>([]);
  const latest = useRef({ t, formatDateTime, userId, toast, onSettled, enabled });
  useEffect(() => { latest.current = { t, formatDateTime, userId, toast, onSettled, enabled }; });
  const requests = useRef(new Map<string, DecisionRequest<unknown>>());
  const open = useRef(new Map<string, Decision>());
  const hidden = useRef(new Set<string>());
  const known = useRef<Decision[]>([]);
  const people = useRef<Promise<Map<string, string>> | null>(null);

  const put = useCallback((decision: Decision) => {
    if (isOpen(decision)) open.current.set(decision.key, decision);
    else open.current.delete(decision.key);
    known.current = [decision, ...known.current.filter((other) => other.key !== decision.key)].slice(0, KEPT);
    setDecisions(known.current);
  }, []);

  const settle = useCallback((decision: Decision, phase: Decision['phase'], message: string) => {
    put({ ...decision, phase, message, atMs: Date.now() });
    if (phase === 'sent') latest.current.toast('success', message, decision.path);
    else if (phase !== 'checking') latest.current.toast(phase === 'failed' ? 'error' : 'info', `${decision.title}: ${message}`, decision.path);
    latest.current.onSettled();
  }, [put]);

  /** Read the item again and say what became of it. Keeps checking while the Admiral cannot be reached. */
  const check = useCallback(async (decision: Decision, refused: boolean) => {
    const words = latest.current;
    let state;
    try {
      state = await readItemState(decision.kind, decision.itemId);
    } catch {
      if (refused) settle(decision, 'elsewhere', words.t('This no longer waits for an answer.'));
      return;
    }
    if (!words.enabled || (!refused && !open.current.has(decision.key))) return;
    if (state.waiting) {
      settle(decision, 'failed', words.t('Your answer did not arrive. Nothing was decided.'));
      return;
    }
    if (!refused && (!state.byUserId || state.byUserId === words.userId)) {
      settle(decision, 'sent', requests.current.get(decision.key)?.done ?? words.t('Your answer arrived.'));
      return;
    }
    people.current ??= readPeople();
    settle(decision, 'elsewhere', saidElsewhere(words, state, await people.current));
  }, [settle]);

  const decide = useCallback(async <T,>(request: DecisionRequest<T>): Promise<T | null> => {
    const key = decisionKey(request.kind, request.itemId);
    if (open.current.has(key)) return null;
    requests.current.set(key, request as DecisionRequest<unknown>);
    const decision: Decision = {
      key, itemId: request.itemId, kind: request.kind, title: request.title, path: request.path ?? null,
      phase: 'sending', message: latest.current.t('Sending your answer...'), atMs: Date.now(),
    };
    put(decision);
    try {
      const result = await request.send();
      settle(decision, 'sent', request.done);
      return result;
    } catch (err) {
      const words = latest.current;
      if (answerIsUnknown(err)) {
        const checking: Decision = { ...decision, phase: 'checking', message: words.t('The connection broke before Armada confirmed your answer. The app checks whether it arrived.') };
        put(checking);
        await check(checking, false);
      } else if (isApiStatus(err, 409) || isApiStatus(err, 404) || isApiStatus(err, 400)) {
        // Refused because it waits no longer, or for another reason: the item itself says which.
        const state = await readItemState(request.kind, request.itemId).catch(() => null);
        if (state?.waiting) settle(decision, 'failed', err instanceof Error && err.message ? err.message : words.t('Action failed.'));
        else await check(decision, true);
      } else {
        settle(decision, 'failed', err instanceof Error && err.message ? err.message : words.t('Action failed.'));
      }
      return null;
    }
  }, [check, put, settle]);

  const checkOpen = useCallback(() => {
    for (const decision of open.current.values()) if (decision.phase === 'checking') void check(decision, false);
  }, [check]);

  const checking = decisions.some((decision) => decision.phase === 'checking');
  useEffect(() => {
    if (!checking) return undefined;
    const timer = setInterval(checkOpen, CHECK_INTERVAL_MS);
    const sub = AppState.addEventListener('change', (next) => { if (next === 'active') checkOpen(); });
    return () => { clearInterval(timer); sub.remove(); };
  }, [checking, checkOpen]);
  useEffect(() => { checkOpen(); }, [reconnectCount, checkOpen]);

  // Another session: what the last one did is not this person's business.
  useEffect(() => {
    if (enabled) return;
    requests.current.clear();
    open.current.clear();
    hidden.current.clear();
    known.current = [];
    people.current = null;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- signing out clears the list
    setDecisions([]);
  }, [enabled]);

  const retryDecision = useCallback((key: string) => {
    const request = requests.current.get(key);
    if (request) void decide(request);
  }, [decide]);

  const dismissDecision = useCallback((key: string) => {
    known.current = known.current.filter((decision) => decision.key !== key);
    setDecisions(known.current);
  }, []);

  const noteHidden = useCallback((kind: string, itemId: string) => { hidden.current.add(decisionKey(kind, itemId)); }, []);

  const noteGone = useCallback((items: InboxItem[]) => {
    void (async () => {
      for (const item of items) {
        const itemId = item.id ?? item.entityId;
        // Questions close with an answer or a message in their conversation, and their card there says how.
        if (!itemId || !isApprovalKind(item.kind) || item.kind === INBOX_KINDS.question) continue;
        const key = decisionKey(item.kind, itemId);
        if (hidden.current.delete(key) || known.current.some((decision) => decision.key === key)) continue;
        const state = await readItemState(item.kind, itemId).catch(() => null);
        const words = latest.current;
        if (!state || state.waiting || !words.enabled || known.current.some((decision) => decision.key === key)) continue;
        people.current ??= readPeople();
        const message = saidElsewhere(words, state, await people.current);
        put({ key, itemId, kind: item.kind, title: inboxItemTitle(words.t, item), phase: 'elsewhere', message, path: appPathFromLink(item.href), atMs: Date.now() });
      }
    })();
  }, [put]);

  const decisionFor = useCallback((kind: string, itemId: string) => decisions.find((decision) => decision.key === decisionKey(kind, itemId)) ?? null, [decisions]);

  return { decisions, decisionFor, decide, retryDecision, dismissDecision, noteGone, noteHidden };
}
