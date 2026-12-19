import { useState } from 'react';
import { apiErrorMessage, createChatLink } from 'armada-ai-client';
import type { ChatConnection, ChatLink } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { CHAT_PROVIDER_TEXT, DIRECT_CHANNEL } from '../../lib/chat';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useExecutiveChoices } from '../../lib/useExecutiveChoices';
import OpenInChat from './OpenInChat';

interface SayHelloProps {
  connection: ChatConnection;
  links: readonly ChatLink[];
  onChanged: () => void;
}

/** The last step of the setup: write to the executive that answers direct messages, or choose one first. */
export default function SayHello({ connection, links, onChanged }: SayHelloProps) {
  const { t } = useLocale();
  const executives = useExecutiveChoices();
  const employeeName = useEmployeeNames(links.map((link) => link.employeeId));
  const [chosen, setChosen] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const direct = links.find((link) => link.channelId === DIRECT_CHANNEL && link.kind === 'Office' && link.enabled);
  const service = CHAT_PROVIDER_TEXT[connection.provider];
  if (direct) {
    return (
      <>
        <p>{t('Write to the app in {{service}}, for example: What are you working on? {{name}} answers there.', { service, name: employeeName(direct.employeeId) ?? '' })}</p>
        <OpenInChat connection={connection} />
      </>
    );
  }

  const executive = chosen || executives?.[0]?.id || '';
  async function choose() {
    try {
      setBusy(true);
      setError('');
      await createChatLink({ connectionId: connection.id, channelId: DIRECT_CHANNEL, kind: 'Office', employee: executive });
      onChanged();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The channel could not be linked.')));
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      {error && <p className="alert alert-error" role="alert">{error}</p>}
      <p>{t('Choose who answers when you write to the app.')}</p>
      <div className="chat-buttons">
        <select aria-label={t('Executive')} value={executive} onChange={(event) => setChosen(event.target.value)} disabled={busy}>
          {(executives ?? []).map((row) => <option key={row.id} value={row.id}>{row.title ? `${row.name} (${row.title})` : row.name}</option>)}
        </select>
        <button type="button" className="btn btn-primary" disabled={busy || !executive} onClick={() => void choose()}>{t('Save')}</button>
      </div>
    </>
  );
}
