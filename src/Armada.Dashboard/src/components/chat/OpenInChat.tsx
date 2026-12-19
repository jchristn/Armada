import type { ChatConnection } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { CHAT_PROVIDER_TEXT, chatDirectUrl } from '../../lib/chat';

/** Where the direct messages with the app are: a link, or words when the service has none for it. */
export default function OpenInChat({ connection }: { connection: ChatConnection }) {
  const { t } = useLocale();
  const url = chatDirectUrl(connection);
  if (url) return <div><a className="btn" href={url} target="_blank" rel="noopener noreferrer">{t('Open it in {{service}}', { service: CHAT_PROVIDER_TEXT[connection.provider] })}</a></div>;
  return connection.provider === 'Slack' ? <span className="text-dim">{t('In Slack it stands on the left, under Apps.')}</span> : null;
}
