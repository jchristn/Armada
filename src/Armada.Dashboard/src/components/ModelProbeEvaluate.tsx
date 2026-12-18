import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { cancelModelProbeRun, evaluateCaptain, evaluateModelEndpoint, getModelProbeRun, listModelProbeRuns } from 'armada-ai-client';
import type { ModelEvaluationOptions, ModelProbeDepth, ModelProbeRun } from 'armada-ai-client/types/models';
import { useLocale } from '../context/LocaleContext';
import { useOptionalNotifications } from '../context/NotificationContext';
import { evaluationResultsPath } from '../lib/evaluationLinks';
import ModelEvaluateDialog from './ModelEvaluateDialog';
import LoadingIndicator from './shared/LoadingIndicator';
import StatusBadge from './shared/StatusBadge';
import { FullReport, ModelProbeResultsTable } from './evaluations/ModelProbeRunDetails';

/** How often a queued or running probe run is polled. */
export const MODEL_PROBE_POLL_MS = 3000;

interface ModelProbeEvaluateProps {
  /** What to evaluate: a captain (through its own runtime) or a model endpoint. */
  target: 'captain' | 'modelEndpoint';
  targetId: string;
  /** The page's error display (for example its ErrorModal); errors show inline when omitted. */
  onError?: (message: string) => void;
  /** Poll interval override (tests). */
  pollMs?: number;
  evaluationRunId?: string | null;
}

function isFinished(run: ModelProbeRun | null): boolean {
  return !!run && (run.status === 'Completed' || run.status === 'Failed' || run.status === 'Cancelled');
}

/**
 * Evaluate buttons: Evaluate starts a Quick probe run; Full Evaluate adds the fixture battery and the evaluator's grading.
 * For a captain, Full Evaluate opens a dialog for the depth, evaluator, packs, employees and run count; for a model
 * endpoint it starts Full with the server defaults. Either run is polled until it finishes and can be cancelled while it
 * runs.
 */
