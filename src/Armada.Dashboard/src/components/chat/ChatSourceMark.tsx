import type { ChatMessageSource } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { chatSourceText } from '../../lib/chat';

/** Says that a message was written in Slack or Teams, and what became of it there since. */
export default function ChatSourceMark({ source }: { source: ChatMessageSource }) {
  const { t, formatDateTime } = useLocale();
  return (
    <>
      <span title={source.connectionName ?? undefined}>{chatSourceText(source, t)}</span>
      {source.deletedUtc ? <span title={formatDateTime(source.deletedUtc)}> · {t('deleted there since')}</span>
        : source.editedUtc && <span title={t('Armada keeps the text as it was first written.')}> · {t('changed there since')}</span>}
      {' · '}
    </>
  );
}
