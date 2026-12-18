import { useCallback, useEffect, useState } from 'react';
import { adoptRuntimeLogin, discoverRuntimeLogins } from 'armada-ai-client';
import { useLocale } from '../../context/LocaleContext';
import type { RuntimeLogin, RuntimeLoginCandidate } from 'armada-ai-client/types/models';
import { LOGIN_MODE_TEXT, buildAdoptRequest, candidateSuggestedName, loginFailureText, runtimeLabel } from '../../lib/runtimeLogins';
import LoginStatusBadge from './LoginStatusBadge';
import LoadingIndicator from '../shared/LoadingIndicator';
import './LoginsPages.css';

interface DiscoveryCardsProps {
  /** Harbor to search, or null for the Admiral host. */
  harborId: string | null;
  /** Only show candidates of this runtime (the wizard after a harness is picked). */
  runtime?: string;
  onAdopted: (login: RuntimeLogin) => void;
  /**
   * Search as soon as the cards show. Only the explicit "Discover existing logins" action sets it: discovery reads the
   * host user's own sign-ins (account emails), so everywhere else it waits for "Find existing sign-ins".
   */
  searchOnOpen?: boolean;
}

function candidateKey(c: RuntimeLoginCandidate): string {
  return `${c.runtime}|${c.mode}|${c.configDirectory ?? ''}`;
}

/** Login locations on a host that Armada does not track yet, each a card with its account and a one-click Adopt. */
export default function DiscoveryCards({ harborId, runtime, onAdopted, searchOnOpen = false }: DiscoveryCardsProps) {
  const { t, formatRelativeTime } = useLocale();
  // The host a search was asked for: a different host is a new question, read only when asked again.
  const [askedFor, setAskedFor] = useState<string | null>(null);
  const requested = searchOnOpen || askedFor === (harborId ?? '');
  const [candidates, setCandidates] = useState<RuntimeLoginCandidate[] | null>(null);
  const [error, setError] = useState('');
  const [names, setNames] = useState<Record<string, string>>({});
  const [adopting, setAdopting] = useState('');
  const [adoptError, setAdoptError] = useState<Record<string, string>>({});

  const load = useCallback(async () => {
    setCandidates(null);
    setError('');
    try {
      const result = await discoverRuntimeLogins(harborId);
      setCandidates(result.candidates ?? []);
    } catch (err: unknown) {
      setError(loginFailureText(err, t('Discovery failed.'), t));
      setCandidates([]);
    }
  }, [harborId, t]);

  useEffect(() => {
    if (requested) { void load(); return; }
    setCandidates(null);
    setError('');
  }, [requested, load]);

  async function adopt(candidate: RuntimeLoginCandidate) {
    const key = candidateKey(candidate);
    const name = (names[key] ?? candidateSuggestedName(candidate, t)).trim();
    if (!name) { setAdoptError((e) => ({ ...e, [key]: t('Give the login a name.') })); return; }
    setAdopting(key);
    setAdoptError((e) => ({ ...e, [key]: '' }));
    try {
      const login = await adoptRuntimeLogin(buildAdoptRequest(name, candidate.runtime, harborId, candidate));
      setCandidates((list) => (list ?? []).filter((c) => candidateKey(c) !== key));
      onAdopted(login);
    } catch (err: unknown) {
      const text = loginFailureText(err, t('Adopt failed.'), t);
      setAdoptError((e) => ({ ...e, [key]: text }));
    } finally {
      setAdopting('');
    }
  }

  const shown = (candidates ?? []).filter((c) => !runtime || c.runtime === runtime);

  if (!requested) {
    return (
      <section className="discovery" aria-label={t('Logins found on this host')}>
        <div className="discovery-head">
          <h4>{t('Already signed in on this host?')}</h4>
          <button type="button" className="btn btn-sm" onClick={() => setAskedFor(harborId ?? '')} title={t('Look for accounts already signed in on the host. The accounts found, with their email addresses, are shown here.')}>{t('Find existing sign-ins')}</button>
        </div>
        <p className="text-dim">{t('Armada looks only when you ask, because the search shows the host user\'s own accounts.')}</p>
      </section>
    );
  }

  return (
    <section className="discovery" aria-label={t('Logins found on this host')}>
      <div className="discovery-head">
        <h4>{t('Found on this host')}</h4>
        <button type="button" className="btn btn-sm" onClick={() => void load()} disabled={candidates === null} title={t('Look for untracked logins on the host again.')}>{t('Search again')}</button>
      </div>
      {candidates === null && <LoadingIndicator compact label={t('Looking for logins on the host...')} />}
      {error && <p className="alert alert-error" role="alert">{error}</p>}
      {candidates !== null && !error && shown.length === 0 && (
        <p className="text-dim">{t('No untracked logins found on this host. Add one with a new sign-in instead.')}</p>
      )}
      <div className="discovery-cards">
        {shown.map((candidate) => {
          const key = candidateKey(candidate);
          return (
            <div key={key} className="discovery-card card">
              <div className="discovery-card-top">
                <span className="login-identity-account">{candidate.accountEmail || t('Account not reported')}</span>
                <LoginStatusBadge status={candidate.status} />
              </div>
              <div className="text-dim discovery-card-meta">
                {runtimeLabel(candidate.runtime)} {'·'} {t(LOGIN_MODE_TEXT[candidate.mode] ?? candidate.mode)}
                {candidate.accountPlan ? <> {'·'} <span data-i18n-skip="true" translate="no">{candidate.accountPlan}</span></> : null}
                {' · '}{t('checked {{time}}', { time: formatRelativeTime(candidate.probedUtc) })}
              </div>
              {candidate.configDirectory && <code className="mono discovery-card-dir">{candidate.configDirectory}</code>}
              <div className="discovery-card-adopt">
                <input
                  aria-label={t('Name for the login')}
                  value={names[key] ?? candidateSuggestedName(candidate, t)}
                  onChange={(e) => setNames((n) => ({ ...n, [key]: e.target.value }))}
                  maxLength={64}
                />
                <button type="button" className="btn btn-primary btn-sm" onClick={() => void adopt(candidate)} disabled={adopting === key}>
                  {adopting === key ? t('Adopting...') : t('Adopt')}
                </button>
              </div>
              {adoptError[key] && <p className="alert alert-error" role="alert">{adoptError[key]}</p>}
            </div>
          );
        })}
      </div>
    </section>
  );
}
