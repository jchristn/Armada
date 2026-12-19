import { useEffect, useState } from 'react';
import { apiErrorMessage, getChatManifest } from 'armada-ai-client';
import type { ChatAppManifest } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import CopyButton from '../shared/CopyButton';
import './Chat.css';

/** Make the Slack app from the server's manifest: Slack opens with it filled in, or a person pastes it. */
export default function SlackAppStep({ onNext }: { onNext: () => void }) {
  const { t } = useLocale();
  const [manifest, setManifest] = useState<ChatAppManifest | null>(null);
  const [error, setError] = useState('');
  useEffect(() => {
    getChatManifest('Slack').then(setManifest, (err: unknown) => setError(apiErrorMessage(err, t('The manifest could not be read.'))));
  }, [t]);
  return (
    <>
      {error && <p className="alert alert-error" role="alert">{error}</p>}
      <p>{t('Slack opens with everything filled in. Choose your workspace, then Create, then Install to Workspace.')}</p>
      <div className="chat-buttons">
        {manifest && <a className="btn" href={manifest.createUrl} target="_blank" rel="noopener noreferrer">{t('Create the app in Slack')}</a>}
        <button type="button" className="btn btn-primary" onClick={onNext}>{t('Continue')}</button>
      </div>
      {manifest && (
        <details>
          <summary>{t('Or paste the manifest yourself')}</summary>
          <p className="text-dim">{t('On Slack\'s page for apps, choose Create New App, From a manifest, and paste this.')} <CopyButton text={manifest.content} title={t('Copy the manifest')} /></p>
          <pre className="chat-manifest" tabIndex={0}>{manifest.content}</pre>
        </details>
      )}
    </>
  );
}
