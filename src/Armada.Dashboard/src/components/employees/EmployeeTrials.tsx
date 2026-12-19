import { useCallback, useState } from 'react';
import { apiErrorMessage, enumerateTrials, stopTrial } from 'armada-ai-client';
import type { Employee, PageParams, RetuneTrial, RetuneTrialKind, RetuneTrialOutcome } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { useServerTable } from '../../lib/useServerTable';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import { ErrorState } from '../shared/StateBlocks';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import StatusBadge from '../shared/StatusBadge';

/** What each kind of try is (English, translate with t()). */
const TRIAL_KIND_TEXT: Record<RetuneTrialKind, string> = {
  Trial: 'Trial on real missions',
  Shadow: 'Shadow run, read only',
};

/** What each outcome means (English, translate with t()). */
const TRIAL_OUTCOME_TEXT: Record<RetuneTrialOutcome, string> = {
  Better: 'Better: the new revision stays.',
  Worse: 'Worse: the earlier revision is back.',
  Inconclusive: 'Inconclusive: too few missions to tell.',
  Stopped: 'Stopped before it ended.',
};

/**
 * The trials and shadow runs of an employee's revisions, newest first: how the draft did against the definition in use,
 * and a way to stop one early. Stopping rolls the draft back.
 */
export default function EmployeeTrials({ employee, canChange }: { employee: Employee; canChange: boolean }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const read = useCallback((page: PageParams) => enumerateTrials({ ...page, employeeId: employee.id }), [employee.id]);
  const table = useServerTable(read, 'employee-trials', t('The trials could not be read.'));
  useLiveRefresh(['trial.'], () => void table.reload(), (message) => (message.data as { employeeId?: string } | undefined)?.employeeId === employee.id);
  const [stopping, setStopping] = useState<RetuneTrial | null>(null);
  const [reason, setReason] = useState('');
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  async function stop() {
    if (!stopping) return;
    try {
      setSaving(true);
      setError('');
      await stopTrial(stopping.id, reason.trim() || null);
      pushToast('warning', t('The trial of revision {{number}} is stopped.', { number: stopping.revisionNumber }));
      setStopping(null);
      void table.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The trial could not be stopped.')));
    } finally {
      setSaving(false);
    }
  }

  const columns: DataTableColumn<RetuneTrial>[] = [
    { key: 'revision', label: t('Revision'), required: true, render: (trial) => <strong>{trial.revisionNumber}</strong> },
    { key: 'kind', label: t('Kind'), render: (trial) => t(TRIAL_KIND_TEXT[trial.kind] ?? trial.kind) },
    { key: 'state', label: t('State'), render: (trial) => <StatusBadge status={trial.state} /> },
    { key: 'outcome', label: t('Outcome'), render: (trial) => (trial.outcome ? t(TRIAL_OUTCOME_TEXT[trial.outcome] ?? trial.outcome) : <span className="text-dim">-</span>) },
    {
      key: 'score', label: t('Passed'), headerTitle: t('Runs that passed their checks, for the draft and for the definition in use.'),
      render: (trial) => t('Draft {{passed}} of {{runs}}, in use {{basePassed}} of {{baseRuns}}', { passed: trial.candidatePassed, runs: trial.candidateRuns, basePassed: trial.baselinePassed, baseRuns: trial.baselineRuns }),
    },
    { key: 'share', label: t('Share'), defaultHidden: true, render: (trial) => (trial.kind === 'Trial' ? t('{{percent}}% of {{count}} missions', { percent: trial.sharePercent, count: trial.windowMissions }) : '-') },
    { key: 'summary', label: t('Summary'), cellClassName: 'truncate-cell', render: (trial) => trial.summary ?? trial.reason ?? '' },
    { key: 'created', label: t('Started'), cellClassName: 'text-dim cell-nowrap', cellTitle: (trial) => formatDateTime(trial.createdUtc), render: (trial) => formatRelativeTime(trial.createdUtc) },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (trial) => canChange && trial.state === 'Running' && <button type="button" className="btn btn-sm" onClick={() => { setReason(''); setError(''); setStopping(trial); }}>{t('Stop')}</button>,
    },
  ];

  return (
    <section aria-labelledby="employee-trials-heading" className="employee-trials">
      <h3 id="employee-trials-heading">{t('Trials')}</h3>
      <p className="text-dim section-intro">{t('A trial gives a draft revision a share of real missions; a shadow run replays finished ones read only. Either way the definition in use stays until the draft proves better.')}</p>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="employee-trials" columns={columns} rows={table.rows} rowKey={(trial) => trial.id} pagination={table.pagination} loading={table.loading}
        onRefresh={table.reload} ariaLabel={t('Trials')} emptyMessage={t('No revision of this employee was tried.')} />
      {stopping && (
        <DialogShell open title={t('Stop the trial of revision {{number}}', { number: stopping.revisionNumber })} onClose={() => setStopping(null)} dismissible={!saving}
          footer={(
            <>
              <button type="button" className="btn" onClick={() => setStopping(null)} disabled={saving}>{t('Cancel')}</button>
              <button type="button" className="btn btn-danger" onClick={() => void stop()} disabled={saving}>{saving ? t('Stopping...') : t('Stop')}</button>
            </>
          )}>
          {error && <div className="alert alert-error" role="alert">{error}</div>}
          <div className="form-stack">
            <p>{t('The draft is rolled back and the definition in use stays.')}</p>
            <label className="form-field">
              <span>{t('Reason (optional)')}</span>
              <input type="text" value={reason} onChange={(event) => setReason(event.target.value)} disabled={saving} />
            </label>
          </div>
        </DialogShell>
      )}
    </section>
  );
}
