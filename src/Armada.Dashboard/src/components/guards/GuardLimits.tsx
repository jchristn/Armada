import { useCallback, useEffect, useState } from 'react';
import { apiErrorMessage, clearGuardLimit, getEffectiveGuards, getGuards } from 'armada-ai-client';
import type { Employee, GuardExplanation, GuardLimitInForce, GuardTable } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { listWorkingEmployees } from '../../lib/employees';
import { GUARD_ACTION_TEXT, GUARD_HELP_TEXT, GUARD_NAME_TEXT, GUARD_SETTING_TEXT, GUARD_SOURCE_TEXT, guardLimitText } from '../../lib/guards';
import ConfirmDialog from '../shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';
import GuardLimitDialog from './GuardLimitDialog';
import GuardMeter from './GuardMeter';

interface LimitRow { guard: GuardExplanation; limit: GuardLimitInForce }

/** Every limit, with the number in force for the tenant or for one employee, how much of it is used and where it was set. */
export default function GuardLimits() {
  const { t, locale } = useLocale();
  const { isTenantAdmin, isAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [employeeId, setEmployeeId] = useState('');
  const [table, setTable] = useState<GuardTable | null>(null);
  const [rows, setRows] = useState<LimitRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [changing, setChanging] = useState<LimitRow | null>(null);
  const [resetting, setResetting] = useState<LimitRow | null>(null);

  useEffect(() => { listWorkingEmployees().then(setEmployees).catch(() => undefined); }, []);
  const load = useCallback(async () => {
    setLoading(true);
    try {
      const [limits, inForce] = await Promise.all([getGuards(), getEffectiveGuards(employeeId ? { employeeId } : {})]);
      setTable(limits);
      setRows(inForce.guards.flatMap((guard) => guard.limits.map((limit) => ({ guard, limit }))));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The limits could not be read.')));
    } finally {
      setLoading(false);
    }
  }, [employeeId, t]);
  useEffect(() => { void load(); }, [load]);

  const employee = employees.find((candidate) => candidate.id === employeeId) ?? null;
  // Limits are set for the tenant, or for the whole team of an executive.
  const executive = !!employee && (employee.hasOffice || !employee.parentEmployeeId);
  const mayChange = isAdmin || isTenantAdmin ? !employee || executive : executive && employee?.ownerUserId === user?.user?.id;
  const isSetHere = (row: LimitRow) => !!table?.set.some((set) => set.setting === row.limit.setting && (employee ? set.scope === 'Subtree' && set.scopeId === employee.id : set.scope === 'Tenant'));
  const format = (value: number) => value.toLocaleString(locale);
  const name = (row: LimitRow) => [t(GUARD_NAME_TEXT[row.guard.guard] ?? row.guard.guard), GUARD_SETTING_TEXT[row.limit.setting] && t(GUARD_SETTING_TEXT[row.limit.setting])].filter(Boolean).join(': ');

  async function reset() {
    const row = resetting;
    setResetting(null);
    if (!row) return;
    try {
      await clearGuardLimit(row.limit.setting, employee?.id ?? null);
      pushToast('success', t('The limit is back to what applies without it.'));
      void load();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The limit was not saved.')));
    }
  }

  const columns: DataTableColumn<LimitRow>[] = [
    { key: 'guard', label: t('Limit'), required: true, render: (row) => <><div className="feedback-cell is-whole"><strong>{name(row)}</strong></div><div className="text-dim">{t(GUARD_HELP_TEXT[row.guard.guard] ?? row.guard.counts)}</div></> },
    { key: 'value', label: t('Now'), required: true, cellClassName: 'cell-nowrap', render: (row) => <strong>{guardLimitText(t, row.limit, format)}</strong> },
    {
      key: 'used', label: t('Used'), headerTitle: t('How much of the limit is used now, where that can be counted.'),
      render: (row) => (row.limit.used == null ? '-' : <div className="guard-meter"><span>{t('{{used}} of {{limit}}', { used: format(row.limit.used), limit: format(row.limit.limit) })}</span><GuardMeter limit={row.limit} label={name(row)} /></div>),
    },
    { key: 'action', label: t('What happens then'), render: (row) => t(GUARD_ACTION_TEXT[row.guard.action] ?? row.guard.action) },
    { key: 'source', label: t('Where it comes from'), render: (row) => t(GUARD_SOURCE_TEXT[row.limit.source] ?? row.limit.source) },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row) => mayChange && (
        <span className="row-actions">
          <button type="button" className="btn btn-sm" aria-label={t('Edit {{name}}', { name: name(row) })} onClick={() => setChanging(row)}>{t('Edit')}</button>
          {isSetHere(row) && <button type="button" className="btn btn-sm" onClick={() => setResetting(row)} title={t('Remove the number that was set here.')}>{t('Undo change')}</button>}
        </span>
      ),
    },
  ];

  return (
    <>
      <p className="text-dim" style={{ marginBottom: '0.75rem' }}>{t('These limits keep work from running in circles or growing without end. Most people never need to change one.')}</p>
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      <DataTable
        tableKey="guard-limits" columns={columns} rows={rows} rowKey={(row) => row.limit.setting} loading={loading} onRefresh={load} ariaLabel={t('Limits')} emptyMessage={t('There are no limits.')}
        toolbarExtra={(
          <label className="table-toolbar-check">{t('Show for')}{' '}
            <select className="filter-select" value={employeeId} onChange={(event) => setEmployeeId(event.target.value)}>
              <option value="">{t('Everybody in this tenant')}</option>
              {employees.map((option) => <option key={option.id} value={option.id}>{option.name}</option>)}
            </select>
          </label>
        )}
      />
      {employee && !executive && <p className="text-dim">{t('To change a limit for {{name}}, choose the executive of its team.', { name: employee.name })}</p>}
      {changing && table && <GuardLimitDialog guard={changing.guard} limit={changing.limit} employee={employee} stricterOnly={table.stricterOnly} onClose={() => setChanging(null)} onSaved={() => { setChanging(null); pushToast('success', t('The limit is saved.')); void load(); }} />}
      <ConfirmDialog open={!!resetting} title={t('Undo this change?')} message={employee ? t('The limit of the tenant or the server applies to this team again.') : t('The default of this server applies again.')} confirmLabel={t('Undo change')} onCancel={() => setResetting(null)} onConfirm={() => void reset()} />
    </>
  );
}
