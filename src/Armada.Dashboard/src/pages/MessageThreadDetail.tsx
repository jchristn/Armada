import { useCallback, useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import { apiErrorMessage, getMessageThread, sendMessage } from 'armada-ai-client';
import type { AgentMessage } from 'armada-ai-client/types/models';
import Actor, { useActorNames } from '../components/feedback/Actor';
import { THREAD_TONES } from '../components/feedback/FeedbackTables';
import RecordPlaceholder from '../components/feedback/RecordPlaceholder';
import StateTag from '../components/feedback/StateTag';
import PageHeader from '../components/shared/PageHeader';
import { ErrorState } from '../components/shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { feedbackHref, REACH_TEXT, THREAD_STATE_HELP_TEXT, THREAD_STATE_TEXT } from '../lib/feedback';
import { clipText } from '../lib/clipText';
import { lineageHref } from '../lib/lineages';
import { useLiveRefresh } from '../lib/useLiveRefresh';
import { useRecord } from '../lib/useRecord';

/** The messages shown first; a long thread opens further back on request. */
const SHOWN = 20;

/** A thread of messages between employees and people, oldest first, with who has read each, and a reply. */
export default function MessageThreadDetail() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { id = '' } = useParams();
  const [text, setText] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [limit, setLimit] = useState(SHOWN);
  const read = useCallback(() => getMessageThread(id), [id]);
  const record = useRecord(read, t('The thread could not be read.'));
  useLiveRefresh(['message.'], () => { void record.reload(); });
  const names = useActorNames((record.value?.messages ?? []).flatMap((message) => [message.senderEmployeeId, ...message.recipients.map((recipient) => recipient.employeeId)]));

  const list = feedbackHref('messages');
  const title = record.value?.thread.subject ?? t('Messages');
  const breadcrumb = [{ label: t('Messages'), to: list }, { label: record.value ? clipText(title, 60) : id }];
  if (!record.value) return <div><PageHeader breadcrumb={breadcrumb} title={title} /><RecordPlaceholder record={record} missing={t('Thread not found.')} backTo={list} backLabel={t('Open Messages')} /></div>;

  const { thread, messages } = record.value;
  const shown = messages.slice(-limit);

  async function send(event: FormEvent) {
    event.preventDefault();
    if (!text.trim() || busy) return;
    setBusy(true);
    setError('');
    try {
      await sendMessage({ messageThreadId: thread.id, body: text.trim() });
      setText('');
      void record.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The message was not sent.')));
    } finally {
      setBusy(false);
    }
  }

  const recipients = (message: AgentMessage) => message.recipients.map((recipient, index) => (
    <span key={recipient.id}>{index > 0 && ', '}<Actor employeeId={recipient.employeeId} userId={recipient.userId} name={recipient.name} names={names} />{recipient.employeeId && ` (${recipient.deliveredUtc ? t('read {{when}}', { when: formatRelativeTime(recipient.deliveredUtc) }) : t('not read yet')})`}</span>
  ));

  return (
    <div className="agent-card-tab">
      <PageHeader breadcrumb={breadcrumb} title={title} subtitle={t(THREAD_STATE_HELP_TEXT[thread.state])}
        actions={<><StateTag state={thread.state} tone={THREAD_TONES[thread.state]} label={THREAD_STATE_TEXT[thread.state]} />{thread.lineageId && <Link className="btn btn-sm" to={lineageHref(thread.lineageId)}>{t('Open the work')}</Link>}</>} />
      {record.problem && <ErrorState message={record.problem} onRetry={() => void record.reload()} />}
      {messages.length > shown.length && <p><button type="button" className="btn btn-sm" onClick={() => setLimit(limit + SHOWN)}>{t('Show earlier messages ({{count}})', { count: messages.length - shown.length })}</button></p>}
      <ol className="message-list" aria-label={t('Messages')}>
        {shown.map((message) => (
          <li key={message.id} className="card">
            <div className="message-head">
              <strong><Actor employeeId={message.senderEmployeeId} userId={message.senderUserId} name={message.senderName} names={names} /></strong>
              <time className="text-dim" dateTime={message.createdUtc} title={formatDateTime(message.createdUtc)}>{formatRelativeTime(message.createdUtc)}</time>
              {message.urgency === 'Urgent' && <span className="tag review">{t('Urgent')}</span>}
            </div>
            <p className="feedback-text">{message.bodyText}</p>
            {message.recipients.length > 0 && <p className="message-read">{t('To')} {recipients(message)}</p>}
          </li>
        ))}
      </ol>
      {thread.state !== 'Closed' && (
        <form className="card" style={{ marginTop: '1rem' }} onSubmit={(event) => void send(event)}>
          <div className="form-group">
            <label htmlFor="thread-reply">{t('Write a message')}</label>
            <textarea id="thread-reply" rows={3} value={text} disabled={busy} aria-describedby="thread-reply-note" onChange={(event) => setText(event.target.value)} />
          </div>
          {error && <div className="alert alert-error" role="alert">{error}</div>}
          <div className="authority-sections-head"><span id="thread-reply-note" className="text-dim">{t(REACH_TEXT.message)}</span><button type="submit" className="btn btn-sm btn-primary" disabled={busy || !text.trim()}>{busy ? t('Sending...') : t('Send')}</button></div>
        </form>
      )}
    </div>
  );
}
