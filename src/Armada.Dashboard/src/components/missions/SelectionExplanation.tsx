import { Link } from 'react-router-dom';
import { useLocale } from '../../context/LocaleContext';
import type { CaptainSelectionCandidateView, CaptainSelectionStrategy, CaptainTarget, CaptainTargetSource, RuntimeLogin } from 'armada-ai-client/types/models';
import { describeCaptainTarget, STRATEGY_TEXT } from '../../lib/captainTarget';
import { captainNameBesideLogin, loginIdentity, LOGIN_STATUS_TEXT } from '../../lib/runtimeLogins';
import { routingBucketLabel, runsAsBandText, targetSourceText } from '../../lib/usageSelection';
import './SelectionExplanation.css';
import { percentOf } from '../../lib/numbers';

/** The 1.6.0 explanation fields a decision or preview carries. */
export interface SelectionExplanationFields {
  target?: CaptainTarget | null;
  targetSource?: CaptainTargetSource | null;
  effectiveStrategy?: CaptainSelectionStrategy | null;
  strategySource?: CaptainTargetSource | null;
  selectedLoginId?: string | null;
  selectedBand?: CaptainSelectionCandidateView['band'] | null;
  selectedAvailablePercent?: number | null;
  selectedRoutingBucket?: string | null;
  selectedCaptainId?: string | null;
  selectedCaptainName?: string | null;
}

/** True when the decision recorded any 1.6.0 explanation (older decisions have none). */
export function hasExplanation(fields: SelectionExplanationFields | null | undefined): boolean {
  if (!fields) return false;
  return !!(fields.target || fields.targetSource || fields.effectiveStrategy || fields.strategySource || fields.selectedLoginId || fields.selectedRoutingBucket);
}

interface SelectionExplanationProps {
  fields: SelectionExplanationFields;
  logins: Map<string, RuntimeLogin | null>;
}

/**
 * Why this captain and login: what the work asked for and where that came from, which strategy ranked the
 * candidates and where it came from, and the login that won with its band and remaining allowance.
 */
export default function SelectionExplanation({ fields, logins }: SelectionExplanationProps) {
  const { t } = useLocale();
  const login = fields.selectedLoginId ? logins.get(fields.selectedLoginId) : undefined;
  const percent = fields.selectedAvailablePercent;
  const left = percent == null || !Number.isFinite(percent) ? null
    : percentOf(Math.max(0, Math.min(100, percent)) / 100, 0);
  const targetText = describeCaptainTarget(fields.target ?? null, t, {
    captainName: (id) => (id === fields.selectedCaptainId && fields.selectedCaptainName
      ? captainNameBesideLogin(fields.selectedCaptainName, login ? loginIdentity(login) : null) : null),
    loginName: (id) => { const l = logins.get(id); return l ? loginIdentity(l) : null; },
  });
  // One plain sentence first, so "why this login" needs no reading of the facts below it.
  const account = fields.selectedLoginId ? (login ? loginIdentity(login) : fields.selectedLoginId) : null;
  let why: string | null = null;
  if (account && left && fields.effectiveStrategy === 'MostRemainingAllowance') {
    why = t('Runs as {{account}} because that login had the most allowance left ({{percent}}) of the captains that matched.', { account, percent: left });
  } else if (account && left && fields.effectiveStrategy === 'MostUsedAllowance') {
    why = t('Runs as {{account}} because Drain one login first uses up that login ({{percent}} left) before the next.', { account, percent: left });
  } else if (fields.effectiveStrategy === 'FirstAvailable' && fields.selectedCaptainId) {
    why = t('Runs on the first free captain that matched what was asked for.');
  }
  return (
    <>
    {why && <p className="selection-why" data-testid="selection-why">{why}</p>}
    <dl className="selection-facts selection-explanation">
      <div>
        <dt>{t('Asked for')}</dt>
        <dd>
          <span>{fields.target ? targetText : t('Automatic routing')}</span>
          {fields.targetSource && <span className="text-dim"> {t(targetSourceText[fields.targetSource])}</span>}
        </dd>
      </div>
      <div>
        <dt>{t('Strategy')}</dt>
        <dd>
          <span>{fields.effectiveStrategy ? t(STRATEGY_TEXT[fields.effectiveStrategy]) : t('Unknown')}</span>
          {fields.strategySource && <span className="text-dim"> {t(targetSourceText[fields.strategySource])}</span>}
        </dd>
      </div>
      <div>
        <dt>{t('Runs as')}</dt>
        <dd>
          {fields.selectedLoginId ? (
            <>
              {login
                ? <Link to={`/captains/logins/${encodeURIComponent(fields.selectedLoginId)}`}>{loginIdentity(login)}</Link>
                : <Link className="mono" to={`/captains/logins/${encodeURIComponent(fields.selectedLoginId)}`}>{fields.selectedLoginId}</Link>}
              {login && <span className="text-dim"> ({t(LOGIN_STATUS_TEXT[login.status] ?? login.status)})</span>}
            </>
          ) : <span>{t('Host default login')}</span>}
          {(fields.selectedBand || left) && (
            <span className="selection-login-band">
              {fields.selectedBand && <span className={`readiness-pill ${fields.selectedBand === 'Comfortable' ? 'ready' : fields.selectedBand === 'Constrained' ? 'proposed' : 'warning'}`}>{t(runsAsBandText(fields.selectedBand))}</span>}
              {left && <span>{t('{{percent}} left', { percent: left })}</span>}
            </span>
          )}
        </dd>
      </div>
      {fields.selectedRoutingBucket && (
        <div>
          <dt>{t('Matched by')}</dt>
          <dd title={fields.selectedRoutingBucket}>{t(routingBucketLabel(fields.selectedRoutingBucket))}</dd>
        </div>
      )}
    </dl>
    </>
  );
}
