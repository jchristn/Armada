import { useState, type FormEvent } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { apiErrorMessage, createChatConnection, createChatLink, enumerateChatConnections } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { ChatProvider } from 'armada-ai-client/types/models';
import ChatCredentialField from '../components/chat/ChatCredentialField';
import ChatStep from '../components/chat/ChatStep';
import SlackAppStep from '../components/chat/SlackAppStep';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState } from '../components/shared/StateBlocks';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { CHAT_PATH, CHAT_PROVIDER_TEXT, chatConnectionBody, chatConnectionForm, chatConnectionHref, chatConnectionReady, chatFreeName, DIRECT_CHANNEL, type ChatConnectionForm } from '../lib/chat';
import { isPrivateAddress } from '../lib/triggers';
import { useExecutiveChoices } from '../lib/useExecutiveChoices';

const DEVELOPER_PORTAL = 'https://dev.teams.microsoft.com/home';
const ENTRA = 'https://entra.microsoft.com/#view/Microsoft_AAD_IAM/TenantOverview.ReactView';

/** Microsoft can call this Admiral only at a public https address. */
function hasPublicAddress(): boolean {
  return window.location.protocol === 'https:' && !isPrivateAddress(window.location.origin);
}

/** Connect Slack or Teams on one page: make the app there, paste its credentials, say who answers. The connection's own page shows the rest. */
export default function ChatConnectionCreate() {
  const { t } = useLocale();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const { isAdmin, isTenantAdmin } = useAuth();
  const provider: ChatProvider = params.get('provider') === 'Teams' ? 'Teams' : 'Slack';
  const teams = provider === 'Teams';
  const executives = useExecutiveChoices();
  const [draft, setDraft] = useState<ChatConnectionForm>(() => ({ ...chatConnectionForm(provider), ...(teams && !hasPublicAddress() ? { delivery: 'Socket' as const } : {}) }));
  const [chosen, setChosen] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const change = (part: Partial<ChatConnectionForm>) => setDraft((current) => ({ ...current, ...part }));
  const executive = chosen || executives?.[0]?.id || '';
  const title = t('Connect {{service}}', { service: CHAT_PROVIDER_TEXT[provider] });
  const header = <PageHeader breadcrumb={[{ label: t('Chat'), to: CHAT_PATH }, { label: title }]} title={title} />;
  if (!isAdmin && !isTenantAdmin) return <div>{header}<EmptyState title={t('Only an admin connects a chat service.')}>{t('Ask an admin of your organization to do it.')}</EmptyState></div>;

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!chatConnectionReady(draft)) return;
    try {
      setBusy(true);
      setError('');
      const taken = (await listAll(enumerateChatConnections)).objects.map((row) => row.name);
      const saved = await createChatConnection({ ...chatConnectionBody(draft), name: chatFreeName(provider, taken) });
      // Without it the connection's page asks who answers, so a failure here needs no words.
      if (executive) await createChatLink({ connectionId: saved.id, channelId: DIRECT_CHANNEL, kind: 'Office', employee: executive }).catch(() => undefined);
      navigate(chatConnectionHref(saved.id), { replace: true });
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The connection could not be saved.')));
      setBusy(false);
    }
  }

  const field = { form: draft, onChange: change, disabled: busy };
  return (
    <div>
      {header}
      <form className="card" onSubmit={(event) => void submit(event)} autoComplete="off">
        <ol className="chat-steps">
          {teams ? (
            <>
              <ChatStep level={3} title={t('Make the bot')} state="open">
                <p>{t('In the Teams Developer Portal, choose Tools, Bot management, New Bot. Give it any name, then open it.')}</p>
                <a className="btn" href={DEVELOPER_PORTAL} target="_blank" rel="noopener noreferrer">{t('Open the Teams Developer Portal')}</a>
                <ChatCredentialField name="appId" {...field} help={t('The portal shows it at the bot.')} />
                <ChatCredentialField name="clientSecret" {...field} help={t('Under Client secrets, add one and copy it. Microsoft shows it only once.')} />
                <label className="form-field"><span>{t('The secret ends on (optional)')}</span><input type="date" value={draft.secretExpires} onChange={(event) => change({ secretExpires: event.target.value })} disabled={busy} /></label>
              </ChatStep>
              <ChatStep level={3} title={t('Say which organization it is in')} state="open">
                <ChatCredentialField name="workspaceId" {...field} help={t('In Microsoft Entra, on the page Overview.')} />
                <a className="btn" href={ENTRA} target="_blank" rel="noopener noreferrer">{t('Open Microsoft Entra')}</a>
              </ChatStep>
              <ChatStep level={3} title={t('Choose how messages reach Armada')} state="open">
                <fieldset className="form-fieldset choice-list">
                  <legend className="sr-only">{t('Choose how messages reach Armada')}</legend>
                  <label className="checkbox-row"><input type="radio" name="chat-delivery" checked={draft.delivery === 'Socket'} onChange={() => change({ delivery: 'Socket' })} disabled={busy} /> <span><strong>{t('Armada asks for them')}</strong> <span className="text-dim">{t('Works anywhere. It is a preview of Microsoft, called Socket mode, and can change.')}</span></span></label>
                  <label className="checkbox-row"><input type="radio" name="chat-delivery" checked={draft.delivery === 'Https'} onChange={() => change({ delivery: 'Https' })} disabled={busy} /> <span><strong>{t('Microsoft sends them')}</strong> <span className="text-dim">{t('This Admiral needs a public https address.')}</span></span></label>
                </fieldset>
                {draft.delivery === 'Socket' && <p>{t('Now turn on Socket mode: in the portal, at the bot, choose Configure, then Socket mode, and save.')}</p>}
              </ChatStep>
            </>
          ) : (
            <>
              <ChatStep level={3} title={t('Create the app')} state="open"><SlackAppStep /></ChatStep>
              <ChatStep level={3} title={t('Copy two tokens from its pages')} state="open">
                <ChatCredentialField name="appToken" {...field} help={t('Basic Information, App-Level Tokens, Generate Token and Scopes. Any name, the scope connections:write, Generate.')} />
                <ChatCredentialField name="botToken" {...field} help={t('OAuth & Permissions, Install to your workspace, Allow. Then copy the Bot User OAuth Token.')} />
              </ChatStep>
            </>
          )}
          {!!executives && executives.length > 1 && (
            <ChatStep level={3} title={t('Choose who answers you')} state="open">
              <select aria-label={t('Executive')} value={executive} onChange={(event) => setChosen(event.target.value)} disabled={busy}>
                {executives.map((row) => <option key={row.id} value={row.id}>{row.title ? `${row.name} (${row.title})` : row.name}</option>)}
              </select>
            </ChatStep>
          )}
        </ol>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <button type="submit" className="btn btn-primary" disabled={busy || !chatConnectionReady(draft)}>{busy ? t('Connecting') : t('Connect')}</button>
      </form>
    </div>
  );
}
