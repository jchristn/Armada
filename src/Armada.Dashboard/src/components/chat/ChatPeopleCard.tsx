import { useCallback, useState } from 'react';
import { apiErrorMessage, enumerateChatPeople, unlinkChatPerson } from 'armada-ai-client';
import type { ChatConnection, ChatPerson, PageParams } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import ConfirmDialog from '../shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import { ErrorState } from '../shared/StateBlocks';
import MyChatAccount from './MyChatAccount';

interface ChatPeopleCardProps {
  connection: ChatConnection;
  /** Whether the signed-in person's own account is shown here; during the setup it is a step of its own. */
  withMine: boolean;
  onLinked: (linked: boolean) => void;
}

/** Which chat account acts as which person. An admin sees everybody, and can unlink them. */
export default function ChatPeopleCard({ connection, withMine, onLinked }: ChatPeopleCardProps) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const { pushToast } = useNotifications();
  const userName = useUserNames();
  const [asking, setAsking] = useState<ChatPerson | null>(null);
  const [problem, setProblem] = useState('');
  const read = useCallback((page: PageParams) => enumerateChatPeople(page, { connectionId: connection.id }), [connection.id]);
  const table = useServerTable(read, 'chat-people', t('The linked people could not be read.'), 10);
  useLiveRefresh(['chat.'], () => void table.reload());

  async function unlink() {
    const person = asking;
    if (!person) return;
    setAsking(null);
    try {
      await unlinkChatPerson(person.id);
      setProblem('');
      pushToast('warning', t('{{name}} is not linked any more.', { name: person.accountName || person.accountId }));
      void table.reload();
    } catch (err: unknown) {
      setProblem(apiErrorMessage(err, t('The account could not be unlinked.')));
    }
  }

  const columns: DataTableColumn<ChatPerson>[] = [
    { key: 'account', label: t('Chat account'), required: true, render: (row) => row.accountName || <code>{row.accountId}</code> },
    { key: 'user', label: t('Person in Armada'), render: (row) => userName(row.userId) ?? row.userId },
    { key: 'seen', label: t('Last message'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastSeenUtc), render: (row) => (row.lastSeenUtc ? formatRelativeTime(row.lastSeenUtc) : t('None yet')) },
    { key: 'act', label: t('Actions'), interactive: true, render: (row) => <button type="button" className="btn btn-sm" onClick={() => setAsking(row)} aria-label={t('Unlink {{name}}', { name: row.accountName || row.accountId })}>{t('Unlink')}</button> },
  ];
  return (
    <section className="card artifact-card" aria-labelledby="chat-people">
      <h3 id="chat-people">{t('People')}</h3>
      <p className="text-dim">{t('Only linked people are heard, with the rights they have in Armada. Writing yes in a channel approves nothing.')}</p>
      {withMine && connection.enabled && <MyChatAccount connection={connection} onlyWhenMissing={admin} onLinked={onLinked} />}
      {problem && <p className="alert alert-error" role="alert">{problem}</p>}
      {admin && table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      {admin && table.total > 0 && <DataTable tableKey="chat-people" columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} ariaLabel={t('Linked people')} emptyMessage={t('Nobody linked an account yet.')} />}
      <ConfirmDialog open={!!asking} title={t('Unlink {{name}}?', { name: asking?.accountName || asking?.accountId || '' })} message={t('It works at once: what this account writes counts as text from a stranger. The person can link it again.')} confirmLabel={t('Unlink')} danger onConfirm={() => void unlink()} onCancel={() => setAsking(null)} />
    </section>
  );
}
