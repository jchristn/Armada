import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getStaffCase, replyStaffCase, staffAttachmentUrl, updateStaffCase } from '../../api/client';
import type { SupportCase, SupportStatus } from '../../api/types';
import { Alert, Loading } from '../../components/Alert';
import { Conversation } from '../../components/Conversation';
import { PageHeader } from '../../components/PageHeader';
import { StatusTag } from '../../components/StatusTag';
import { useSession } from '../../context/SessionContext';
import { errorMessage, formatDateTime, humanize } from '../../lib/format';
import { categoryLabel, STATUSES } from '../../lib/support';

export function StaffCase() {
  const { id = '' } = useParams();
  const { session } = useSession();
  const [item, setItem] = useState<SupportCase | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [status, setStatus] = useState<SupportStatus>('Open');
  const [assignee, setAssignee] = useState('');
  const [body, setBody] = useState('');
  const [internal, setInternal] = useState(false);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    try {
      const c = await getStaffCase(id);
      setItem(c);
      setStatus(c.Status);
      setAssignee(c.AssignedTo ?? '');
    } catch (err) {
      setError(errorMessage(err));
    }
  }, [id]);

  useEffect(() => { load(); }, [load]);

  async function onUpdate(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await updateStaffCase(id, { Status: status, AssignedTo: assignee.trim() || null });
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  async function onReply(e: FormEvent) {
    e.preventDefault();
    if (!body.trim()) return;
    setBusy(true);
    setError(null);
    try {
      await replyStaffCase(id, body.trim(), internal);
      setBody('');
      setInternal(false);
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  if (!item) return error ? <Alert tone="error">{error}</Alert> : <Loading />;

  return (
    <div className="stack">
      <p><Link to="/staff/support">Back to the queue</Link></p>
      <PageHeader title={item.Subject} actions={<StatusTag value={item.Status} />}
        subtitle={<>{categoryLabel(item.Category)} from {item.UserEmail}, opened {formatDateTime(item.CreatedUtc)}.{' '}
          {item.AccountId && <Link to={`/staff/accounts/${encodeURIComponent(item.AccountId)}`}>Account</Link>}</>} />
      {error && <Alert tone="error">{error}</Alert>}

      <form onSubmit={onUpdate} className="card form form-inline">
        <div className="form-group">
          <label htmlFor="case-status">Status</label>
          <select id="case-status" value={status} onChange={(e) => setStatus(e.target.value as SupportStatus)}>
            {STATUSES.map((s) => <option key={s} value={s}>{humanize(s)}</option>)}
          </select>
        </div>
        <div className="form-group">
          <label htmlFor="case-assignee">Assigned to</label>
          <input id="case-assignee" type="email" value={assignee} onChange={(e) => setAssignee(e.target.value)} />
        </div>
        {session?.Email && assignee !== session.Email && (
          <button type="button" className="btn" onClick={() => setAssignee(session.Email ?? '')}>Assign to me</button>
        )}
        <button type="submit" className="btn btn-primary" disabled={busy}>Save</button>
      </form>

      <section className="card">
        {item.Description && <div className="message-body case-description">{item.Description}</div>}
        <Conversation messages={item.Messages ?? []} attachments={item.Attachments ?? []} attachmentUrl={(a) => staffAttachmentUrl(id, a)} />
      </section>

      <section className="card" aria-labelledby="staff-reply">
        <h2 id="staff-reply">{internal ? 'Add an internal note' : 'Reply to the customer'}</h2>
        <form onSubmit={onReply} className={`form${internal ? ' form-internal' : ''}`}>
          <div className="form-group">
            <label htmlFor="staff-body" className="sr-only">Message</label>
            <textarea id="staff-body" rows={5} value={body} onChange={(e) => setBody(e.target.value)} />
          </div>
          <label className="checkbox">
            <input type="checkbox" checked={internal} onChange={(e) => setInternal(e.target.checked)} />
            Internal note (staff only, the customer does not see it)
          </label>
          <div className="form-actions">
            <button type="submit" className="btn btn-primary" disabled={busy || !body.trim()}>{internal ? 'Add note' : 'Send reply'}</button>
          </div>
        </form>
      </section>
    </div>
  );
}
