import { useEffect, useState } from 'react';
import { StyleSheet } from 'react-native';
import { summarizeLogins, type LoginsSummary as Summary } from '@dashboard/lib/loginsTab';
import { LOGIN_ATTENTION_TEXT, loginIdentity, usageSummaryHeadline } from '@dashboard/lib/runtimeLogins';
import { AppText } from '../../../components/ui';
import { KpiCard, KpiGrid } from '../../../components/ui/KpiCard';
import { useLocale } from '../../../i18n/LocaleContext';
import { listRuntimeLoginsWithUsage } from './loginsMobile';
import { percentText } from './loginsModel';

/** Logins read for the summary, in pages of 1000 (the route's maximum). */
const SUMMARY_PAGE_SIZE = 1000;
const SUMMARY_MAX_PAGES = 10;

/** Pure: the summary of every login, from rows read with includeUsage (the dashboard's summary strip). */
export function loginsSummaryOf(rows: Parameters<typeof summarizeLogins>[0]): Summary {
  return summarizeLogins(rows, new Map(rows.map((l) => [l.id, usageSummaryHeadline(l.usage ?? null, l.mode)])));
}

/**
 * The Logins tab's answer to the daily questions, above the list (the dashboard's summary strip): how many logins
 * are signed in, which one needs attention first, and which is closest to its weekly and five-hour limits. Each
 * card opens that login. `reloadKey` changes on live events, so the summary follows the list.
 */
export function LoginsSummary({ reloadKey, onOpen }: { reloadKey: number; onOpen: (id: string) => void }) {
  const { t } = useLocale();
  const [summary, setSummary] = useState<Summary | null>(null);

  useEffect(() => {
    let live = true;
    (async () => {
      const rows = [];
      for (let page = 1; page <= SUMMARY_MAX_PAGES; page++) {
        const result = await listRuntimeLoginsWithUsage({ pageNumber: page, pageSize: SUMMARY_PAGE_SIZE });
        rows.push(...(result.objects ?? []));
        if (page >= (result.totalPages || 1)) break;
      }
      if (live) setSummary(rows.length ? loginsSummaryOf(rows) : null);
    })().catch(() => { if (live) setSummary(null); });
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
        onPress={first ? () => onOpen(first.login.id) : undefined}
        accessibilityValue={first ? t(LOGIN_ATTENTION_TEXT[first.reason]) : undefined}
        testID="logins-summary-attention"
      >
        {first ? <AppText variant="caption" muted style={styles.note}>{t(LOGIN_ATTENTION_TEXT[first.reason])}</AppText> : null}
        {summary.attention.length > 1 ? <AppText variant="caption" muted style={styles.note}>{t('and {{count}} more', { count: summary.attention.length - 1 })}</AppText> : null}
      </KpiCard>
      {weekly ? (
        <KpiCard label={t('Closest to its weekly limit')} value={loginIdentity(weekly.login)} onPress={() => onOpen(weekly.login.id)}
          accessibilityValue={t('{{percent}} of the weekly limit left', { percent: percentText(weekly.leftPercent) })} testID="logins-summary-weekly">
          <AppText variant="caption" muted style={styles.note}>{t('{{percent}} of the weekly limit left', { percent: percentText(weekly.leftPercent) })}</AppText>
        </KpiCard>
      ) : null}
      {fiveHour ? (
        <KpiCard label={t('Closest to its 5-hour limit')} value={loginIdentity(fiveHour.login)} onPress={() => onOpen(fiveHour.login.id)}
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
