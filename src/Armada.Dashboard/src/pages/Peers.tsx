import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateEmployees, enumeratePeers, getRemoteEmployee } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { A2APeer, A2APeerState, Employee, PageParams, RemoteAgent } from 'armada-ai-client/types/models';
import PeerFormDialog from '../components/a2a/PeerFormDialog';
import RemoteEmployeeDialog from '../components/a2a/RemoteEmployeeDialog';
import TokenValueDialog from '../components/credentials/TokenValueDialog';
import DutyBadges from '../components/employees/DutyBadges';
import EmployeeRef from '../components/employees/EmployeeRef';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import StatusBadge from '../components/shared/StatusBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { employeeHref } from '../lib/employees';
import { PEER_STATE_TEXT, peerHref } from '../lib/peers';
import { isRemote, REMOTE_STATE_TEXT } from '../lib/remoteAgents';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useResourceTable } from '../lib/useResourceTable';
import { useServerTable } from '../lib/useServerTable';

/** Organization > Peers: the agents outside Armada, in both directions. Peers send tasks here; remote employees take tasks from here. */
export default function Peers() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const navigate = useNavigate();
  const [state, setState] = useState<A2APeerState | ''>('');
  const read = useCallback((page: PageParams) => enumeratePeers({ ...page, state: state || null }), [state]);
  const table = useServerTable(read, 'peers', t('The peers could not be read.'));
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [loaded, setLoaded] = useState(false);
  const [employeeError, setEmployeeError] = useState(false);
  const [agents, setAgents] = useState<Record<string, RemoteAgent>>({});
  const [adding, setAdding] = useState(false);
  const [addingRemote, setAddingRemote] = useState(false);
  const [credential, setCredential] = useState<{ peer: A2APeer; value: string } | null>(null);

  const loadEmployees = useCallback(() => {
    listAll(enumerateEmployees, { excludeRetired: true }).then((page) => { setEmployees(page.objects); setEmployeeError(false); }).catch(() => setEmployeeError(true)).finally(() => setLoaded(true));
  }, []);
  useEffect(() => { loadEmployees(); }, [loadEmployees]);
  useLiveRefresh(['peer.', 'employee.'], () => { void table.reload(); loadEmployees(); });

  const remotes = useResourceTable({ rows: employees.filter(isRemote), getId: (row) => row.id, columnValues: { name: (row) => row.name.toLowerCase() }, initialSortField: 'name', initialSortDir: 'asc', initialPageSize: 25 });
  const onPage = remotes.paginated.map((row) => row.id).join('|');
  useEffect(() => {
    let active = true;
    for (const id of onPage.split('|').filter(Boolean)) getRemoteEmployee(id).then((remote) => { if (active) setAgents((current) => ({ ...current, [id]: remote.agent })); }).catch(() => undefined);
    return () => { active = false; };
  }, [onPage, employees]);

  const nameOf = (id: string) => employees.find((employee) => employee.id === id)?.name ?? id;
  const peerColumns: DataTableColumn<A2APeer>[] = [
    { key: 'name', label: t('Name'), required: true, render: (row) => <><Link to={peerHref(row.id)} onClick={(event) => event.stopPropagation()}>{row.name}</Link>{row.description && <div className="text-dim">{row.description}</div>}</> },
    { key: 'employees', label: t('Employees'), headerTitle: t('The employees it may send tasks to, by name.'), render: (row) => row.employees.map(nameOf).join(', ') || <span className="text-dim">-</span> },
    { key: 'duties', label: t('Duties'), headerTitle: t('It may also send tasks to every exposed employee with one of these duties.'), render: (row) => <DutyBadges duties={row.duties} /> },
    { key: 'rates', label: t('Limits'), render: (row) => t('{{hour}} an hour, {{day}} a day, {{once}} at once', { hour: row.tasksPerHour, day: row.tasksPerDay, once: row.tasksAtOnce }) },
    { key: 'state', label: t('Status'), render: (row) => <StatusBadge status={row.state} title={t(PEER_STATE_TEXT[row.state] ?? '')} /> },
    { key: 'seen', label: t('Last seen'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastSeenUtc), render: (row) => (row.lastSeenUtc ? formatRelativeTime(row.lastSeenUtc) : t('Never')) },
  ];
  const remoteColumns: DataTableColumn<Employee>[] = [
    { key: 'name', label: t('Name'), required: true, render: (row) => <EmployeeRef name={row.name} id={row.id} /> },
    { key: 'duties', label: t('Duties'), render: (row) => <DutyBadges duties={row.duties} /> },
    { key: 'agent', label: t('Agent'), render: (row) => { const agent = agents[row.id]; return agent ? <Link to={`${employeeHref(row.id)}?tab=agent-card`} className={`tag remote-${agent.state.toLowerCase()}`}>{t(REMOTE_STATE_TEXT[agent.state] ?? agent.state)}</Link> : '-'; } },
    { key: 'address', label: t('Address'), cellClassName: 'mono text-dim truncate-cell', render: (row) => agents[row.id]?.endpoint ?? '-' },
  ];

  return (
    <div className="authority-sections">
      <section>
        <PageHeader title={t('Peers')} subtitle={t('Agent systems outside Armada that may send tasks to your exposed employees. Each has a credential, a list and limits.')}
          actions={admin && <button type="button" className="btn btn-primary btn-sm" onClick={() => setAdding(true)}>+ {t('Peer')}</button>} />
        {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
        <DataTable tableKey="peers" columns={peerColumns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(peerHref(row.id))} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Peers')}
          toolbarExtra={(
            <label className="table-toolbar-check">{t('Show')}{' '}
              <select className="filter-select" value={state} onChange={(event) => setState(event.target.value as A2APeerState | '')}>
                <option value="">{t('All')}</option><option value="Active">{t('Active')}</option><option value="Suspended">{t('Suspended')}</option><option value="Removed">{t('Removed')}</option>
              </select>
            </label>
          )}
          emptyMessage={state ? t('No peer has this status.') : t('No peers. Nobody outside your tenant can send tasks to your employees.')} />
      </section>
      <section aria-labelledby="remote-employees">
        <div className="authority-sections-head">
          <h3 id="remote-employees">{t('Remote employees')}</h3>
          <button type="button" className="btn btn-sm" onClick={() => setAddingRemote(true)}>+ {t('Remote employee')}</button>
        </div>
        <p className="text-dim">{t('Agents that run outside Armada and take work from it, like any other employee.')}</p>
        {employeeError && <ErrorState message={t('Failed to load employees.')} onRetry={loadEmployees} />}
        <DataTable tableKey="remote-employees" columns={remoteColumns} rows={remotes.paginated} rowKey={(row) => row.id} onRowClick={(row) => navigate(`${employeeHref(row.id)}?tab=agent-card`)} loading={!loaded} ariaLabel={t('Remote employees')}
          pagination={remotes.paginationProps}
          emptyMessage={t('No remote employees. Add one with the address of its agent.')} />
      </section>
      {adding && <PeerFormDialog peer={null} employees={employees} onClose={() => setAdding(false)} onSaved={(peer, value) => { setAdding(false); void table.reload(); if (value) setCredential({ peer, value }); }} />}
      {credential && <TokenValueDialog title={t('Credential of {{name}}', { name: credential.peer.name })} message={t('Copy it now and give it to whoever runs the peer, over a safe channel. It is not shown again here.')} value={credential.value} onClose={() => { const { id } = credential.peer; setCredential(null); navigate(peerHref(id)); }} />}
      {addingRemote && <RemoteEmployeeDialog onClose={() => setAddingRemote(false)} onAdded={loadEmployees} onOpen={(employee) => navigate(`${employeeHref(employee.id)}?tab=agent-card`)} />}
    </div>
  );
}
