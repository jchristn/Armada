import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { apiErrorMessage, listCaptains, runReviewerBattery } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Captain, Employee } from 'armada-ai-client/types/models';
import type { ReviewerBatteryResult, ReviewerBatteryRun } from 'armada-ai-client/types/reliability';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { formatTokens } from '../../lib/tokenUsage';
import { batteryEstimate, runEstimate } from '../../lib/trackRecord';
import CaptainPicker from '../shared/CaptainPicker';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import LoadingIndicator from '../shared/LoadingIndicator';

/** Run counts the server accepts, and the one it uses on its own. */
const RUNS = { min: 1, max: 10, usual: 3 };
/** Wait for the last keystroke before the preview is asked for again. */
const PREVIEW_DELAY_MS = 250;

interface ReviewerBatteryDialogProps {
  /** The employee to measure; without one, every employee that checks work. */
  employee?: Pick<Employee, 'id' | 'name'>;
  onClose: () => void;
  /** Called once the runs are queued, for a page that lists them. */
  onStarted?: () => void;
}

/**
 * Starts a measurement of the employees that check work: what will run, on which captains, how many reviews that is and
 * roughly what it uses. Nothing starts before the person has seen it.
 */
export default function ReviewerBatteryDialog({ employee, onClose, onStarted }: ReviewerBatteryDialogProps) {
  const { t, locale } = useLocale();
  const navigate = useNavigate();
  const { pushToast } = useNotifications();
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [captainId, setCaptainId] = useState<string | null>(null);
  const [runs, setRuns] = useState(String(RUNS.usual));
  const [preview, setPreview] = useState<ReviewerBatteryResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [starting, setStarting] = useState(false);
  const employeeId = employee?.id;
  const count = Number(runs);
  const valid = runs.trim() !== '' && Number.isInteger(count) && count >= RUNS.min && count <= RUNS.max;

  useEffect(() => { listAll(listCaptains).then((page) => setCaptains(page.objects)).catch(() => undefined); }, []);

  useEffect(() => {
    if (!valid) return undefined;
    let cancelled = false;
    setLoading(true);
    const timer = setTimeout(() => {
      runReviewerBattery({ employees: employeeId ? [employeeId] : [], captainIds: captainId ? [captainId] : [], runCount: count, preview: true })
        .then((result) => { if (!cancelled) { setPreview(result); setError(''); } })
        .catch((err: unknown) => { if (!cancelled) { setPreview(null); setError(apiErrorMessage(err, t('What would run could not be read.'))); } })
        .finally(() => { if (!cancelled) setLoading(false); });
    }, PREVIEW_DELAY_MS);
    return () => { cancelled = true; clearTimeout(timer); };
  }, [employeeId, captainId, count, valid, t]);

  const queued = preview?.runs.filter((run) => !run.skippedReason) ?? [];
  const ready = valid && !loading && queued.length > 0;

  async function start() {
    if (!ready) return;
    setStarting(true);
    try {
      await runReviewerBattery({ employees: employeeId ? [employeeId] : [], captainIds: captainId ? [captainId] : [], runCount: count, createFixtureVessel: true });
      pushToast('success', t('The measurement is queued. Its results come to the track record as the reviews finish.'));
      onClose();
      if (onStarted) onStarted();
      else navigate('/captains?tab=battery-runs');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The measurement could not be started.')));
      setStarting(false);
    }
  }

  const columns: DataTableColumn<ReviewerBatteryRun>[] = [
    { key: 'employee', label: t('Employee'), required: true, cellClassName: 'cell-ident', render: (run) => run.employeeName },
    { key: 'captain', label: t('Captain'), render: (run) => (run.skippedReason ? <span className="text-dim">{t('Uses no captain by name. Choose one above to measure it.')}</span> : run.captainName ?? run.captainId ?? '-') },
    { key: 'reviews', label: t('Reviews'), cellClassName: 'cell-nowrap', render: (run) => (run.skippedReason ? '-' : (preview?.reviewsPerRun ?? 0).toLocaleString(locale)) },
    { key: 'uses', label: t('Roughly uses'), cellClassName: 'cell-nowrap', render: (run) => (run.skippedReason ? '-' : runEstimate(t, run, formatTokens)) },
  ];

  return (
    <DialogShell open title={employee ? t('Measure {{name}}', { name: employee.name }) : t('Measure the reviewers')}
      subtitle={t('Each reviewer checks the same changes, some with planted defects and some clean. Armada counts what it finds and what it stops by mistake.')}
      onClose={onClose} dismissible={!starting}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={starting}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void start()} disabled={!ready || starting}>{starting ? t('Starting...') : t('Start')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <fieldset className="form-fieldset form-stack" disabled={starting}>
        <div className="form-field">
          <label htmlFor="reviewer-battery-captain">{t('Captain')}</label>
          <CaptainPicker id="reviewer-battery-captain" captains={captains} value={captainId} onChange={setCaptainId} autoLabel={employee ? t('The captains it uses') : t('The captains they use')} ariaLabel={t('Captain')} title={t('Captain')} describedBy="reviewer-battery-captain-help" />
          <span id="reviewer-battery-captain-help" className="form-help text-dim">{t('A result holds for one captain and its model. Choose a captain to measure only that one.')}</span>
        </div>
        <div className="form-field">
          <label htmlFor="reviewer-battery-runs">{t('Runs of each change')}</label>
          <input id="reviewer-battery-runs" type="number" className="model-evaluate-run-count" min={RUNS.min} max={RUNS.max} value={runs} onChange={(event) => setRuns(event.target.value)} aria-invalid={!valid} aria-describedby="reviewer-battery-runs-help" />
          <span id="reviewer-battery-runs-help" className={valid ? 'form-help text-dim' : 'field-error'}>{valid ? t('More runs give a surer result and use more.') : t('Must be a whole number from {{min}} to {{max}}.', { min: RUNS.min, max: RUNS.max })}</span>
        </div>
      </fieldset>
      <section className="reviewer-battery-preview" aria-labelledby="reviewer-battery-preview" aria-busy={loading}>
        <h4 id="reviewer-battery-preview">{t('What will run')}</h4>
        {!preview && loading && valid && <LoadingIndicator compact label={t('Loading...')} />}
        {preview && <DataTable tableKey="reviewer-battery" columns={columns} rows={preview.runs} rowKey={(run) => `${run.employeeId} ${run.captainId ?? ''}`} ariaLabel={t('What will run')} />}
        {preview && queued.length > 0 && (
          <p role="status">
            {t('Reviews in all: {{count}}.', { count: (queued.length * preview.reviewsPerRun).toLocaleString(locale) })}{' '}
            {batteryEstimate(t, preview, formatTokens)}{' '}
            {t('They run as real missions and count against the allowance of these captains.')}
          </p>
        )}
      </section>
    </DialogShell>
  );
}
