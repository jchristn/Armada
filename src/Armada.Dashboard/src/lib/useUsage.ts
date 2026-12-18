import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { ApiError, captureCaptainUsage, getUsageLatest } from 'armada-ai-client';
import { readPages } from 'armada-ai-client/paging';
import { useUsageRevision } from '../context/WebSocketContext';
import type { UsageCaptureReceipt, UsageSnapshotView } from 'armada-ai-client/types/models';
import { USAGE_LATEST_BATCH_LIMIT, chunkIds } from './usage';

/** Most account pages one batch follows before reporting truncation instead of fanning out further. */
export const USAGE_MAX_PAGES_PER_BATCH = 5;
/** Delay before the follow-up read after a queued capture (the probe runs on the host in the background). */
export const USAGE_POST_CAPTURE_REFRESH_MS = 5000;
/** Cooldown assumed after HTTP 429 when the server omits nextEligibleUtc, so Capture now never stays blocked. */
export const USAGE_UNKNOWN_COOLDOWN_MS = 60000;
/** Longest single timer used to wait out a cooldown (setTimeout overflows above 2^31-1 ms). */
const MAX_TIMER_MS = 2147483647;

export type UsageLoadStatus = 'loading' | 'error' | 'ready';

export interface LatestUsageByCaptain {
  status: UsageLoadStatus;
  /** Observations keyed by member captain id. A captain with no entry has no observation (not zero usage). */
  byCaptain: Map<string, UsageSnapshotView[]>;
  /** True when more account pages existed than the bounded batch followed. */
  truncated: boolean;
  /** Number of latest requests issued for the current id set. */
  requests: number;
  retry: () => void;
}

/**
 * Hydrate the visible captain page with ONE latest request per 100 ids (plus bounded account pages), never one
 * request per row. Refetches when the id set changes, after coalesced usage events and on reconnect.
 */
export function useLatestUsageForCaptains(captainIds: string[], enabled = true): LatestUsageByCaptain {
  const revision = useUsageRevision();
  const [attempt, setAttempt] = useState(0);
  const [state, setState] = useState<{ status: UsageLoadStatus; byCaptain: Map<string, UsageSnapshotView[]>; truncated: boolean; requests: number }>(
    { status: 'loading', byCaptain: new Map(), truncated: false, requests: 0 });
  const key = useMemo(() => Array.from(new Set(captainIds)).sort().join(','), [captainIds]);
  const sequence = useRef(0);

  useEffect(() => {
    if (!enabled || !key) {
      setState({ status: 'ready', byCaptain: new Map(), truncated: false, requests: 0 });
      return;
    }
    const current = ++sequence.current;
    setState((prev) => ({ ...prev, status: prev.byCaptain.size > 0 ? prev.status : 'loading' }));
    (async () => {
      const ids = key.split(',');
      const views: UsageSnapshotView[] = [];
      let truncated = false;
      let requests = 0;
      for (const chunk of chunkIds(ids, USAGE_LATEST_BATCH_LIMIT)) {
        const pages = await readPages((page) => getUsageLatest({ captainIds: chunk.join(','), ...page }), { maxResults: USAGE_LATEST_BATCH_LIMIT, maxPages: USAGE_MAX_PAGES_PER_BATCH });
        requests += pages.length;
        views.push(...pages.flatMap((page) => page.objects ?? []));
        if (pages[pages.length - 1].continuationToken) truncated = true;
      }
      if (current !== sequence.current) return;
      const wanted = new Set(ids);
      const byCaptain = new Map<string, UsageSnapshotView[]>();
      const seen = new Set<string>();
      for (const view of views) {
        const identity = view.id ?? `${view.hostId}|${view.runtime}|${view.provider}|${view.accountKey}`;
        if (seen.has(identity)) continue;
        seen.add(identity);
        for (const member of view.captainIds ?? []) {
          if (!wanted.has(member)) continue;
          const list = byCaptain.get(member) ?? [];
          list.push(view);
          byCaptain.set(member, list);
        }
      }
      setState({ status: 'ready', byCaptain, truncated, requests });
    })().catch(() => {
      if (current !== sequence.current) return;
      setState((prev) => ({ ...prev, status: 'error' }));
    });
  }, [key, enabled, revision, attempt]);

  const retry = useCallback(() => setAttempt((n) => n + 1), []);
  return { ...state, retry };
}

export type CaptureFeedback =
  | { kind: 'idle' }
  | { kind: 'capturing' }
  | { kind: 'queued'; receipt: UsageCaptureReceipt }
  | { kind: 'observed' }
  | { kind: 'disabled'; message: string }
  | { kind: 'cooldown'; nextEligibleUtc: string | null }
  | { kind: 'offline'; message: string }
  | { kind: 'error'; message: string };

export interface CaptainUsage {
  status: UsageLoadStatus;
  views: UsageSnapshotView[];
  truncated: boolean;
  error: string;
  retry: () => void;
  capture: () => Promise<void>;
  feedback: CaptureFeedback;
}

