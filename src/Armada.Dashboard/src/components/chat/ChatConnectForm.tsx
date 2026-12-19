import { useState, type FormEvent } from 'react';
import { apiErrorMessage, updateChatConnection } from 'armada-ai-client';
import type { ChatConnection } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { chatConnectionBody, chatConnectionForm, chatConnectionReady, type ChatConnectionForm } from '../../lib/chat';
import ChatCredentialField from './ChatCredentialField';
import './Chat.css';

interface ChatConnectFormProps {
  connection: ChatConnection;
  onSaved: (connection: ChatConnection) => void;
  onCancel: () => void;
}

/** Change the name and the credentials of a connection. A credential stays unless a new one is typed. */
export default function ChatConnectForm({ connection, onSaved, onCancel }: ChatConnectFormProps) {
  const { t } = useLocale();
  const [form, setForm] = useState<ChatConnectionForm>(() => chatConnectionForm(connection.provider, connection));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const change = (part: Partial<ChatConnectionForm>) => setForm((current) => ({ ...current, ...part }));
  const field = { form, onChange: change, disabled: busy, stored: true };

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!chatConnectionReady(form, true)) return;
    try {
      setBusy(true);
      setError('');
      onSaved(await updateChatConnection(connection.id, chatConnectionBody(form, true)));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The connection could not be saved.')));
      setBusy(false);
    }
  }

  return (
    <form className="form-stack" onSubmit={(event) => void submit(event)} autoComplete="off">
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {connection.provider === 'Slack' ? (
        <>
          <ChatCredentialField name="appToken" {...field} help={t('In the Slack app: Basic Information, App-Level Tokens.')} />
          <ChatCredentialField name="botToken" {...field} help={t('In the Slack app: OAuth & Permissions.')} />
        </>
      ) : (
        <>
          <ChatCredentialField name="appId" {...field} />
          <ChatCredentialField name="clientSecret" {...field} help={t('In the Teams Developer Portal: Tools, Bot management, the bot, Client secrets.')} />
          <label className="form-field"><span>{t('The secret ends on (optional)')}</span><input type="date" value={form.secretExpires} onChange={(event) => change({ secretExpires: event.target.value })} disabled={busy} /></label>
          <ChatCredentialField name="workspaceId" {...field} />
        </>
      )}
      <label className="form-field"><span>{t('Name in Armada')}</span><input type="text" value={form.name} onChange={(event) => change({ name: event.target.value })} disabled={busy} required maxLength={128} /></label>
      <div className="chat-buttons">
        <button type="submit" className="btn btn-primary" disabled={busy || !chatConnectionReady(form, true)}>{busy ? t('Saving...') : t('Save')}</button>
        <button type="button" className="btn" onClick={onCancel} disabled={busy}>{t('Cancel')}</button>
      </div>
    </form>
  );
}