export default function ModelProbeEvaluate({ target, targetId, onError, pollMs = MODEL_PROBE_POLL_MS, evaluationRunId }: ModelProbeEvaluateProps) {
  const { t } = useLocale();
  const [run, setRun] = useState<ModelProbeRun | null>(null);
  const [history, setHistory] = useState<ModelProbeRun[]>([]);
  const [loading, setLoading] = useState(true);
  const [now, setNow] = useState(Date.now());
  const selection = useRef(0);
  const [starting, setStarting] = useState(false);
  const [polling, setPolling] = useState(false);
  const [inlineError, setInlineError] = useState('');
  const [dialogOpen, setDialogOpen] = useState(false);
  const onErrorRef = useRef(onError);
  onErrorRef.current = onError;
  const notifications = useOptionalNotifications();
  const pushToastRef = useRef(notifications?.pushToast);
  pushToastRef.current = notifications?.pushToast;

  function report(message: string) {
    setInlineError(message);
    onErrorRef.current?.(message);
  }

  function remember(latest: ModelProbeRun) {
    setHistory(previous => [latest, ...previous.filter(item => item.id !== latest.id)]
      .sort((a, b) => b.createdUtc.localeCompare(a.createdUtc)).slice(0, 10));
  }

  async function selectRun(id: string) {
    const version = ++selection.current;
    setLoading(true);
    setPolling(false);
    setInlineError('');
    try {
      const latest = await getModelProbeRun(id, true);
      if (version !== selection.current) return;
      const matches = target === 'captain' ? latest.captainId === targetId : latest.modelEndpointId === targetId;
      if (!matches) throw new Error('Evaluation does not belong to this target.');
      setRun(latest);
      setPolling(!isFinished(latest));
      remember(latest);
    } catch (err) {
      if (version === selection.current) report(err instanceof Error ? err.message : t('Failed to load evaluation.'));
    } finally {
      if (version === selection.current) setLoading(false);
    }
  }

  useEffect(() => {
    let disposed = false;
    ++selection.current;
    setRun(null);
    setHistory([]);
    setPolling(false);
    setLoading(true);
    setInlineError('');
    const load = async () => {
      try {
        const page = await listModelProbeRuns({
          ...(target === 'captain' ? { captainId: targetId } : { modelEndpointId: targetId }), maxResults: 10,
        });
        if (disposed) return;
        setHistory(page.objects.slice(0, 10));
        const requested = evaluationRunId;
        let active = page.objects.find(item => !isFinished(item));
        let activeError = '';
        if (!requested && !active) {
          try {
            const filter = target === 'captain' ? { captainId: targetId } : { modelEndpointId: targetId };
            const pages = await Promise.all([
              listModelProbeRuns({ ...filter, status: 'Running', maxResults: 1 }),
              listModelProbeRuns({ ...filter, status: 'Queued', maxResults: 1 }),
            ]);
            if (disposed) return;
            active = pages.flatMap(result => result.objects).find(item => !isFinished(item));
          } catch (err) {
            activeError = err instanceof Error ? err.message : t('Failed to load evaluation.');
          }
        }
        if (disposed) return;
        const chosen = requested ?? active?.id ?? page.objects[0]?.id;
        if (chosen) await selectRun(chosen);
        if (!disposed && activeError) report(activeError);
      } catch (err) {
        if (!disposed) {
          if (evaluationRunId) await selectRun(evaluationRunId);
          report(err instanceof Error ? err.message : t('Failed to load evaluation.'));
        }
      } finally {
        if (!disposed) setLoading(false);
      }
    };
    void load();
    return () => { disposed = true; ++selection.current; };
    // Target and requested run define the lifetime of the loaded selection.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [target, targetId, evaluationRunId]);

  useEffect(() => {
    if (!polling) return;
    const timer = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(timer);
  }, [polling]);

  const runId = run?.id ?? null;
  useEffect(() => {
    if (!polling || !runId) return undefined;
    let cancelled = false;
    let timer: ReturnType<typeof setTimeout> | undefined;
    const tick = async () => {
      try {
        const latest = await getModelProbeRun(runId, true);
        if (cancelled) return;
        // A poll answered before a cancel must not replace the finished run the cancel returned.
        setRun((previous) => (previous && previous.id === latest.id && isFinished(previous) && !isFinished(latest) ? previous : latest));
        remember(latest);
        if (isFinished(latest)) {
          setPolling(false);
          pushToastRef.current?.(latest.status === 'Completed' ? 'success' : 'warning',
            t('Evaluation {{runId}} finished: {{status}}.', { runId: latest.id, status: latest.status }),
            { label: t('View results'), to: evaluationResultsPath(latest.id) });
          return;
        }
        timer = setTimeout(tick, pollMs);
      } catch (err) {
        if (cancelled) return;
        setPolling(false);
        report(err instanceof Error ? err.message : t('Failed to load evaluation.'));
      }
    };
    timer = setTimeout(tick, pollMs);
    return () => {
      cancelled = true;
      if (timer) clearTimeout(timer);
    };
    // report and t are stable enough for a poll loop; restarting on their identity would re-poll immediately.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [polling, runId, pollMs]);

  async function handleEvaluate(depth: ModelProbeDepth, options?: ModelEvaluationOptions) {
    setStarting(true);
    setInlineError('');
    try {
      const started = target === 'captain'
        ? await (options ? evaluateCaptain(targetId, depth, options) : evaluateCaptain(targetId, depth))
        : await evaluateModelEndpoint(targetId, depth);
      setRun(started);
      remember(started);
      setPolling(!isFinished(started));
      setDialogOpen(false);
      pushToastRef.current?.('success', t('Evaluation started.'), { label: t('View results'), to: evaluationResultsPath(started.id) });
    } catch (err) {
      report(err instanceof Error ? err.message : t('Evaluate failed.'));
    } finally {
      setStarting(false);
    }
  }

  async function handleCancel() {
    if (!run) return;
    try {
      const latest = await cancelModelProbeRun(run.id);
      setRun(latest);
      remember(latest);
      if (isFinished(latest)) setPolling(false);
    } catch (err) {
      report(err instanceof Error ? err.message : t('Evaluate failed.'));
    }
  }

  const busy = loading || starting || polling;
  const finished = isFinished(run);
  const battery = run?.batteryProgress;
  const phase = run?.report?.narrative?.status && run.report.narrative.status !== 'Skipped'
    ? 'Writing report' : battery && ['Completed', 'Failed', 'Cancelled'].includes(battery.status)
      ? 'Evaluator grading' : run?.batteryRunId ? 'Fixture battery' : 'Quick probes';
  const elapsed = run ? Math.max(0, Math.floor(((run.completedUtc ? Date.parse(run.completedUtc) : now)
    - Date.parse(run.startedUtc ?? run.createdUtc)) / 1000)) : 0;

  return (
    <div className="model-probe-evaluate">
      <div className="model-probe-evaluate-actions">
        <button
          type="button"
          className="btn btn-sm"
          onClick={() => handleEvaluate('Quick')}
          disabled={busy}
          title={t('Run the Quick mechanical probes against this target as an evaluation. Results are observations only: they never change routing or settings and never count in production stage outcomes.')}
        >
          {starting || polling ? t('Evaluating...') : t('Evaluate')}
        </button>
        <button
          type="button"
          className="btn btn-sm"
          onClick={() => (target === 'captain' ? setDialogOpen(true) : handleEvaluate('Full'))}
          disabled={busy}
          title={t('Run the Quick probes plus the fixture battery, then have an evaluator captain of another model family grade the subjective tasks. Advisory only: nothing changes routing, employee captain lists or prompts.')}
        >
          {target === 'captain' ? t('Full Evaluate...') : t('Full Evaluate')}
        </button>
        {polling && run && (
          <button type="button" className="btn btn-sm" onClick={handleCancel}>{t('Cancel')}</button>
        )}
        {run && (
          <Link className="btn btn-sm" to={evaluationResultsPath(run.id)} title={t('Open the Evaluations page for this run: per-probe results, the Full report, battery results and links to its missions. It stays available after you leave this page.')}>
            {t('Open full results')}
          </Link>
        )}
        {run && (
          <span className="model-probe-evaluate-counts" data-testid="model-probe-counts">
            <StatusBadge status={run.status} />{' '}
            <span className="text-dim">
              {t('{{passed}} passed, {{failed}} failed, {{couldNotRun}} could not run', {
                passed: run.passedCount, failed: run.failedCount, couldNotRun: run.couldNotRunCount,
              })}
            </span>
          </span>
        )}
      </div>

      {run?.profileError && <p role="alert" className="text-danger">{run.profileError}</p>}
      {run?.batteryError && <p role="alert" className="text-danger">{run.batteryError}</p>}
      {inlineError && <p role="alert" className="text-danger">{inlineError}</p>}
      {loading && !run && history.length === 0 && <LoadingIndicator compact label={t('Loading...')} />}
      {run && <div className="model-probe-evaluate-status" aria-live="polite">
        <p className="model-probe-evaluate-timing">{run.depth} | {elapsed}s{run.depth === 'Full' && !finished && <> | {t(phase)}</>}</p>
        <label className="model-probe-evaluate-tokens">{t('Tokens')}: {run.tokensUsed} / {run.tokenBudget}
          <progress aria-label={t('Tokens')} value={Math.min(run.tokensUsed, run.tokenBudget)} max={Math.max(1, run.tokenBudget)} />
        </label>
        {battery && <p>{t('Tasks')}: {battery.passedCount + battery.failedCount + battery.couldNotRunCount + battery.pendingEvaluationCount} / {battery.totalTasks}</p>}
        {battery?.failureReason && <p className="text-danger">{battery.failureReason}</p>}
      </div>}
      {run?.failureReason && <p className="text-danger">{run.failureReason}</p>}
      {run && <ModelProbeResultsTable results={run.results ?? []} />}
      {finished && run?.report && <FullReport report={run.report} />}
      {run?.profileRevision && run.report?.profileRevisionId && <p>
        <a className="btn btn-sm mono" download={`${run.report.profileRevisionId}.json`} href={`data:application/json;charset=utf-8,${encodeURIComponent(JSON.stringify(run.profileRevision, null, 2))}`}>
          {run.report.profileRevisionId}
        </a>
      </p>}
      {history.length > 0 && <div className="table-wrap evaluation-table-wrap" role="region" aria-label={t('History')} tabIndex={0}><table className="data-table">
        <caption>{t('History')}</caption>
        <thead><tr>{['Started', 'Depth', 'Status', 'Passed', 'Failed', 'Could not run', 'Report', 'View results'].map(label => <th key={label}>{t(label)}</th>)}</tr></thead>
        <tbody>{history.map(item => <tr key={item.id} aria-selected={run?.id === item.id}>
          <td><Link to={evaluationResultsPath(item.id)}>{item.startedUtc ?? item.createdUtc}</Link></td>
          <td>{item.depth}</td><td><StatusBadge status={item.status} /></td><td>{item.passedCount}</td><td>{item.failedCount}</td><td>{item.couldNotRunCount}</td>
          <td>{item.report ? (item.report.complete ? t('Report complete') : t('Incomplete')) : isFinished(item) ? (item.status === 'Completed' ? t('Completed') : t('Incomplete')) : t('Pending')}</td>
          <td><Link to={evaluationResultsPath(item.id)}>{t('View results')}</Link></td>
        </tr>)}</tbody>
      </table></div>}
      {target === 'captain' && (
        <ModelEvaluateDialog
          open={dialogOpen}
          captainId={targetId}
          submitting={starting}
          onClose={() => setDialogOpen(false)}
          onSubmit={(depth, options) => handleEvaluate(depth, options)}
        />
      )}
    </div>
  );
}
