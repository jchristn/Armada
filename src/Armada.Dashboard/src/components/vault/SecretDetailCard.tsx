import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateSecretUses, getSecret, listRegistries } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { PackageRegistry, Secret, SecretUse } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { conversationPath } from '../../lib/askNavigation';
import { keyBadge, keyBlocksText, registryHref } from '../../lib/registries';
import { releaseHref } from '../../lib/releases';
import { SECRET_EXPIRY_BADGE, SECRET_KIND_TEXT, secretPlaceText } from '../../lib/secrets';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import WordBadge from '../shared/WordBadge';
import SecretGrants from './SecretGrants';
import '../artifacts/Artifacts.css';
import CloseButton from '../shared/CloseButton';

interface SecretDetailCardProps {
  id: string;
  harborName: (id: string) => string;
  userName: (id: string | null) => string;
  onClose: () => void;
  /** Opens the form for a new value. Left out for who may not replace it. */
  onReplace?: (secret: Secret) => void;
}

const USES_SHOWN = 10;
const RUN_HREF: Record<string, (id: string) => string> = { Mission: (id) => `/missions/${encodeURIComponent(id)}`, CheckRun: (id) => `/checks/${encodeURIComponent(id)}`, Turn: conversationPath };

/** One secret: where its value lives, when it expires and what that stops, who receives it and which runs had it. Never its value. */
export default function SecretDetailCard({ id, harborName, userName, onClose, onReplace }: SecretDetailCardProps) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [secret, setSecret] = useState<Secret | null>(null);
  const [registries, setRegistries] = useState<PackageRegistry[]>([]);
  const [uses, setUses] = useState<SecretUse[] | null>(null);
  const [error, setError] = useState('');
  const load = useCallback(async () => {
    try {
      const found = await getSecret(id);
      setSecret(found);
      setError('');
      listAll(listRegistries).then((page) => setRegistries(page.objects.filter((registry) => registry.secretId === found.id))).catch(() => undefined);
      enumerateSecretUses({ secretId: found.id, maxResults: USES_SHOWN }).then((page) => setUses(page.objects)).catch(() => setUses(null));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The secret could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { setSecret(null); setUses(null); void load(); }, [load]);
  useLiveRefresh(['secret.', 'registry.'], () => void load());

  const key = registries.find((registry) => registry.key)?.key ?? null;
  const expires = secret?.expiresUtc ?? key?.expiresUtc;
  return (
    <section className="card artifact-card" aria-labelledby="secret-detail">
      <div className="authority-sections-head">
        <h3 id="secret-detail">{secret?.name ?? t('Secret')}</h3>
        <span className="row-actions">
          {secret?.location === 'Admiral' && onReplace && <button type="button" className={`btn btn-sm${secret.expiryStage !== 'None' ? ' btn-primary' : ''}`} onClick={() => onReplace(secret)} title={t('Give the secret a new value. The old one cannot be read again.')}>{t('Replace value')}</button>}
          <CloseButton onClick={onClose} />
        </span>
      </div>
      {error ? <ErrorState message={error} onRetry={() => void load()} /> : !secret ? <LoadingState /> : (
        <>
          <dl className="approval-facts">
            <div><dt>{t('Kind')}</dt><dd>{t(SECRET_KIND_TEXT[secret.kind] ?? secret.kind)}</dd></div>
            <div><dt>{t('Where the value is')}</dt><dd>{secretPlaceText(t, secret, harborName)}{secret.referenceKey && <> <code>{secret.referenceKey}</code></>}</dd></div>
            <div><dt>{t('Expires')}</dt><dd>{expires ? formatDateTime(expires) : t('No date entered')} {secret.expiryStage !== 'None' && <WordBadge badge={SECRET_EXPIRY_BADGE[secret.expiryStage]} />}</dd></div>
            {registries.length > 0 && <div><dt>{t('Opens')}</dt><dd>{registries.map((registry, index) => <span key={registry.id}>{index > 0 && ', '}<Link to={registryHref(registry.id)}>{registry.name}</Link></span>)} {registries[0] && <WordBadge badge={keyBadge(registries[0])} />}</dd></div>}
            {key && <div><dt>{t('Releases')}</dt><dd>{keyBlocksText(t, key)} {key.blockedReleaseIds.map((release, index) => <span key={release}>{index > 0 && ', '}<Link to={releaseHref(release)}><code>{release}</code></Link></span>)}</dd></div>}
            {key?.keyPageUrl && (key.window !== 'Fine' && key.window !== 'None' || key.state === 'Suspect') && <div><dt>{t('New key')}</dt><dd>{t('Make one at the registry, then choose Replace value here.')} <a href={key.keyPageUrl} target="_blank" rel="noreferrer">{t('Open the key page of the registry')}</a></dd></div>}
            {secret.valueChanges && secret.valueChanges.length > 0 && <div><dt>{t('Value written')}</dt><dd>{secret.valueChanges.slice(0, 5).map((change) => <div key={change.changeNumber}>{formatDateTime(change.setUtc)}, {change.setByUserId ? userName(change.setByUserId) : change.harborId ? harborName(change.harborId) : '-'}</div>)}</dd></div>}
            <div>
              <dt>{t('Runs that had it')}</dt>
              <dd>
                {uses === null ? '-' : uses.length === 0 ? t('None yet.') : (
                  <ul className="plain-list">
                    {uses.map((use) => (
                      <li key={use.id}><time dateTime={use.createdUtc} title={formatDateTime(use.createdUtc)}>{formatRelativeTime(use.createdUtc)}</time>, {RUN_HREF[use.runKind] ? <Link to={RUN_HREF[use.runKind](use.missionId ?? use.runId)}><code>{use.missionId ?? use.runId}</code></Link> : <code>{use.runId}</code>}, {use.harborId ? harborName(use.harborId) : t('the Admiral\'s computer')}</li>
                    ))}
                  </ul>
                )}
              </dd>
            </div>
          </dl>
          <SecretGrants secretId={secret.id} />
        </>
      )}
    </section>
  );
}
