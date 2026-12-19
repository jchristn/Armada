import { useLocale } from '../../context/LocaleContext';
import './Chat.css';

/** What a thread of a feed looks like in the chat, with made-up names. Only the marks are translated: employees write as they write. */
export default function ChatThreadSample() {
  const { t } = useLocale();
  return (
    <details>
      <summary>{t('What a thread looks like')}</summary>
      <div className="chat-thread">
        <p><strong>Armada</strong><br />{t('Work: {{name}}', { name: t('Partial refunds') })}</p>
        <ul>
          <li><strong>Mia</strong> <span className="text-dim">({t('agent')})</span><br />{t('To Leo: please add the refund of one order line.')}</li>
          <li><strong>Leo</strong> <span className="text-dim">({t('agent')})</span><br />{t('To Mia: done, and the tests pass.')}</li>
          <li><strong>{t('You')}</strong><br />{t('@leo also for gift cards?')}</li>
        </ul>
      </div>
      <p className="text-dim">{t('One thread for each piece of work. What you write in a thread reaches the employees in it, or the one you name with @.')}</p>
    </details>
  );
}
