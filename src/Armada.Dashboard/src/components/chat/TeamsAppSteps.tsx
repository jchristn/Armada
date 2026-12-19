import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { apiErrorMessage, getChatManifest } from 'armada-ai-client';
import type { ChatAppManifest, ChatConnection } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { isPrivateAddress } from '../../lib/triggers';
import CopyButton from '../shared/CopyButton';
import './Chat.css';

/** What is left to do at Microsoft after the credentials work: the app to install, and for https the address of the bot. */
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
    <>
      {error && <p className="alert alert-error" role="alert">{error}</p>}
      {https && manifest && !endpoint && (
        <form className="form-stack" onSubmit={ask}>
          {manifest.note && <p className="alert alert-warning" role="note">{t('Microsoft calls this Admiral over https, so it needs the public address.')} <a href="https://github.com/jchristn/Armada/blob/main/docs/TRIGGERS.md#through-the-proxy" target="_blank" rel="noopener noreferrer">{t('Find the address to use')}</a></p>}
          <label className="form-field"><span>{t('Public address of this Admiral')}</span><input type="text" className="mono" value={address} onChange={(event) => setAddress(event.target.value)} placeholder="https://armada.example.com" spellCheck={false} required /></label>
          <div><button type="submit" className="btn btn-sm">{t('Use this address')}</button></div>
        </form>
      )}
      <ol>
        {endpoint && <li>{t('Enter this as the messaging endpoint of the bot:')} <span className="card-address"><code>{endpoint}</code> <CopyButton text={endpoint} /></span></li>}
        {!https && <li>{t('In the Teams Developer Portal, choose Socket mode for the bot.')}</li>}
        <li>{t('Import this package into the Teams Developer Portal, or upload it in Teams.')} {manifest?.package && <a className="btn btn-sm" href={`data:application/zip;base64,${manifest.package}`} download={manifest.packageFileName ?? 'armada-teams.zip'}>{t('Download the app package')}</a>}</li>
        <li>{t('Install the app in your team and for yourself.')}</li>
      </ol>
      {manifest && (
        <details>
          <summary>{t('What the app asks for')}</summary>
          <pre className="chat-manifest" tabIndex={0}>{manifest.content}</pre>
        </details>
      )}
      <div className="chat-buttons"><a className="btn btn-sm" href={manifest?.createUrl ?? 'https://dev.teams.microsoft.com/apps'} target="_blank" rel="noopener noreferrer">{t('Open the Teams Developer Portal')}</a></div>
    </>
  );
}
