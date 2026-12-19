import { useId, useState, type FormEvent } from 'react';
import { apiErrorMessage, sendMessage } from 'armada-ai-client';
import type { AgentMessage, Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { REACH_TEXT } from '../../lib/feedback';
import DialogShell from '../shared/DialogShell';

/** Leave an employee a note that it reads at its next run. */
export default function LeaveMessageDialog({ employee, onClose, onSent }: { employee: Pick<Employee, 'id' | 'name'>; onClose: () => void; onSent: (message: AgentMessage) => void }) {
  const { t } = useLocale();
  const id = useId();
  const [subject, setSubject] = useState('');
  const [body, setBody] = useState('');
  const [urgent, setUrgent] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function send(event: FormEvent) {
    event.preventDefault();
    if (!body.trim() || busy) return;
    setBusy(true);
    setError('');
    try {
      onSent(await sendMessage({ to: [employee.id], subject: subject.trim() || null, body: body.trim(), urgency: urgent ? 'Urgent' : 'Normal' }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The message was not sent.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={t('Leave {{name}} a message', { name: employee.name })} subtitle={t(REACH_TEXT.message)} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form={id} className="btn btn-primary" disabled={busy || !body.trim()}>{busy ? t('Sending...') : t('Send')}</button>
        </>
      )}>
      <form id={id} className="dialog-stack" onSubmit={(event) => void send(event)}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <div className="form-group"><label htmlFor={`${id}-subject`}>{t('Subject (optional)')}</label><input id={`${id}-subject`} value={subject} maxLength={200} disabled={busy} onChange={(event) => setSubject(event.target.value)} /></div>
        <div className="form-group"><label htmlFor={`${id}-body`}>{t('Message')}</label><textarea id={`${id}-body`} rows={6} required value={body} maxLength={16000} disabled={busy} onChange={(event) => setBody(event.target.value)} /></div>
        <label className="checkbox-row"><input type="checkbox" checked={urgent} disabled={busy} onChange={(event) => setUrgent(event.target.checked)} />{t('Urgent: read this one first')}</label>
      </form>
    </DialogShell>
  );
}
