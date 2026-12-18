import type { AuthorityPreview, AuthorityPreviewLine, ExecutiveCaptains } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { PERMISSION_TEXT } from '../../lib/executives';
import { serverWords } from '../../lib/serverWords';

interface AuthorityPreviewPanelProps {
  preview: AuthorityPreview;
  /** The captains it may use, when they are known. */
  captains?: ExecutiveCaptains;
}

function PermissionList({ lines }: { lines: AuthorityPreviewLine[] }) {
  const { t } = useLocale();
  return (
    <ul className="authority-preview-list">
      {lines.map((line) => (
        <li key={line.kind}>
          <strong>{t(PERMISSION_TEXT[line.kind].name)}</strong>
          {(line.grants ?? []).map((grant, index) => grant.limits.length > 0 && (
            <span key={grant.itemId ?? index} className="text-dim authority-preview-limits">
              {grant.limits.map((limit) => serverWords(t, { key: limit.textKey, params: limit.textParams }, limit.text)).join(' ')}
            </span>
          ))}
        </li>
      ))}
    </ul>
  );
}

/** What an employee may do without asking, what it asks for first, and what its authority cannot stop. Every form that gives authority shows it. */
export default function AuthorityPreviewPanel({ preview, captains }: AuthorityPreviewPanelProps) {
  const { t } = useLocale();
  const allowed = preview.lines.filter((line) => line.withoutAsking);
  const anyway = preview.lines.filter((line) => !line.withoutAsking && line.captainsCanAnyway);
  const asks = preview.lines.filter((line) => !line.withoutAsking && !line.captainsCanAnyway && line.canBeGranted);
  const containment = preview.containment;
  return (
    <div className="authority-preview">
      {captains && captains.supportApproval === 0 && (
        <p className="alert alert-warning" role="note">
          {captains.allowed === 0 ? t('No captain can run this executive yet.') : t('None of these captains can wait for your approval, so they cannot run an executive.')}
          {' '}{t('Add a captain that uses one of these: {{runtimes}}.', { runtimes: captains.supportedRuntimes.join(', ') })}
        </p>
      )}
      <h4>{t('Without asking you')}</h4>
      {allowed.length > 0 ? <PermissionList lines={allowed} /> : <p>{t('Nothing. It can read and suggest, and it asks before anything else.')}</p>}
      {asks.length > 0 && (
        <>
          <h4>{t('Asks you first')}</h4>
          <PermissionList lines={asks} />
        </>
      )}
      {anyway.length > 0 && (
        <>
          <h4>{t('Asks first, but a captain can get around it')}</h4>
          <p className="text-dim">{t('You have a captain that runs every command without asking. Such a captain can do this on its own computer whatever you choose here.')}</p>
          <PermissionList lines={anyway} />
        </>
      )}
      {containment && (
        <>
          <h4>{t('What protects your computer')}</h4>
          <p>{serverWords(t, { key: containment.protectsKey, params: null }, containment.protects)}</p>
          <p className="text-dim">{serverWords(t, { key: containment.reasonKey, params: containment.reasonParams }, containment.reason)}</p>
          {containment.recommendation && <p>{serverWords(t, { key: containment.recommendationKey, params: null }, containment.recommendation)}</p>}
        </>
      )}
      <details>
        <summary>{t('What these choices do not cover')}</summary>
        <ul className="authority-preview-list">{preview.notCovered.map((text) => <li key={text}>{t(text)}</li>)}</ul>
      </details>
    </div>
  );
}
