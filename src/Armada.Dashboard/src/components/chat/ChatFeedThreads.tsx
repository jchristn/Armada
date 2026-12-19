import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateChatPosts } from 'armada-ai-client';
import type { ChatLink, ChatPost } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { chatFeedThreads, chatPlainText } from '../../lib/chat';
import { lineageHref } from '../../lib/lineages';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import './Chat.css';

const THREADS = 5;
const REPLIES = 3;
const POSTS = 100;

/** The last threads of a feed, as the channel shows them. */
export default function ChatFeedThreads({ link }: { link: ChatLink }) {
  const { t, formatRelativeTime } = useLocale();
  const [posts, setPosts] = useState<ChatPost[] | null>(null);
  const [problem, setProblem] = useState('');
  const { connectionId } = link;
  const load = useCallback(() => {
    enumerateChatPosts({ maxResults: POSTS }, { connectionId }).then((page) => { setPosts(page.objects); setProblem(''); }, (err: unknown) => setProblem(apiErrorMessage(err, t('The messages could not be read.'))));
  }, [connectionId, t]);
  useEffect(load, [load]);
  useLiveRefresh(['chat.'], load);
  if (problem) return <p className="chat-field-problem" role="alert">{problem}</p>;
  if (!posts) return <p className="text-dim">{t('Loading...')}</p>;
  const threads = chatFeedThreads(posts, link.id).slice(0, THREADS);
  if (threads.length === 0) return <p className="text-dim">{t('Nothing yet. A thread opens when employees write to each other about new work.')}</p>;
  return (
    <>
      {threads.map(({ opening, replies }) => (
        <div key={opening.id} className="chat-thread">
          <p>{opening.lineageId && !opening.authorName ? <Link to={lineageHref(opening.lineageId)}>{chatPlainText(opening.text)}</Link> : <>{opening.authorName && <><strong>{opening.authorName}</strong><br /></>}{chatPlainText(opening.text)}</>} <span className="text-dim">{formatRelativeTime((replies[replies.length - 1] ?? opening).createdUtc)}</span></p>
          {replies.length > REPLIES && <p className="text-dim">{t('{count, plural, one {# earlier message} other {# earlier messages}}', { count: replies.length - REPLIES })}</p>}
          <ul>
            {replies.slice(-REPLIES).map((post) => <li key={post.id}>{post.authorName && <><strong>{post.authorName}</strong>{post.employeeId && <span className="text-dim"> ({t('agent')})</span>}<br /></>}{chatPlainText(post.text)}{post.state === 'Undelivered' && <span className="chat-field-problem"> {t('Not delivered')}</span>}</li>)}
          </ul>
        </div>
      ))}
    </>
  );
}
