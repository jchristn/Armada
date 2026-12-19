import { useCallback, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateToolServers } from 'armada-ai-client';
import type { PageParams, ToolServer } from 'armada-ai-client/types/models';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState } from '../components/shared/StateBlocks';
import { EffectBadge, HealthBadge } from '../components/toolServers/ToolServerBadges';
import ToolServerFormDialog from '../components/toolServers/ToolServerFormDialog';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { TOOL_SERVER_TRANSPORT_TEXT, toolServerHref } from '../lib/toolServers';
import { useServerTable } from '../lib/useServerTable';

/** Configuration > Tool Servers: the MCP servers employees may be given. */
export default function ToolServers() {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const navigate = useNavigate();
  const { pushToast } = useNotifications();
  const read = useCallback((page: PageParams) => enumerateToolServers(page), []);
  const table = useServerTable(read, 'tool-servers', t('The tool servers could not be read.'));
  const [adding, setAdding] = useState(false);
  const add = admin && <button type="button" className="btn btn-primary btn-sm" onClick={() => setAdding(true)}>+ {t('Tool Server')}</button>;

  const columns: DataTableColumn<ToolServer>[] = [
    { key: 'name', label: t('Name'), required: true, render: (row) => <><Link to={toolServerHref(row.id)}><strong>{row.name}</strong></Link>{row.description && <div className="text-dim">{row.description}</div>}</> },
    { key: 'effect', label: t('What its tools do'), render: (row) => <EffectBadge effectClass={row.effectClass} /> },
    { key: 'kind', label: t('What it is'), render: (row) => <>{t(TOOL_SERVER_TRANSPORT_TEXT[row.transport] ?? row.transport)}<div className="text-dim mono cell-clip" title={row.url ?? row.command ?? undefined}><span>{row.url ?? row.command}</span></div></> },
    { key: 'health', label: t('Last test'), cellTitle: (row) => row.healthMessage ?? formatDateTime(row.lastProbeUtc), render: (row) => <><HealthBadge server={row} />{row.lastProbeUtc && <span className="text-dim"> {formatRelativeTime(row.lastProbeUtc)}</span>}</> },
    { key: 'tools', label: t('Tools'), headerTitle: t('How many of its tools a run may use, of those the last test found.'), render: (row) => (row.probedTools.length === 0 && row.allowedTools.length === 0 ? <span className="text-dim">-</span> : row.allowedTools.length === 0 ? t('All {{count}}', { count: row.probedTools.length }) : row.probedTools.length === 0 ? String(row.allowedTools.length) : t('{{shown}} of {{total}}', { shown: row.allowedTools.length, total: row.probedTools.length })) },
  ];

  return (
    <div>
      <PageHeader title={t('Tool Servers')} subtitle={t('Programs that give employees more tools than Armada\'s own, over MCP. An employee has one only when you give it on the employee\'s page.')} actions={add} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      {table.loaded && !table.error && table.total === 0
        ? <EmptyState title={t('There are no tool servers yet.')} actions={add || undefined}>{admin ? t('Add one when an employee needs a tool Armada does not have, such as a search index or a ticket system.') : t('An administrator can add one when an employee needs a tool Armada does not have.')}</EmptyState>
        : <DataTable tableKey="tool-servers" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(toolServerHref(row.id))} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Tool Servers')} />}
      {adding && <ToolServerFormDialog onClose={() => setAdding(false)} onSaved={(saved) => { setAdding(false); pushToast('success', t('{{name}} is saved.', { name: saved.name })); navigate(toolServerHref(saved.id)); }} />}
    </div>
  );
}
