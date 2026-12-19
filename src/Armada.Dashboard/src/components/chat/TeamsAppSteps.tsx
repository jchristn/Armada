import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, getChatManifest } from 'armada-ai-client';
import type { ChatAppManifest, ChatConnection } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { isPrivateAddress } from '../../lib/triggers';
import CopyButton from '../shared/CopyButton';
import './Chat.css';

/** What is left to do at Microsoft after the credentials work: how the bot delivers, and the app to install. */
export default function TeamsAppSteps({ connection }: { connection: ChatConnection }) {
  const { t } = useLocale();
  const [manifest, setManifest] = useState<ChatAppManifest | null>(null);
  const [address, setAddress] = useState(() => (window.location.protocol === 'https:' && !isPrivateAddress(window.location.origin) ? window.location.origin : ''));
  const [error, setError] = useState('');
  const { id } = connection;

  const read = useCallback(async (given?: string) => {
    try {
      setManifest(await getChatManifest('Teams', { connectionId: id, ...(given ? { address: given } : {}) }));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The app package could not be made.')));
    }
  }, [id, t]);
  useEffect(() => { void read(); }, [read]);

  function ask(event: FormEvent) {
    event.preventDefault();
    void read(address.trim() || undefined);
  }

  const https = connection.delivery === 'Https';
  const endpoint = manifest?.messagingEndpoint;
  return (
    <ol>
      {error && <p className="alert alert-error" role="alert">{error}</p>}
      {https && <li>
        {t('In the portal, at the bot, choose Configure, then HTTPS endpoint, and save this address:')}
        {endpoint && <> <span className="card-address"><code>{endpoint}</code> <CopyButton text={endpoint} /></span></>}
        {manifest && !endpoint && (
          <form className="form-stack" onSubmit={ask}>
            <label className="form-field"><span>{t('Public address of this Admiral')}</span><input type="text" className="mono" value={address} onChange={(event) => setAddress(event.target.value)} placeholder="https://armada.example.com" spellCheck={false} required /></label>
            <div className="chat-buttons" style={{ alignItems: 'center' }}><button type="submit" className="btn btn-sm">{t('Use this address')}</button> <a href="https://github.com/jchristn/Armada/blob/main/docs/CHAT.md#teams-through-the-proxy" target="_blank" rel="noopener noreferrer">{t('It has none?')}</a></div>
          </form>
        )}
      </li>}
      <li>
        {t('In the portal, choose Apps, Import app, and take this package. Then choose Preview in Teams and add the app.')}{' '}
        {manifest?.package && <a className="btn btn-sm" href={`data:application/zip;base64,${manifest.package}`} download={manifest.packageFileName ?? 'armada-teams.zip'}>{t('Download the app package')}</a>}
      </li>
    </ol>
  );
}
