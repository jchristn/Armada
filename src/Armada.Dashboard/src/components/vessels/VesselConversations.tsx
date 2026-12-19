import { useCallback, useEffect, useRef, useState } from 'react';
import { useLocation, useNavigate } from 'react-router-dom';
import { apiErrorMessage, enumerateConversations } from 'armada-ai-client';
import type { Conversation, PageParams, Vessel } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { conversationPath } from '../../lib/askNavigation';
import { openPlanningConversation } from '../../lib/planningConversation';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useServerTable } from '../../lib/useServerTable';
import EmployeeRef from '../employees/EmployeeRef';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import ErrorModal from '../shared/ErrorModal';
import { ErrorState } from '../shared/StateBlocks';

/** The anchor of the conversations on a vessel's page; /planning?vesselId= lands here. */
export const VESSEL_CONVERSATIONS_ANCHOR = 'conversations';

/**
 * The conversations on a vessel, where the Planning tab used to be. A conversation on a vessel reads it in a reading
 * dock, whose changes are never landed; a plan made there goes to plan review.
 */
export default function VesselConversations({ vessel }: { vessel: Vessel }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const navigate = useNavigate();
  const location = useLocation();
  const ref = useRef<HTMLElement>(null);
  const [archived, setArchived] = useState(false);
  const [starting, setStarting] = useState(false);
  const [error, setError] = useState('');
  const read = useCallback((page: PageParams) => enumerateConversations({ ...page, vesselId: vessel.id, includeArchived: archived }), [vessel.id, archived]);
  const table = useServerTable(read, 'vessel-conversations', t('The conversations could not be read.'), 10);
  const employeeName = useEmployeeNames(table.rows.map((conversation) => conversation.employeeId));

  useEffect(() => {
    if (location.hash === `#${VESSEL_CONVERSATIONS_ANCHOR}`) ref.current?.scrollIntoView?.({ block: 'start' });
  }, [location.hash]);

  async function plan() {
    try {
      setStarting(true);
      await openPlanningConversation(navigate, {
        title: t('Plan work on {{vessel}}', { vessel: vessel.name }),
        vesselId: vessel.id,
        prompt: t('Help me plan a change to {{vessel}}. Read the code first, then propose small slices that can be checked one by one.', { vessel: vessel.name }),
      });
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The conversation could not be started.')));
    } finally {
      setStarting(false);
    }
  }

  const columns: DataTableColumn<Conversation>[] = [
    { key: 'title', label: t('Conversation'), required: true, render: (conversation) => <strong>{conversation.title}</strong> },
    { key: 'with', label: t('With'), render: (conversation) => (conversation.employeeId ? <EmployeeRef name={employeeName(conversation.employeeId) ?? conversation.employeeId} id={conversation.employeeId} /> : '-') },
    { key: 'messages', label: t('Messages'), cellClassName: 'text-dim', render: (conversation) => conversation.messageCount ?? 0 },
    { key: 'last', label: t('Last message'), cellClassName: 'text-dim cell-nowrap', cellTitle: (conversation) => formatDateTime(conversation.lastMessageUtc), render: (conversation) => (conversation.lastMessageUtc ? formatRelativeTime(conversation.lastMessageUtc) : '-') },
  ];

  return (
    <section ref={ref} id={VESSEL_CONVERSATIONS_ANCHOR} className="card vessel-conversations" aria-labelledby="vessel-conversations-heading">
      <div className="authority-sections-head">
        <h3 id="vessel-conversations-heading" title={t('Conversations that read this vessel. Planning happens here.')}>{t('Conversations')}</h3>
        <span className="row-actions">
          <label className="table-toolbar-check"><input type="checkbox" checked={archived} onChange={(event) => setArchived(event.target.checked)} /> {t('Show archived')}</label>
          <button type="button" className="btn btn-primary btn-sm" onClick={() => void plan()} disabled={starting} title={t('Start a conversation that reads this vessel, with a planning prompt to edit before you send it.')}>{t('Plan in a conversation')}</button>
        </span>
      </div>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey="vessel-conversations" columns={columns} rows={table.rows} rowKey={(conversation) => conversation.id} pagination={table.pagination} loading={table.loading}
        onRowClick={(conversation) => navigate(conversationPath(conversation.id))} ariaLabel={t('Conversations')}
        emptyMessage={t('No conversations on this vessel yet. Plan in a conversation to start one.')} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </section>
  );
}
