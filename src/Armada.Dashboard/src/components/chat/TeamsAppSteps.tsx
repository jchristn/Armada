import { useEffect, useState } from 'react';
import { getSettings } from 'armada-ai-client';
import type { ChatConnection } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { chatAppUrl } from '../../lib/chat';
import { isPrivateAddress } from '../../lib/triggers';
import CopyButton from '../shared/CopyButton';
import './Chat.css';

/** What is left to do at Microsoft after the credentials work: the way in, and the app that people install. */
export default function TeamsAppSteps({ connection }: { connection: ChatConnection }) {
  const { t } = useLocale();
  const [base, setBase] = useState(window.location.origin);
  useEffect(() => { getSettings().then((settings) => { if (settings.a2A?.publicBaseUrl) setBase(settings.a2A.publicBaseUrl); }).catch(() => undefined); }, []);
  const address = connection.inboundPath ? `${base.replace(/\/+$/, '')}${connection.inboundPath}` : null;
  const reachable = !!address && address.startsWith('https://') && !isPrivateAddress(address);
  return (
    <>
      {address && <p>{t('The messaging endpoint of the bot:')}</p>}
      {address && <p className="card-address"><code>{address}</code> <CopyButton text={address} /></p>}
      {address && !reachable && <p className="alert alert-warning" role="note">{t('Microsoft cannot reach this address. Put the public https address of this Admiral before {{path}}, or the address the proxy gives it.', { path: connection.inboundPath ?? '' })} <a href="https://github.com/jchristn/Armada/blob/main/docs/TRIGGERS.md#through-the-proxy" target="_blank" rel="noopener noreferrer">{t('Find the address to use')}</a></p>}
      <ol>
        <li>{t('Open the Teams Developer Portal and make a new app, or open the one you have.')}</li>
        <li>{t('Under App features, choose Bot and enter the Application (client) ID: {{id}}', { id: connection.appId ?? '' })} {connection.appId && <CopyButton text={connection.appId} />}</li>
        <li>{address ? t('At the bot, choose the endpoint address and paste the one above.') : t('At the bot, choose Socket mode.')}</li>
        <li>{t('Let the bot work in a team, in a personal chat and in a group chat. For channels that Armada should read whole, add the permission ChannelMessage.Read.Group.')}</li>
        <li>{t('Install the app in your team and for yourself.')}</li>
      </ol>
      <div className="chat-buttons"><a className="btn btn-sm" href={chatAppUrl(connection)} target="_blank" rel="noopener noreferrer">{t('Open the Teams Developer Portal')}</a></div>
    </>
  );
}
