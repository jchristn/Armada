import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useLocation, useParams } from 'react-router-dom';
import { closeSupportCase, getSupportCase, replySupportCase, supportAttachmentUrl } from '../api/client';
import type { SupportCase as SupportCaseData } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { AttachmentInput } from '../components/AttachmentInput';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { Conversation } from '../components/Conversation';
import { PageHeader } from '../components/PageHeader';
import { StatusTag } from '../components/StatusTag';
import { errorMessage, formatDateTime } from '../lib/format';
import { categoryLabel, uploadAll } from '../lib/support';

export function SupportCase() {
  const { id = '' } = useParams();
  const location = useLocation();
  const initialFailed = (location.state as { failedUploads?: string[] } | null)?.failedUploads ?? [];
  const [item, setItem] = useState<SupportCaseData | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [reply, setReply] = useState('');
  const [files, setFiles] = useState<File[]>([]);
  const [failedUploads, setFailedUploads] = useState<string[]>(initialFailed);
  const [busy, setBusy] = useState(false);
  const [confirmClose, setConfirmClose] = useState(false);

  const load = useCallback(async () => {
    try {
      setItem(await getSupportCase(id));
    } catch (err) {
      setError(errorMessage(err));
    }
  }, [id]);

  useEffect(() => { load(); }, [load]);

  async function onReply(e: FormEvent) {
    e.preventDefault();
    if (!reply.trim() && files.length === 0) return;
    setBusy(true);
    setError(null);
    try {
      if (reply.trim()) await replySupportCase(id, reply.trim());
      const failed = files.length > 0 ? await uploadAll(id, files) : [];
      setFailedUploads(failed);
      setReply('');
      setFiles([]);
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  async function onClose() {
    setBusy(true);
    try {
      setItem(await closeSupportCase(id));
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
      setConfirmClose(false);
    }
  }

  if (!item) return error ? <Alert tone="error">{error}</Alert> : <Loading />;

  return (
    <div className="stack">
      <p><Link to="/support">Back to support</Link></p>
      <PageHeader title={item.Subject}
        subtitle={<>{categoryLabel(item.Category)}, opened {formatDateTime(item.CreatedUtc)}{item.UserEmail ? ` by ${item.UserEmail}` : ''}</>}
        actions={<><StatusTag value={item.Status} />{item.Status !== 'Closed' && <button type="button" className="btn btn-sm" onClick={() => setConfirmClose(true)}>Close case</button>}</>} />
      {error && <Alert tone="error">{error}</Alert>}
      {failedUploads.length > 0 && <Alert tone="error">These files did not upload: {failedUploads.join(', ')}.</Alert>}

      <section className="card">
        {item.Description && <div className="message-body case-description">{item.Description}</div>}
        <Conversation messages={item.Messages ?? []} attachments={item.Attachments ?? []} attachmentUrl={(a) => supportAttachmentUrl(id, a)} />
      </section>

      <section className="card" aria-labelledby="reply-heading">
        <h2 id="reply-heading">Reply</h2>
        {item.Status === 'Closed' && <p className="dim small">This case is closed. A reply reopens it.</p>}
        <form onSubmit={onReply} className="form">
          <div className="form-group">
            <label htmlFor="reply" className="sr-only">Your reply</label>
            <textarea id="reply" rows={5} value={reply} onChange={(e) => setReply(e.target.value)} />
          </div>
          <AttachmentInput id="reply-files" files={files} onChange={setFiles} />
          <div className="form-actions">
            <button type="submit" className="btn btn-primary" disabled={busy || (!reply.trim() && files.length === 0)}>Send</button>
          </div>
        </form>
      </section>

      {confirmClose && (
        <ConfirmDialog title="Close this case?" confirmLabel="Close case" busy={busy} onConfirm={onClose} onCancel={() => setConfirmClose(false)}>
          <p>Close it when the problem is solved. You can reply later to reopen it.</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
