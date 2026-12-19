import { useId, useState, type FormEvent } from 'react';
import { apiErrorMessage, createChatConnection, updateChatConnection } from 'armada-ai-client';
import type { ChatConnection, ChatProvider } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { chatConnectionBody, chatConnectionForm, chatConnectionReady, chatFieldProblem, type ChatConnectionForm } from '../../lib/chat';
import './Chat.css';

type SecretField = 'botToken' | 'appToken' | 'clientSecret';

interface ChatConnectFormProps {
  provider: ChatProvider;
  delivery?: ChatConnection['delivery'];
  /** The stored connection, when one is changed. Its credentials stay unless new ones are typed. */
  connection?: ChatConnection;
  onSaved: (connection: ChatConnection) => void;
  onCancel: () => void;
  /** Already-localized; Cancel when it is left out. */
  cancelLabel?: string;
}

/** The name and the credentials of a connection, each field with where to find it. */
export default function ChatConnectForm({ provider, delivery, connection, onSaved, onCancel, cancelLabel }: ChatConnectFormProps) {
  const { t } = useLocale();
  const fieldId = useId();
  const [draft, setDraft] = useState<ChatConnectionForm>(() => chatConnectionForm(provider, connection));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const form = { ...draft, delivery: delivery ?? draft.delivery };
  const change = (part: Partial<ChatConnectionForm>) => setDraft((current) => ({ ...current, ...part }));

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!chatConnectionReady(form, !!connection)) return;
    try {
      setBusy(true);
      setError('');
      const body = chatConnectionBody(form, !!connection);
      onSaved(connection ? await updateChatConnection(connection.id, body) : await createChatConnection(body));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The connection could not be saved.')));
      setBusy(false);
    }
  }

  function field(name: SecretField | 'workspaceId' | 'appId', label: string, help: string) {
    const secret = name !== 'workspaceId' && name !== 'appId';
    const problem = chatFieldProblem(name, form[name]);
    return (
      <div className="form-field chat-field">
        <label htmlFor={`${fieldId}-${name}`}>{t(label)}</label>
        <input id={`${fieldId}-${name}`} aria-describedby={`${fieldId}-${name}-help`} type={secret ? 'password' : 'text'} className="mono" value={form[name]} onChange={(event) => change({ [name]: event.target.value })} disabled={busy} autoComplete="off" spellCheck={false}
          required={!connection || !secret} placeholder={connection && secret ? t('Leave empty to keep the stored one') : undefined} aria-invalid={!!problem} />
        <span id={`${fieldId}-${name}-help`} className={problem ? 'chat-field-problem' : 'text-dim'} role="status">{problem ? t(problem) : t(help)}</span>
      </div>
    );
  }

  return (
    <form className="form-stack" onSubmit={(event) => void submit(event)} autoComplete="off">
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {provider === 'Slack' ? (
        <>
          {field('appToken', 'App-level token', 'In the Slack app: Basic Information, App-Level Tokens, Generate. Give it the scope connections:write.')}
          {field('botToken', 'Bot token', 'In the Slack app: OAuth & Permissions. Slack shows it after you install the app in the workspace.')}
        </>
      ) : (
        <>
          {field('workspaceId', 'Directory (tenant) ID', 'On the Overview page of the app registration in Microsoft Entra.')}
          {field('appId', 'Application (client) ID', 'On the same page.')}
          {field('clientSecret', 'Client secret', 'Certificates & secrets, New client secret. Copy its Value, not its ID.')}
          <label className="form-field"><span>{t('The secret ends on (optional)')}</span><input type="date" value={form.secretExpires} onChange={(event) => change({ secretExpires: event.target.value })} disabled={busy} /></label>
          <p className="text-dim">{t('With the date that Microsoft shows, Armada warns you before the secret stops working.')}</p>
        </>
      )}
      <label className="form-field"><span>{t('Name in Armada')}</span><input type="text" value={form.name} onChange={(event) => change({ name: event.target.value })} disabled={busy} required maxLength={128} /></label>
      <p className="text-dim">{t('Armada keeps them in the vault and never shows them again.')}</p>
      <div className="chat-buttons">
        <button type="submit" className="btn btn-primary" disabled={busy || !chatConnectionReady(form, !!connection)}>{busy ? t('Saving...') : connection ? t('Save') : t('Connect')}</button>
        <button type="button" className="btn" onClick={onCancel} disabled={busy}>{cancelLabel ?? t('Cancel')}</button>
      </div>
    </form>
  );
}
