import { useCallback, useState } from 'react';
import { apiErrorMessage, enumerateOfficeMembers, removeOfficeMember, setOfficeMember } from 'armada-ai-client';
import type { Employee, OfficeMember, PageParams } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useServerTable } from '../../lib/useServerTable';
import { userLabel, useUsers } from '../../lib/useUserNames';
import ConfirmDialog from '../shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import ErrorModal from '../shared/ErrorModal';
import { ErrorState } from '../shared/StateBlocks';

/** Who may talk to an executive, and who may answer its requests. */
export default function ExecutiveMembers({ executive }: { executive: Employee }) {
  const { t, formatDateTime } = useLocale();
  const { user, isTenantAdmin } = useAuth();
  const users = useUsers();
  const canChange = isTenantAdmin || executive.ownerUserId === user?.user?.id;
  const [adding, setAdding] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [removing, setRemoving] = useState<OfficeMember | null>(null);
  const read = useCallback((page: PageParams) => enumerateOfficeMembers(executive.id, page), [executive.id]);
  const table = useServerTable(read, 'office-members', t('The members could not be read.'));
  const nameOf = (id: string | null) => { const found = users.find((candidate) => candidate.id === id); return found ? userLabel(found) : id ?? t('Nobody'); };
  const free = users.filter((candidate) => candidate.tenantId === executive.tenantId && candidate.active && candidate.id !== executive.ownerUserId && !table.rows.some((row) => row.userId === candidate.id));

  async function run(act: () => Promise<unknown>) {
    setBusy(true);
    try {
      await act();
      await table.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The change could not be saved.')));
    } finally {
      setBusy(false);
    }
  }

  const columns: DataTableColumn<OfficeMember>[] = [
    { key: 'person', label: t('Person'), required: true, render: (row) => <strong>{nameOf(row.userId)}</strong> },
    {
      key: 'approve', label: t('May approve'), headerTitle: t('May answer what this executive and its team ask for.'), interactive: true,
      render: (row) => (canChange
        ? <input type="checkbox" checked={row.canApprove} disabled={busy} aria-label={t('{{name}} may approve', { name: nameOf(row.userId) })} onChange={(e) => void run(() => setOfficeMember(executive.id, row.userId, e.target.checked))} />
        : row.canApprove ? t('Yes') : t('No')),
    },
    { key: 'since', label: t('Since'), cellClassName: 'text-dim cell-nowrap', render: (row) => formatDateTime(row.createdUtc) },
    ...(canChange ? [{ key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right', render: (row: OfficeMember) => <button type="button" className="btn btn-sm" disabled={busy} onClick={() => setRemoving(row)}>{t('Remove')}</button> }] : []),
  ];

  return (
    <div className="card executive-panel">
      <p>{!executive.ownerUserId ? t('Everybody in this tenant can talk to {{name}}.', { name: executive.name }) : t('{{owner}} is responsible for {{name}} and can always talk to it and approve. Members can talk to it too.', { owner: nameOf(executive.ownerUserId), name: executive.name })}</p>
      {canChange && (
        <form className="executive-add-member" onSubmit={(e) => { e.preventDefault(); const id = adding; setAdding(''); void run(() => setOfficeMember(executive.id, id, false)); }}>
          <label>{t('Add a person')}{' '}
            <select className="filter-select" value={adding} onChange={(e) => setAdding(e.target.value)}>
              <option value="">{t('Choose...')}</option>
              {free.map((candidate) => <option key={candidate.id} value={candidate.id}>{userLabel(candidate)}</option>)}
            </select>
          </label>
          <button type="submit" className="btn btn-sm btn-primary" disabled={busy || !adding}>{t('Add')}</button>
        </form>
      )}
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="office-members" columns={columns} rows={table.rows} rowKey={(row) => row.userId} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Members')} emptyMessage={t('No members yet.')} />
      <ConfirmDialog open={!!removing} title={t('Remove this person?')} message={t('{{person}} can no longer talk to {{name}} or approve for it.', { person: nameOf(removing?.userId ?? ''), name: executive.name })} confirmLabel={t('Remove')} danger
        onConfirm={() => { const row = removing; setRemoving(null); if (row) void run(() => removeOfficeMember(executive.id, row.userId)); }} onCancel={() => setRemoving(null)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
