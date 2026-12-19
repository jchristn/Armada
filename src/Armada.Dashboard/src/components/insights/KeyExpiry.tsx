import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { enumerateSecrets } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Secret } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { SECRET_EXPIRY_BADGE, secretHref } from '../../lib/secrets';
import WordBadge from '../shared/WordBadge';
import { useChartWidth } from './chartParts';

const DAY = 86400000;
const DAYS = 90;

/** The keys that expire within the next days, the first one first. */
export function expiringKeys(secrets: readonly Secret[], now: number, days = DAYS): Secret[] {
  return secrets.filter((secret) => secret.expiresUtc && Date.parse(secret.expiresUtc) < now + days * DAY).sort((a, b) => Date.parse(a.expiresUtc!) - Date.parse(b.expiresUtc!));
}

/** When each key of the vault expires, over the next 90 days. Never a value. Left out for a reader who may not see the vault. */
export default function KeyExpiry({ turn }: { turn: number }) {
  const { t, locale, formatRelativeTime } = useLocale();
  const { ref, width } = useChartWidth();
  const [secrets, setSecrets] = useState<Secret[] | null>(null);
  useEffect(() => {
    let current = true;
    listAll(enumerateSecrets).then((page) => { if (current) setSecrets(page.objects); }).catch(() => undefined);
    return () => { current = false; };
  }, [turn]);
  if (!secrets) return null;
  const now = Date.now();
  const keys = expiringKeys(secrets, now);
  const title = t('Keys that expire');
  const day = (at: number) => new Date(at).toLocaleDateString(locale, { month: 'short', day: 'numeric' });
  const x = (at: number) => 7 + (Math.min(Math.max((at - now) / DAY, 0), DAYS) / DAYS) * (width - 14);
  return (
    <section className="card insight-card" aria-label={title} data-chart="R48">
      <div className="insight-card-head"><h3>{title}<span className="insight-chart-id" title={t('The number of this chart in the reporting matrix.')}>R48</span></h3></div>
      <p className="text-dim insight-help">{t('Over the next 90 days. A release that needs an expired key stops.')}</p>
      {keys.length === 0 ? <p className="insight-empty">{t('No key expires in the next 90 days.')}</p> : (
        <div className="insight-chart" ref={ref}>
          {keys.map((key) => {
            const at = Date.parse(key.expiresUtc!);
            return (
              <div key={key.id} className="insight-whisker">
                <div className="insight-whisker-text">
                  <span><Link to={secretHref(key.id)} data-i18n-skip="true">{key.name}</Link> {key.expiryStage !== 'None' && <WordBadge badge={SECRET_EXPIRY_BADGE[key.expiryStage]} />}</span>
                  <span title={formatRelativeTime(key.expiresUtc)}>{day(at)}</span>
                </div>
                <svg width={width} height="16" viewBox={`0 0 ${width} 16`} role="img" aria-label={`${key.name}: ${day(at)}`}>
                  <rect y="6" width={width} height="4" rx="2" fill="var(--insight-track)" />
                  <rect y="6" width={x(at)} height="4" rx="2" fill="var(--insight-1)" />
                  <path d={`M${x(at)} 2l6 6-6 6-6-6Z`} fill={key.expiryStage === 'None' ? 'var(--insight-1)' : 'var(--insight-8)'} stroke="var(--bg-card)" />
                </svg>
              </div>
            );
          })}
          <div className="insight-whisker-text text-dim"><span>{t('Now')}</span><span>{day(now + DAYS * DAY)}</span></div>
        </div>
      )}
    </section>
  );
}
