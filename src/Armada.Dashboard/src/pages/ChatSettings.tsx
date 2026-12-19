import { useCallback } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { enumerateChatConnections } from 'armada-ai-client';
import type { ChatConnection, ChatProvider, PageParams } from 'armada-ai-client/types/models';
import ChatLinksCard from '../components/chat/ChatLinksCard';
import MyChatAccount from '../components/chat/MyChatAccount';
import DataTable, { type DataTableColumn } from '../components/shared/DataTable';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState } from '../components/shared/StateBlocks';
import WordBadge from '../components/shared/WordBadge';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { CHAT_PROVIDER_TEXT, chatConnectionHref, chatSetupHref, chatStateBadge } from '../lib/chat';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useServerTable } from '../lib/useServerTable';
import '../components/chat/Chat.css';

const NEEDS: Record<ChatProvider, string> = {
  Slack: 'You need to be allowed to add an app to the workspace.',
  Teams: 'You need to be allowed to make a bot and to add an app in Teams.',
};

/** Settings > Chat: the Slack workspaces and Teams bots, and the signed-in person's account in each. */
export default function ChatSettings() {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const navigate = useNavigate();
  const read = useCallback((page: PageParams) => enumerateChatConnections(page), []);
  const table = useServerTable(read, 'chat-connections', t('The chat connections could not be read.'));
  useLiveRefresh(['chat.'], () => void table.reload());

  const columns: DataTableColumn<ChatConnection>[] = [
    { key: 'name', label: t('Name'), required: true, interactive: true, render: (row) => <Link to={chatConnectionHref(row.id)}><strong>{row.name}</strong></Link> },
    { key: 'service', label: t('Service'), render: (row) => <>{CHAT_PROVIDER_TEXT[row.provider]}{row.workspaceName && <div className="text-dim">{row.workspaceName}</div>}</> },
    { key: 'state', label: t('State'), render: (row) => <><WordBadge badge={chatStateBadge(row)} />{row.enabled && row.lastError && <div className="text-dim">{t(row.lastError)}</div>}</> },
    { key: 'heard', label: t('Last message'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastEventUtc), render: (row) => (row.lastEventUtc ? formatRelativeTime(row.lastEventUtc) : t('None yet')) },
  ];
  const none = table.loaded && !table.error && table.total === 0;
  return (
    <div>
      <PageHeader title={t('Chat')} subtitle={t('Talk to your executives in Slack or Microsoft Teams, and follow what your employees do.')}
        actions={admin && !none && table.loaded && (['Slack', 'Teams'] as const).map((provider) => <Link key={provider} className="btn btn-sm" to={chatSetupHref(provider)}>{t('Connect {{service}}', { service: CHAT_PROVIDER_TEXT[provider] })}</Link>)} />
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      {none ? (admin ? (
        <div className="chat-choices">
          {(['Slack', 'Teams'] as const).map((provider) => (
            <section key={provider} className="card">
              <h3>{CHAT_PROVIDER_TEXT[provider]}</h3>
              <p className="text-dim">{t(NEEDS[provider])}</p>
              <Link className="btn btn-primary" to={chatSetupHref(provider)}>{t('Connect {{service}}', { service: CHAT_PROVIDER_TEXT[provider] })}</Link>
            </section>
          ))}
        </div>
      ) : <EmptyState title={t('No chat service is connected yet.')}>{t('Ask an admin of your organization to do it.')}</EmptyState>)
        : <DataTable tableKey="chat-connections" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={(row) => navigate(chatConnectionHref(row.id))} pagination={table.pagination} loading={table.loading} ariaLabel={t('Chat connections')} emptyMessage={t('No chat service is connected yet.')} />}
      {table.rows.length > 0 && <ChatLinksCard all />}
      {table.rows.length > 0 && (
        <section className="card artifact-card" aria-labelledby="chat-account">
          <h3 id="chat-account">{t('Your chat account')}</h3>
          {table.rows.filter((row) => row.enabled).map((row) => <div key={row.id} className="chat-account-row">{table.rows.length > 1 && <h4>{row.name}</h4>}<MyChatAccount connection={row} /></div>)}
        </section>
      )}
    </div>
  );
}
