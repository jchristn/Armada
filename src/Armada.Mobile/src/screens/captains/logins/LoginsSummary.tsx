import { useEffect, useState } from 'react';
import { StyleSheet } from 'react-native';
import { getRuntimeLoginsSummary } from 'armada-ai-client';
import { loginsSummaryFromOverview, type LoginsSummary as Summary } from '@dashboard/lib/loginsTab';
import { LOGIN_ATTENTION_TEXT, loginIdentity } from '@dashboard/lib/runtimeLogins';
import type { RuntimeLoginOverview } from 'armada-ai-client/types/models';
import { AppText } from '../../../components/ui';
import { KpiCard, KpiGrid } from '../../../components/ui/KpiCard';
import { useLocale } from '../../../i18n/LocaleContext';
import { percentText } from './loginsModel';

/** Pure: the summary cards from the summary route (the dashboard's summary strip), or null when there are no logins. */
export function loginsSummaryOf(overview: RuntimeLoginOverview | null | undefined): Summary | null {
  return overview && overview.total > 0 ? loginsSummaryFromOverview(overview) : null;
}

/**
 * The Logins tab's answer to the daily questions, above the list (the dashboard's summary strip): how many logins
 * are signed in, which one needs attention first, and which is closest to its weekly and five-hour limits, from one
 * small summary request (UX2-21). Each card opens that login. `reloadKey` changes on live events, so the summary
 * follows the list.
 */
export function LoginsSummary({ reloadKey, onOpen }: { reloadKey: number; onOpen: (id: string) => void }) {
  const { t } = useLocale();
  const [summary, setSummary] = useState<Summary | null>(null);

  useEffect(() => {
    let live = true;
    getRuntimeLoginsSummary()
      .then((overview) => { if (live) setSummary(loginsSummaryOf(overview)); })
      .catch(() => { if (live) setSummary(null); });
    return () => { live = false; };
  }, [reloadKey]);

  if (!summary) return null;
  const first = summary.attention[0];
  const weekly = summary.closestWeekly;
  const fiveHour = summary.closestFiveHour;
  return (
    <KpiGrid>
      <KpiCard label={t('Signed in')} value={t('{{count}} of {{total}}', { count: summary.signedIn, total: summary.total })} testID="logins-summary-signed-in" />
      <KpiCard
        label={t('Needs attention')}
        value={first ? loginIdentity(first.login) : t('None')}
        isName={!!first}
        onPress={first ? () => onOpen(first.login.id) : undefined}
        accessibilityValue={first ? t(LOGIN_ATTENTION_TEXT[first.reason]) : undefined}
        testID="logins-summary-attention"
      >
        {first ? <AppText variant="caption" muted style={styles.note}>{t(LOGIN_ATTENTION_TEXT[first.reason])}</AppText> : null}
        {summary.attentionCount > 1 ? <AppText variant="caption" muted style={styles.note}>{t('and {{count}} more', { count: summary.attentionCount - 1 })}</AppText> : null}
      </KpiCard>
      {weekly ? (
        <KpiCard label={t('Closest to its weekly limit')} value={loginIdentity(weekly.login)} isName onPress={() => onOpen(weekly.login.id)}
          accessibilityValue={t('{{percent}} of the weekly limit left', { percent: percentText(weekly.leftPercent) })} testID="logins-summary-weekly">
          <AppText variant="caption" muted style={styles.note}>{t('{{percent}} of the weekly limit left', { percent: percentText(weekly.leftPercent) })}</AppText>
        </KpiCard>
      ) : null}
      {fiveHour ? (
        <KpiCard label={t('Closest to its 5-hour limit')} value={loginIdentity(fiveHour.login)} isName onPress={() => onOpen(fiveHour.login.id)}
          accessibilityValue={t('{{percent}} of the 5-hour limit left', { percent: percentText(fiveHour.leftPercent) })} testID="logins-summary-five-hour">
          <AppText variant="caption" muted style={styles.note}>{t('{{percent}} of the 5-hour limit left', { percent: percentText(fiveHour.leftPercent) })}</AppText>
        </KpiCard>
      ) : null}
    </KpiGrid>
  );
}

const styles = StyleSheet.create({
  note: { flexBasis: '100%' },
});
