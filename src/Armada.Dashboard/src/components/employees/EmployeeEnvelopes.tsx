import { useCallback, useEffect, useState } from 'react';
import { apiErrorMessage, getEmployeeEnvelopes, setEmployeeEnvelope } from 'armada-ai-client';
import type { Employee, EmployeeEnvelopeView } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { ENVELOPE_CAPABILITY_TEXT, envelopeRows, envelopeScope, hasMeasuredLimit, measuredBasis, type EnvelopeRow } from '../../lib/envelopes';
import type { PrioritySummaryNames } from '../../lib/employeePriorities';
import { readableNumber } from '../../lib/planReview';
import { sizeWords } from '../../lib/sliceFitWords';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import ActionMenu from '../shared/ActionMenu';
import ConfirmDialog from '../shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import EnvelopeFormDialog from './EnvelopeFormDialog';

interface EmployeeEnvelopesProps {
  employee: Employee;
  names: PrioritySummaryNames;
  canChange: boolean;
}

/** How large a task an employee does reliably: what a person set beside what its finished work shows. */
export default function EmployeeEnvelopes({ employee, names, canChange }: EmployeeEnvelopesProps) {
  const { t, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const [view, setView] = useState<EmployeeEnvelopeView | null>(null);
  const [error, setError] = useState('');
  const [editing, setEditing] = useState<EnvelopeRow | 'new' | null>(null);
  const [clearing, setClearing] = useState<EnvelopeRow | null>(null);

  const load = useCallback(async () => {
    try {
      setView(await getEmployeeEnvelopes(employee.id));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The task size could not be read.')));
    }
  }, [employee.id, t]);
  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['employee.'], () => void load());

  const scope = (row: EnvelopeRow) => envelopeScope({ duty: row.duty, tier: row.tier, captainTarget: row.configured?.captainTarget }, t, names);
  const size = (limit: { maxFiles: number | null; maxSteps: number | null; maxContextTokens: number | null }) => sizeWords({ files: limit.maxFiles, steps: limit.maxSteps, contextTokens: limit.maxContextTokens }, t, readableNumber);

  async function change(request: Parameters<typeof setEmployeeEnvelope>[1], done: string) {
    setClearing(null);
    try {
      setView(await setEmployeeEnvelope(employee.id, request));
      pushToast('success', done);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The task size could not be saved.')));
    }
  }

  const columns: DataTableColumn<EnvelopeRow>[] = [
    { key: 'scope', label: t('For'), required: true, render: (row) => <strong>{scope(row)}</strong> },
    { key: 'configured', label: t('Set by a person'), cellTitle: (row) => [row.configured?.reason, row.configured ? formatDateTime(row.configured.lastUpdateUtc) : ''].filter(Boolean).join(', ') || undefined,
      render: (row) => {
        if (!row.configured) return <span className="text-dim">{t('Not set')}</span>;
        const needs = row.configured.capabilities.map((name) => t(ENVELOPE_CAPABILITY_TEXT[name] ?? name)).join(', ');
        return <>{size(row.configured) || t('Any size')}{needs && <div className="text-dim">{needs}</div>}{row.configured.source === 'AcceptedMeasured' && <div className="text-dim">{t('Taken from its record')}</div>}</>;
      } },
    { key: 'measured', label: t('What its record shows'), headerTitle: t('The largest tasks it finished right the first time in at least 8 of 10 tries.'),
      render: (row) => (!row.measured ? <span className="text-dim">{t('No finished work to measure yet.')}</span> : <>{hasMeasuredLimit(row.measured) ? size(row.measured) : t('Too little work to say')}<div className="text-dim">{measuredBasis(row.measured, t)}</div></>) },
    ...(canChange ? [{
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row: EnvelopeRow) => {
        const takeable = hasMeasuredLimit(row.measured) && !row.measured?.accepted;
        return (
          <span className="row-actions">
            {takeable && <button type="button" className="btn btn-sm" onClick={() => void change({ duty: row.duty, tier: row.tier, acceptMeasured: true }, t('The size from its record is set.'))} title={t('Set the size its record shows.')} aria-label={t('Use what its record shows for {{scope}}', { scope: scope(row) })}>{t('Use this')}</button>}
            <ActionMenu id={row.key} triggerLabel={t('Actions for {{name}}', { name: scope(row) })} items={[
              { label: 'Edit', title: 'Set how large a task it may get.', onClick: () => setEditing(row) },
              ...(row.configured ? [{ label: 'Clear', danger: true, title: 'Remove this limit. You confirm first.', onClick: () => setClearing(row) }] : []),
            ]} />
          </span>
        );
      },
    }] : []),
  ];

  return (
    <section className="card employee-skills" aria-labelledby={`envelopes-${employee.id}`}>
      <div className="authority-sections-head">
        <h3 id={`envelopes-${employee.id}`}>{t('How large a task it does')}</h3>
        {canChange && view && <button type="button" className="btn btn-sm" onClick={() => setEditing('new')}>{t('Set a size')}</button>}
      </div>
      <p className="text-dim">{t('A plan with a larger slice for this employee is not dispatched. What its record shows is advice until somebody uses it.')}</p>
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {!view && !error && <LoadingState />}
      {view && <DataTable tableKey="employee-envelopes" columns={columns} rows={envelopeRows(view)} rowKey={(row) => row.key} ariaLabel={t('How large a task it does')}
        emptyMessage={t('No size is set and there is no finished work to measure, so a plan does not check the size of its slices.')} />}
      {editing && <EnvelopeFormDialog employee={employee} row={editing === 'new' ? null : editing} scope={editing === 'new' ? '' : scope(editing)} onClose={() => setEditing(null)} onSaved={(next) => { setEditing(null); setView(next); pushToast('success', t('The task size is saved.')); }} />}
      <ConfirmDialog open={clearing !== null} title={t('Clear the size for {{scope}}?', { scope: clearing ? scope(clearing) : '' })} message={t('A plan no longer checks its slices against it.')} confirmLabel={t('Clear')} danger
        onConfirm={() => { if (clearing) void change({ duty: clearing.duty, tier: clearing.tier, captainTarget: clearing.configured?.captainTarget }, t('The limit is cleared.')); }} onCancel={() => setClearing(null)} />
    </section>
  );
}
