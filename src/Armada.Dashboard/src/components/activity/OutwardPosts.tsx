import { useCallback } from 'react';
import { Link } from 'react-router-dom';
import { listOutwardPosts } from 'armada-ai-client';
import type { OutwardPost, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { OUTWARD_POST_KIND_TEXT, OUTWARD_POST_STATE_BADGE } from '../../lib/publishing';
import { releaseHref } from '../../lib/releases';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import EmployeeRef from '../employees/EmployeeRef';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';
import WordBadge from '../shared/WordBadge';
import '../releases/Releases.css';

/** What was posted where outsiders read: the place, the text as it was sent, and who let it out. */
export default function OutwardPosts({ toolbarExtra }: { toolbarExtra?: React.ReactNode }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const userName = useUserNames();
  const read = useCallback((page: PageParams) => listOutwardPosts(page), []);
  const table = useServerTable(read, 'outward-posts', t('The posts could not be read.'));
  useLiveRefresh(['outward.'], () => void table.reload());

  const columns: DataTableColumn<OutwardPost>[] = [
    { key: 'when', label: t('When'), required: true, cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.createdUtc), render: (row) => formatRelativeTime(row.createdUtc) },
    { key: 'where', label: t('Where'), required: true, interactive: true, render: (row) => <>{t(OUTWARD_POST_KIND_TEXT[row.kind])}<div className="release-hash"><code>{row.channel}</code> {row.target}</div>{row.url && <a href={row.url} target="_blank" rel="noreferrer">{t('See it there')}</a>}</> },
    { key: 'text', label: t('Text'), required: true, interactive: true, render: (row) => <div className="outward-text">{row.text.length > 220 ? <details><summary>{row.text.slice(0, 160)}…</summary><p>{row.text}</p></details> : <p>{row.text}</p>}{row.redacted && <span className="text-dim">{t('Something that looked like a secret was taken out before it was sent.')}</span>}</div> },
    { key: 'who', label: t('Posted by'), render: (row) => (row.employeeId ? <EmployeeRef name={row.employeeName ?? row.employeeId} id={row.employeeId} /> : userName(row.userId) ?? row.userId ?? '-') },
    {
      key: 'approval', label: t('Approval'),
      render: (row) => (
        <>
          {!row.employeeId ? t('A person posted it.') : row.userId ? t('Approved by {{name}}', { name: userName(row.userId) ?? row.userId }) : <Link to={`/employees/${encodeURIComponent(row.employeeId)}?tab=authority`}>{t('Its permission to post')}</Link>}
          {row.afterUntrusted && <div className="text-dim">{t('It had read text from outside before.')}</div>}
        </>
      ),
    },
    { key: 'state', label: t('State'), render: (row) => { const badge = OUTWARD_POST_STATE_BADGE[row.state]; return <><WordBadge badge={badge} /><div className="text-dim">{row.message ?? t(badge.detail)}</div></>; } },
    { key: 'release', label: t('Release'), defaultHidden: true, render: (row) => (row.releaseId ? <Link to={releaseHref(row.releaseId)}>{t('Open the release')}</Link> : '-') },
  ];
  return (
    <>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="outward-posts" columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('Posts outside')} toolbarExtra={toolbarExtra} emptyMessage={t('Nothing was posted outside. An employee needs a permission to post, or a person approves each post.')} />
    </>
  );
}
