import { useEffect, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { enumerateSecrets } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Secret } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { FREEZES_PATH } from '../../lib/freezes';
import { strugglingEmployee } from '../../lib/insightAnswers';
import { comparisonOf, INSIGHT_VERDICT_TEXT, insightRowName, insightsHref, insightShort, insightTable, insightText } from '../../lib/insights';
import { secretHref } from '../../lib/secrets';
import { useActiveFreezes } from '../../lib/useActiveFreezes';
import { useInsights } from '../../lib/useInsights';
import { expiringKeys } from '../insights/KeyExpiry';

const WEEK = { range: '7d' };
const SOON_DAYS = 30;

/** How the organization does, on Home: the attention of this week against last, its health, what is frozen and which keys run out. */
export default function OrganizationCards() {
  const { t, formatRelativeTime } = useLocale();
  const attention = useInsights('Attention', WEEK);
  const people = useInsights('People', WEEK);
  const freezes = useActiveFreezes();
  const [secrets, setSecrets] = useState<Secret[]>([]);
  // A reader who may not see the vault gets no card for it.
  useEffect(() => { let current = true; listAll(enumerateSecrets).then((page) => { if (current) setSecrets(page.objects); }).catch(() => undefined); return () => { current = false; }; }, []);

  const acts = attention.report?.values.attentionActs;
  const ratio = comparisonOf(attention.report, 'attentionPerChange');
  const before = comparisonOf(attention.report, 'attentionActs')?.before;
  const rate = people.report?.values.firstPassRate;
  const behind = people.report && strugglingEmployee(people.report);
  const table = insightTable(people.report, 'by_employee');
  const keys = expiringKeys(secrets, Date.now(), SOON_DAYS);
  if (!attention.report && !people.report && freezes.length === 0 && keys.length === 0) return null;

  return (
    <section aria-label={t('Your organization')}>
      <div className="cards home-organization">
        {acts && (
          <HomeCard to={insightsHref('attention')} label={t('Attention this week')} value={acts.unavailable ? null : t('{count, plural, one {# act} other {# acts}}', { count: acts.numerator ?? 0 })}>
            {acts.unavailable ? insightText(t, acts) : (
              <>
                {before && !before.unavailable && <div>{t('Last week: {{value}}', { value: insightText(t, before) })}</div>}
                {ratio && (ratio.verdict === 'Better' || ratio.verdict === 'Worse' || ratio.verdict === 'NoMeasurableChange') && <div>{t('For each shipped change: {{verdict}}', { verdict: t(INSIGHT_VERDICT_TEXT[ratio.verdict]) })}</div>}
              </>
            )}
          </HomeCard>
        )}
        {rate && (
          <HomeCard to={insightsHref('organization')} label={t('Organization health')} value={rate.unavailable || rate.denominator === 0 ? null : insightShort(t, rate)}>
            {rate.unavailable ? insightText(t, rate) : rate.denominator === 0 ? t('No work was reviewed this week.') : <div>{t('Passed the first review: {{value}}', { value: insightText(t, rate) })}</div>}
            {behind && table && <div><strong>{t('Look at {{name}}', { name: insightRowName(t, table, behind.row) })}</strong></div>}
          </HomeCard>
        )}
        {freezes.length > 0 && (
          <HomeCard to={FREEZES_PATH} label={t('Frozen work')} value={t('{count, plural, one {# freeze} other {# freezes}}', { count: freezes.length })}>{freezes[0].reason}</HomeCard>
        )}
        {keys.length > 0 && (
          <HomeCard to={keys.length === 1 ? secretHref(keys[0].id) : insightsHref('publishing')} label={t('Keys that expire')} value={t('{count, plural, one {# key} other {# keys}}', { count: keys.length })}>{t('First: {{name}}, {{when}}', { name: keys[0].name, when: formatRelativeTime(keys[0].expiresUtc) })}</HomeCard>
        )}
      </div>
    </section>
  );
}

function HomeCard({ to, label, value, children }: { to: string; label: string; value: string | null; children: ReactNode }) {
  const { t } = useLocale();
  return (
    <Link className="card clickable home-card" to={to}>
      <div className="card-label">{label}</div>
      <div className={value ? 'card-value' : 'insight-tile-none'}>{value ?? t('No number')}</div>
      <div className="home-card-detail">{children}</div>
    </Link>
  );
}
