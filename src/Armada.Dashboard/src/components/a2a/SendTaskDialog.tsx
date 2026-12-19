import { useState, type FormEvent } from 'react';
import { apiErrorMessage, createAgentTask } from 'armada-ai-client';
import type { AgentTask, Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import DialogShell from '../shared/DialogShell';

/** Send a remote employee a task: the text goes to the agent behind it, and the answer comes back as the task's result. */
export default function SendTaskDialog({ employee, onClose, onSent }: { employee: Employee; onClose: () => void; onSent: (task: AgentTask) => void }) {
  const { t } = useLocale();
  const [text, setText] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function send(event: FormEvent) {
    event.preventDefault();
    if (!text.trim() || busy) return;
    try {
      setBusy(true);
      setError('');
      onSent(await createAgentTask({ employee: employee.id, text: text.trim() }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The task could not be sent.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={t('Send a task to {{name}}', { name: employee.name })} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="send-task-form" className="btn btn-primary" disabled={busy || !text.trim()}>{busy ? t('Sending...') : t('Send')}</button>
        </>
      )}>
      <form id="send-task-form" className="form-stack" onSubmit={(event) => void send(event)}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <label className="form-field">
          <span>{t('What should it do or answer?')}</span>
          <textarea rows={6} value={text} onChange={(event) => setText(event.target.value)} disabled={busy} aria-describedby="send-task-note" />
        </label>
        <p id="send-task-note" className="text-dim">{t('This text leaves Armada and goes to the agent behind {{name}}. The agent sees nothing else, so write down what it needs to know. Its answer is the result of the task.', { name: employee.name })}</p>
      </form>
    </DialogShell>
  );
}