/** Latest observations for one captain (first page of accounts) with capture-now feedback and event refresh. */
export function useCaptainUsage(captainId: string | undefined): CaptainUsage {
  const revision = useUsageRevision();
  const [attempt, setAttempt] = useState(0);
  const [status, setStatus] = useState<UsageLoadStatus>('loading');
  const [views, setViews] = useState<UsageSnapshotView[]>([]);
  const [truncated, setTruncated] = useState(false);
  const [error, setError] = useState('');
  const [feedback, setFeedback] = useState<CaptureFeedback>({ kind: 'idle' });
  const sequence = useRef(0);
  const followUp = useRef<ReturnType<typeof setTimeout> | null>(null);
  const cooldownTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const cooldownUntil = useRef<number | null>(null);

  const clearCooldown = useCallback(() => {
    if (cooldownTimer.current) clearTimeout(cooldownTimer.current);
    cooldownTimer.current = null;
    cooldownUntil.current = null;
    setFeedback((prev) => (prev.kind === 'cooldown' ? { kind: 'idle' } : prev));
  }, []);

  const clearExpiredCooldown = useCallback(() => {
    if (cooldownUntil.current !== null && Date.now() >= cooldownUntil.current) clearCooldown();
  }, [clearCooldown]);

  const armCooldownTimer = useCallback(() => {
    if (cooldownTimer.current) clearTimeout(cooldownTimer.current);
    cooldownTimer.current = null;
    if (cooldownUntil.current === null) return;
    const remaining = cooldownUntil.current - Date.now();
    if (remaining <= 0) { clearCooldown(); return; }
    cooldownTimer.current = setTimeout(() => {
      cooldownTimer.current = null;
      if (cooldownUntil.current !== null && Date.now() >= cooldownUntil.current) clearCooldown();
      else armCooldownTimerRef.current();
    }, Math.min(remaining, MAX_TIMER_MS));
  }, [clearCooldown]);
  const armCooldownTimerRef = useRef(armCooldownTimer);
  armCooldownTimerRef.current = armCooldownTimer;

  useEffect(() => {
    if (!captainId) return;
    const current = ++sequence.current;
    setStatus((prev) => (prev === 'ready' ? prev : 'loading'));
    getUsageLatest({ captainId, maxResults: 25 })
      .then((result) => {
        if (current !== sequence.current) return;
        setViews(result.objects ?? []);
        setTruncated(!!result.continuationToken);
        setError('');
        setStatus('ready');
        clearExpiredCooldown();
      })
      .catch((err: unknown) => {
        if (current !== sequence.current) return;
        setError(err instanceof Error ? err.message : String(err));
        setStatus('error');
        clearExpiredCooldown();
      });
  }, [captainId, revision, attempt, clearExpiredCooldown]);

  // A cooldown belongs to one captain; switching captains on a mounted card must not carry it over.
  useEffect(() => clearCooldown, [captainId, clearCooldown]);

  useEffect(() => () => {
    if (followUp.current) clearTimeout(followUp.current);
    if (cooldownTimer.current) clearTimeout(cooldownTimer.current);
  }, []);

  const retry = useCallback(() => setAttempt((n) => n + 1), []);

  const capture = useCallback(async () => {
    if (!captainId) return;
    if (cooldownTimer.current) clearTimeout(cooldownTimer.current);
    cooldownTimer.current = null;
    cooldownUntil.current = null;
    setFeedback({ kind: 'capturing' });
    try {
      const result = await captureCaptainUsage(captainId);
      if (result && typeof result === 'object' && 'jobId' in result) {
        setFeedback({ kind: 'queued', receipt: result as UsageCaptureReceipt });
        if (followUp.current) clearTimeout(followUp.current);
        followUp.current = setTimeout(() => setAttempt((n) => n + 1), USAGE_POST_CAPTURE_REFRESH_MS);
      } else {
        setFeedback({ kind: 'observed' });
      }
      setAttempt((n) => n + 1);
    } catch (err: unknown) {
      if (err instanceof ApiError) {
        const data = (err.data ?? {}) as { nextEligibleUtc?: string | null; data?: { nextEligibleUtc?: string | null } };
        if (err.status === 409 && /CaptureDisabled/i.test(err.message)) { setFeedback({ kind: 'disabled', message: err.message }); return; }
        if (err.status === 429) {
          const nextEligibleUtc = data.nextEligibleUtc ?? data.data?.nextEligibleUtc ?? null;
          const parsed = nextEligibleUtc ? Date.parse(nextEligibleUtc) : Number.NaN;
          cooldownUntil.current = Number.isNaN(parsed) ? Date.now() + USAGE_UNKNOWN_COOLDOWN_MS : parsed;
          setFeedback({ kind: 'cooldown', nextEligibleUtc: Number.isNaN(parsed) ? null : nextEligibleUtc });
          armCooldownTimer();
          return;
        }
        if (err.status === 503) { setFeedback({ kind: 'offline', message: err.message }); return; }
      }
      setFeedback({ kind: 'error', message: err instanceof Error ? err.message : String(err) });
    }
  }, [captainId, armCooldownTimer]);

  return { status, views, truncated, error, retry, capture, feedback };
}
