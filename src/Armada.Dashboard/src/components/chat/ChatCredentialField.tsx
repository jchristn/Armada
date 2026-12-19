import { useId } from 'react';
import { useLocale } from '../../context/LocaleContext';
import { chatFieldProblem, type ChatConnectionForm } from '../../lib/chat';
import './Chat.css';

type CredentialField = 'botToken' | 'appToken' | 'clientSecret' | 'workspaceId' | 'appId';

const LABEL: Record<CredentialField, string> = { appToken: 'App-level token', botToken: 'Bot token', appId: 'Bot ID (app ID)', clientSecret: 'Client secret', workspaceId: 'Tenant ID' };

interface ChatCredentialFieldProps {
  name: CredentialField;
  form: ChatConnectionForm;
  onChange: (part: Partial<ChatConnectionForm>) => void;
  /** Already-localized: where to find it. A wrong value replaces it with what is wrong. */
  help?: string;
  /** A stored connection keeps a secret that is left empty. */
  stored?: boolean;
  disabled?: boolean;
}

/** One id or credential of a connection. It says at once when something else was pasted. */
export default function ChatCredentialField({ name, form, onChange, help, stored = false, disabled }: ChatCredentialFieldProps) {
  const { t } = useLocale();
  const id = useId();
  const secret = name !== 'workspaceId' && name !== 'appId';
  const problem = chatFieldProblem(name, form[name]);
  return (
    <div className="form-field chat-field">
      <label htmlFor={id}>{t(LABEL[name])}</label>
      <input id={id} aria-describedby={`${id}-help`} type={secret ? 'password' : 'text'} className="mono" value={form[name]} onChange={(event) => onChange({ [name]: event.target.value })} disabled={disabled} autoComplete="off" spellCheck={false}
        required={!stored || !secret} placeholder={stored && secret ? t('Leave empty to keep the stored one') : undefined} aria-invalid={!!problem} />
      <span id={`${id}-help`} className={problem ? 'chat-field-problem' : 'text-dim'} role="status">{problem ? t(problem) : help}</span>
    </div>
  );
}
