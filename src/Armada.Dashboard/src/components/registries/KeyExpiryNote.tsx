import { Link } from 'react-router-dom';
import type { RegistryKeyStatus } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { keyBlocksText } from '../../lib/registries';
import { releaseHref } from '../../lib/releases';

/** Which releases a key stops, and where a person makes a new one. The item around it opens the key. */
export default function KeyExpiryNote({ status }: { status: RegistryKeyStatus }) {
  const { t } = useLocale();
  return (
    <div className="inbox-key-note" onClick={(event) => { if ((event.target as HTMLElement).closest('a')) event.stopPropagation(); }}>
      <div>{keyBlocksText(t, status)} {status.blockedReleaseIds.map((id, index) => <span key={id}>{index > 0 && ', '}<Link to={releaseHref(id)}><code>{id}</code></Link></span>)}</div>
      {status.keyPageUrl && <a href={status.keyPageUrl} target="_blank" rel="noreferrer">{t('Open the key page of the registry')}</a>}
    </div>
  );
}
