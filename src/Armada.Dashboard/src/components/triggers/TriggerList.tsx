import { useCallback, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateTriggers } from 'armada-ai-client';
import type { Employee, PageParams, Trigger } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { FIRE_OUTCOME_TEXT, TRIGGER_KIND_TEXT, TRIGGER_TARGET_TEXT, triggerHref } from '../../lib/triggers';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import TokenValueDialog from '../credentials/TokenValueDialog';
import EmployeeRef from '../employees/EmployeeRef';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import PageHeader from '../shared/PageHeader';
import { ErrorState } from '../shared/StateBlocks';
import StatusBadge from '../shared/StatusBadge';
import TriggerFormDialog from './TriggerFormDialog';

/** The triggers of the organization, or those that start work for one employee. */
export default function TriggerList({ employee }: { employee?: Employee }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const navigate = useNavigate();
  const employeeId = employee?.id;
  const read = useCallback((page: PageParams) => enumerateTriggers(page, employeeId ? { employeeId } : undefined), [employeeId]);
  const table = useServerTable(read, 'triggers', t('The triggers could not be read.'));
  const employeeName = useEmployeeNames(table.rows.map((row) => row.employeeId));
  const [adding, setAdding] = useState(false);
  const [created, setCreated] = useState<{ trigger: Trigger; secret: string } | null>(null);
  useLiveRefresh(['trigger.'], () => void table.reload());

  const columns: DataTableColumn<Trigger>[] = [
    { key: 'name', label: t('Name'), required: true, cellClassName: 'truncate-cell', render: (row) => <Link className="truncate-text" to={triggerHref(row.id)} title={row.name} onClick={(event) => event.stopPropagation()}>{row.name}</Link> },
    { key: 'kind', label: t('Listens to'), render: (row) => <>{t(TRIGGER_KIND_TEXT[row.kind]?.name ?? row.kind)}{row.eventTypes.length > 0 && <div className="text-dim mono truncate-text" title={row.eventTypes.join(', ')}>{row.eventTypes.join(', ')}</div>}</> },
    { key: 'target', label: t('Starts'), cellTitle: (row) => t(TRIGGER_TARGET_TEXT[row.targetKind]?.detail ?? ''), render: (row) => t(TRIGGER_TARGET_TEXT[row.targetKind]?.name ?? row.targetKind) },
    ...(employee ? [] : [{ key: 'employee', label: t('Employee'), interactive: true, render: (row: Trigger) => <EmployeeRef name={employeeName(row.employeeId) ?? row.employeeId} id={row.employeeId} /> }]),
    { key: 'enabled', label: t('Status'), render: (row) => <StatusBadge status={row.enabled ? 'Active' : 'Disabled'} title={row.enabled ? t('It starts work when something arrives.') : t('It starts nothing until somebody turns it on.')} /> },
    { key: 'last', label: t('Last fired'), cellTitle: (row) => formatDateTime(row.lastFiredUtc), render: (row) => (row.lastFiredUtc ? <>{formatRelativeTime(row.lastFiredUtc)}{row.lastOutcome && <div className="text-dim" title={t(FIRE_OUTCOME_TEXT[row.lastOutcome]?.detail ?? '')}>{t(FIRE_OUTCOME_TEXT[row.lastOutcome]?.name ?? row.lastOutcome)}</div>}</> : <span className="text-dim">{t('Never')}</span>) },
  ];

  return (
    <section>
      <PageHeader title={t('Triggers')} subtitle={t('What starts work when something happens, so that nobody has to look for it.')}
        actions={admin && <button type="button" className="btn btn-primary btn-sm" onClick={() => setAdding(true)}>+ {t('Trigger')}</button>} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="triggers" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(triggerHref(row.id))} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Triggers')}
        emptyMessage={admin ? t('No triggers yet. Add one to start work from GitHub, from another service or from an event here.') : t('No triggers yet. An administrator of your tenant can add one.')} />
      {adding && <TriggerFormDialog trigger={null} defaults={employeeId ? { employeeId } : undefined} onClose={() => setAdding(false)} onSaved={(trigger, secret) => { setAdding(false); if (secret) setCreated({ trigger, secret }); else navigate(triggerHref(trigger.id)); }} />}
      {created && <SigningSecretDialog trigger={created.trigger} secret={created.secret} onClose={() => navigate(triggerHref(created.trigger.id))} />}
    </section>
  );
}

/** The signing secret of a trigger, which Armada shows only when it makes it. */
export function SigningSecretDialog({ trigger, secret, onClose }: { trigger: Trigger; secret: string; onClose: () => void }) {
  const { t } = useLocale();
  return (
    <TokenValueDialog title={t('Signing secret of {{name}}', { name: trigger.name })} value={secret} onClose={onClose}
      message={trigger.kind === 'GitHub'
        ? t('Copy it now and paste it into the field Secret of the webhook on GitHub. It is not shown again. The next page has the address and the steps.')
        : t('Copy it now and give it to the service that sends to this trigger. It is not shown again. The next page has the address.')} />
  );
}
