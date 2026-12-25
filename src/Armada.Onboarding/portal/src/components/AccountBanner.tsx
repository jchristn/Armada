import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { getDeletion, logout } from '../api/client';
import { accountBanner } from '../lib/banner';
import { formatDate } from '../lib/format';
import { useSession } from '../context/SessionContext';

/** The banner for a suspended, pending-deletion or past-due account. */
export function AccountBanner() {
  const { session, config, clearSession } = useSession();
  const navigate = useNavigate();
  const info = accountBanner(session, config);
  const [purgeAfter, setPurgeAfter] = useState<string | null>(null);
  const wantsPurgeDate = info?.kind === 'pendingDeletion' && Boolean(session?.IsTenantAdmin);

  useEffect(() => {
    if (!wantsPurgeDate) return;
    let cancelled = false;
    getDeletion()
      .then((d) => { if (!cancelled) setPurgeAfter(d.PurgeAfterUtc); })
      .catch(() => {});
    return () => { cancelled = true; };
  }, [wantsPurgeDate]);

  if (!info) return null;

  async function signInAgain() {
    await logout().catch(() => undefined);
    clearSession();
    navigate('/login');
  }

  return (
    <div className={`account-banner account-banner-${info.tone}`} role={info.tone === 'error' ? 'alert' : 'status'} data-banner={info.kind}>
      <div className="account-banner-text">
        <strong>{info.title}</strong>
        {purgeAfter && <> Its data will be purged after {formatDate(purgeAfter)}.</>}
        {info.detail && <> {info.detail}</>}
        {session?.Restricted && info.kind !== 'reopened' && (session.IsTenantAdmin
          ? <> Until then only subscription, billing, data and support pages are available.</>
          : <> Until then only subscription and support pages are available.</>)}
      </div>
      {info.kind === 'reopened' && (
        <div className="account-banner-links">
          <button type="button" className="btn btn-sm" onClick={signInAgain}>Sign in again</button>
        </div>
      )}
      {info.links.length > 0 && (
        <div className="account-banner-links">
          {info.links.map((link) => (
            <Link key={link.to} to={link.to} className="btn btn-sm">{link.label}</Link>
          ))}
        </div>
      )}
    </div>
  );
}
