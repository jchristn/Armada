import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import type { ChatConnection, ChatProvider } from 'armada-ai-client/types/models';
import ChatConnectForm from '../components/chat/ChatConnectForm';
import ChatStep from '../components/chat/ChatStep';
import SlackAppStep from '../components/chat/SlackAppStep';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState } from '../components/shared/StateBlocks';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { CHAT_PATH, CHAT_PROVIDER_TEXT, chatConnectionHref } from '../lib/chat';

/** Connect Slack or Teams: make the app there, then give Armada its credentials. The connection's own page shows the rest. */
export default function ChatConnectionCreate() {
  const { t } = useLocale();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const { isAdmin, isTenantAdmin } = useAuth();
  const provider: ChatProvider = params.get('provider') === 'Teams' ? 'Teams' : 'Slack';
  const [first, setFirst] = useState(true);
  const [delivery, setDelivery] = useState<ChatConnection['delivery']>(provider === 'Teams' ? 'Https' : 'Socket');
  const service = CHAT_PROVIDER_TEXT[provider];
  const title = t('Connect {{service}}', { service });
  const header = <PageHeader breadcrumb={[{ label: t('Chat'), to: CHAT_PATH }, { label: title }]} title={title} subtitle={provider === 'Slack' ? t('Armada opens the connection itself, so it needs no public address.') : t('You need an app registration in Microsoft Entra, and the right to install an app in Teams.')} />;
  if (!isAdmin && !isTenantAdmin) return <div>{header}<EmptyState title={t('Only an admin connects a chat service.')}>{t('Ask an admin of your organization to do it.')}</EmptyState></div>;
  return (
    <div>
      {header}
      <section className="card">
        <ol className="chat-steps">
          {provider === 'Slack' ? (
            <ChatStep level={3} title={t('Create the app')} state={first ? 'open' : 'done'}>
              <SlackAppStep onNext={() => setFirst(false)} />
            </ChatStep>
          ) : (
            <ChatStep level={3} title={t('Choose how Teams reaches Armada')} state={first ? 'open' : 'done'} note={delivery === 'Https' ? t('Over https') : t('Over a socket')}>
              <fieldset className="form-fieldset choice-list">
                <legend className="sr-only">{t('Choose how Teams reaches Armada')}</legend>
                <label className="checkbox-row"><input type="radio" name="chat-delivery" checked={delivery === 'Https'} onChange={() => setDelivery('Https')} /> <span><strong>{t('Over https')}</strong> <span className="text-dim">{t('Recommended. Microsoft calls this Admiral, so it needs a public https address.')}</span></span></label>
                <label className="checkbox-row"><input type="radio" name="chat-delivery" checked={delivery === 'Socket'} onChange={() => setDelivery('Socket')} /> <span><strong>{t('Over a socket')}</strong> <span className="text-dim">{t('Needs no public address. It is a preview of Microsoft: it works only for new bots, and it can change.')}</span></span></label>
              </fieldset>
              <button type="button" className="btn btn-primary" onClick={() => setFirst(false)}>{t('Continue')}</button>
            </ChatStep>
          )}
          <ChatStep level={3} title={provider === 'Slack' ? t('Copy two tokens') : t('Register the app and copy three values')} state={first ? 'later' : 'open'}>
            {provider === 'Teams' && <a className="btn btn-sm" href="https://entra.microsoft.com/#view/Microsoft_AAD_RegisteredApps/ApplicationsListBlade" target="_blank" rel="noopener noreferrer">{t('Open the app registrations in Microsoft Entra')}</a>}
            <ChatConnectForm provider={provider} delivery={delivery} onSaved={(saved) => navigate(chatConnectionHref(saved.id), { replace: true })} onCancel={() => setFirst(true)} cancelLabel={t('Back')} />
          </ChatStep>
          <ChatStep level={3} title={provider === 'Teams' ? t('Set up the bot and link your own account') : t('Link your own chat account')} state="later" />
          <ChatStep level={3} title={t('Link a channel and send a test')} state="later" />
        </ol>
      </section>
    </div>
  );
}
