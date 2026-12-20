import { useCallback, useState } from 'react';
import { apiErrorMessage, enumerateStandingApprovals, revokeStandingApproval } from 'armada-ai-client';
import type { PageParams, StandingApproval } from 'armada-ai-client/types/models';
import EmployeeRef from '../components/employees/EmployeeRef';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState } from '../components/shared/StateBlocks';
import StandingApprovalDialog from '../components/standingApprovals/StandingApprovalDialog';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { useEmployeeNames } from '../lib/useEmployeeNames';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useServerTable } from '../lib/useServerTable';
import { useUserNames } from '../lib/useUserNames';
import { STANDING_ACT_TEXT, STANDING_SCOPE_TEXT } from '../lib/standingApprovals';

/**
 * Settings > Auto-approve: the standing approvals of the employees' proposals for commands on hosts. Off until a tenant admin
 * turns one on (with the password again); revoked at any time without it. The page says plainly what turning one on allows.
 */
export default function StandingApprovals() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const [adding, setAdding] = useState(false);
  const [revoking, setRevoking] = useState<StandingApproval | null>(null);
  const [error, setError] = useState('');
  const read = useCallback((page: PageParams) => enumerateStandingApprovals(page), []);
  const table = useServerTable(read, 'standing-approvals', t('The standing approvals could not be read.'));
  useLiveRefresh(['approval.standing'], () => { void table.reload(); });
  const employeeName = useEmployeeNames(table.rows.map((row) => row.employeeId));
  const userName = useUserNames();

  async function revoke() {
    const approval = revoking;
    setRevoking(null);
    if (!approval) return;
    try {
      await revokeStandingApproval(approval.id);
      pushToast('success', t('Auto-approve is off for this one. New requests wait for a person again.'));
      void table.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('It was not revoked.')));
    }
  }

  const addButton = admin ? <button type="button" className="btn btn-sm btn-primary" onClick={() => setAdding(true)}>{t('Turn on auto-approve')}</button> : undefined;
  const columns: DataTableColumn<StandingApproval>[] = [
    {
      key: 'scope', label: t('Whose requests'), required: true,
      render: (row) => <>{t(STANDING_SCOPE_TEXT[row.scope])}{row.employeeId && <div><EmployeeRef name={employeeName(row.employeeId) ?? row.employeeId} id={row.employeeId} /></div>}</>,
    },
    { key: 'acts', label: t('What is approved at once'), required: true, render: (row) => <>{row.acts.map((act) => <div key={act}>{t(STANDING_ACT_TEXT[act])}</div>)}</> },
    { key: 'grantor', label: t('Turned on by'), render: (row) => <>{userName(row.grantedByUserId) ?? row.grantedByUserId ?? '-'}<div className="text-dim">{formatDateTime(row.createdUtc)}</div></> },
    { key: 'used', label: t('Approved so far'), render: (row) => <>{row.useCount}{row.lastUsedUtc && <div className="text-dim">{t('Last {{time}}', { time: formatRelativeTime(row.lastUsedUtc) })}</div>}</> },
    { key: 'state', label: t('State'), render: (row) => (row.active ? <strong>{t('On')}</strong> : <span className="text-dim">{t('Revoked {{time}}', { time: row.revokedUtc ? formatRelativeTime(row.revokedUtc) : '' })}</span>) },
    { key: 'reason', label: t('Note'), defaultHidden: true, render: (row) => row.reason ?? '-' },
    {
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row) => (row.active ? <button type="button" className="btn btn-sm btn-danger" onClick={() => setRevoking(row)}>{t('Revoke')}</button> : null),
    },
  ];

  const empty = !table.loading && !table.error && table.rows.length === 0;
  return (
    <div>
      <PageHeader title={t('Auto-approve')} subtitle={t('Approve the employees\' requests to run or store commands on your hosts without being asked each time.')} />
      <div className="card standing-approvals-explainer">
        <p>{t('Employees cannot run or store a command on your hosts by themselves. They ask, and a person approves each request in Needs You. That is how it stays unless you turn auto-approve on here.')}</p>
        <p><strong>{t('What turning it on allows')}</strong></p>
        <ul>
          <li>{t('The employees you choose may store commands that Armada runs later on your hosts: in workflow profiles, vessels, fleet actions, tool servers, registries and merge entries.')}</li>
          <li>{t('They may run checks with a command of their own, and run fleet actions that run a command.')}</li>
          <li>{t('Each request is approved at once in your name. Nobody is asked, and a command can read everything the account of its host can read.')}</li>
        </ul>
        <p className="text-dim">{t('It never applies while a freeze holds the work, while your account is held, to requests that came through remote access, or, on a server shared by several tenants, to commands on the Admiral\'s own host unless a server admin turned it on. Every request it approves names it and you, in Needs You and in the activity log. You can revoke it at any time, without a password.')}</p>
      </div>
      {(table.error || error) && <ErrorState message={table.error || error} onRetry={() => { setError(''); void table.reload(); }} />}
      <DataTable
        tableKey="standing-approvals" columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Auto-approve')}
        toolbarExtra={empty ? undefined : addButton}
        placeholder={empty ? <EmptyState title={t('Auto-approve is off')} actions={addButton}>{t('Every request of an employee to run or store a command waits for a person.')}</EmptyState> : undefined}
      />
      {adding && <StandingApprovalDialog onClose={() => setAdding(false)} onSaved={() => { setAdding(false); pushToast('success', t('Auto-approve is on.')); void table.reload(); }} />}
      <ConfirmDialog open={!!revoking} title={t('Revoke auto-approve?')} message={t('From now on these requests wait for a person again. What it already approved stays done.')} confirmLabel={t('Revoke')} danger onCancel={() => setRevoking(null)} onConfirm={() => void revoke()} />
    </div>
  );
}
