import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { enumerateChatPosts } from 'armada-ai-client';
import type { PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { conversationPath } from '../../lib/askNavigation';
import { chatPostBadge } from '../../lib/chat';
import { FREEZES_PATH } from '../../lib/freezes';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { useServerTable } from '../../lib/useServerTable';
import Pagination from '../shared/Pagination';
import { ErrorState } from '../shared/StateBlocks';
import WordBadge from '../shared/WordBadge';
import './Chat.css';

/** What Armada posted through a connection, newest first, and why something did not arrive. */
export default function ChatPostsCard({ connectionId, changes }: { connectionId: string; changes: number }) {
  const { t, formatRelativeTime, formatDateTime } = useLocale();
  const [lost, setLost] = useState(false);
  const read = useCallback((page: PageParams) => enumerateChatPosts(page, { connectionId, ...(lost ? { state: 'Undelivered' as const } : {}) }), [connectionId, lost]);
  const table = useServerTable(read, 'chat-posts', t('The messages could not be read.'), 10);
  useLiveRefresh(['chat.'], () => void table.reload());
  // A post that arrived raises no event, so the page counts what it did itself.
  const { reload } = table;
  useEffect(() => { if (changes > 0) void reload(); }, [changes, reload]);
  return (
    <section className="card artifact-card" aria-labelledby="chat-posts">
      <div className="authority-sections-head">
        <h3 id="chat-posts">{t('Last messages')}</h3>
        <label className="checkbox-row"><input type="checkbox" checked={lost} onChange={(event) => setLost(event.target.checked)} /> <span>{t('Only those not delivered')}</span></label>
      </div>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      {table.loaded && table.total === 0 && <p className="text-dim">{lost ? t('Everything was delivered.') : t('Armada has posted nothing yet.')}</p>}
      <ul className="chat-posts">
        {table.rows.map((post) => (
          <li key={post.id}>
            <WordBadge badge={chatPostBadge(post)} /> <time className="text-dim" dateTime={post.createdUtc} title={formatDateTime(post.sentUtc ?? post.createdUtc)}>{formatRelativeTime(post.sentUtc ?? post.createdUtc)}</time>
            {post.authorName && <span className="text-dim"> · {post.authorName}</span>}{post.conversationId && <> · <Link to={conversationPath(post.conversationId)}>{t('Open the conversation')}</Link></>}
            <p>{post.text.length > 240 ? `${post.text.slice(0, 240)}...` : post.text}</p>
            {post.error && post.state !== 'Sent' && <p className={post.state === 'Undelivered' ? 'chat-field-problem' : 'text-dim'}>{t(post.error)} {post.errorCode === 'frozen' && <Link to={FREEZES_PATH}>{t('See freezes')}</Link>}</p>}
          </li>
        ))}
      </ul>
      {table.total > table.rows.length && <Pagination {...table.pagination} />}
    </section>
  );
}
