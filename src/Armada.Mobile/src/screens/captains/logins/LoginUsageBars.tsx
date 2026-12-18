import { StyleSheet, View } from 'react-native';
import type { UsageWindow } from 'armada-ai-client/types/models';
import { USAGE_LEVEL_TEXT, usageLevel, type UsageLevel } from '@dashboard/lib/usage';
import { remainingPercent, type LoginUsageHeadline } from '@dashboard/lib/runtimeLogins';
import { AppText, ProgressBar } from '../../../components/ui';
import type { Translate } from '../../../i18n/LocaleContext';
import { useLocale } from '../../../i18n/LocaleContext';
import { spacing } from '../../../theme/typography';
import { percentText } from './loginsModel';

/** What one window bar shows, as text (also what a screen reader says for it). */
export interface UsageBarText {
  label: string;
  /** The bar's accessible name ("5-hour usage"); null when usage is unknown (no bar is drawn). */
  barLabel: string | null;
  /** The bar's spoken value ("38% used, 62% left"), so the number is never read without saying what it counts. */
  spokenValue: string | null;
  used: number;
  level: UsageLevel;
  value: string;
  reset: string | null;
}

/** What the usage block shows: a single note (loading, failed, none), or the two bars and the freshness line. */
export interface UsageText {
  note: string | null;
  bars: UsageBarText[];
  fresh: string | null;
}

function barText(label: string, window: UsageWindow | null, t: Translate, relative: (utc: string) => string): UsageBarText {
  const known = !!window && window.usedPercent !== null && window.usedPercent !== undefined && !Number.isNaN(window.usedPercent);
  const used = known ? Math.max(0, Math.min(100, window!.usedPercent as number)) : 0;
  const level = known ? usageLevel(used) : 'normal';
  const valueText = known ? t('{{percent}} left', { percent: percentText(remainingPercent(window) ?? 0) }) : t('Unknown');
  return {
    label,
    barLabel: known ? t('{{window}} usage', { window: label }) : null,
    spokenValue: known ? `${t('{{percent}} used', { percent: percentText(used) })}, ${valueText}` : null,
    used,
    level,
    value: known && level !== 'normal' ? `${valueText}, ${t(USAGE_LEVEL_TEXT[level])}` : valueText,
    reset: window?.resetsUtc ? t('Resets {{time}}', { time: relative(window.resetsUtc) }) : null,
  };
}

/** Pure: the text of a login's usage block, shared by what is drawn and what a row reads aloud. */
export function loginUsageText(headline: LoginUsageHeadline | null, state: { loading?: boolean; failed?: boolean }, t: Translate, relative: (utc: string) => string): UsageText {
  if (state.failed) return { note: t('Usage could not be loaded'), bars: [], fresh: null };
  if (state.loading && !headline) return { note: t('Loading usage...'), bars: [], fresh: null };
  if (!headline || headline.status === null) return { note: headline?.apiKey ? t('API key: no plan limits') : t('No usage yet'), bars: [], fresh: null };
  const fresh = headline.capturedUtc
    ? (headline.stale ? t('Stale, checked {{time}}', { time: relative(headline.capturedUtc) }) : t('Checked {{time}}', { time: relative(headline.capturedUtc) }))
    : null;
  return { note: null, bars: [barText(t('5-hour'), headline.fiveHour, t, relative), barText(t('Weekly'), headline.weekly, t, relative)], fresh };
}

/** Pure: the usage block as one spoken sentence ("5-hour usage, 62% left, Resets in 3 hours, ..."). */
export function loginUsageSpoken(text: UsageText): string {
  if (text.note) return text.note;
  return [...text.bars.flatMap((b) => [b.barLabel ?? b.label, b.value, b.reset]), text.fresh].filter(Boolean).join(', ');
}

/**
 * A login's five-hour and weekly windows as two bars on one 0 to 100 scale, filled with what is left (like the
 * text beside them), each with the remaining percent and a level word as text, the reset time, and the capture's freshness. Unknown usage reads Unknown, never zero.
 */
export function LoginUsageBars({ headline, loading = false, failed = false, testID }: {
  headline: LoginUsageHeadline | null;
  loading?: boolean;
  failed?: boolean;
  testID?: string;
}) {
  const { t, formatRelativeTime } = useLocale();
  const text = loginUsageText(headline, { loading, failed }, t, formatRelativeTime);
  if (text.note) return <AppText variant="caption" muted testID={testID}>{text.note}</AppText>;
  return (
    <View style={styles.wrap} testID={testID}>
      {text.bars.map((bar, index) => (
        <View key={bar.label} style={styles.bar} testID={testID ? `${testID}-${index === 0 ? 'five-hour' : 'weekly'}` : undefined}>
          <View style={styles.line}>
            <AppText variant="caption" style={styles.flex}>{bar.label}</AppText>
            <AppText variant="caption" color={bar.level === 'danger' ? 'danger' : undefined}>{bar.value}</AppText>
          </View>
          {bar.barLabel ? (
            <View style={styles.line}>
              <ProgressBar percent={100 - bar.used} label={bar.barLabel} valueText={bar.spokenValue ?? undefined} color={bar.level === 'danger' ? 'danger' : bar.level === 'warning' ? 'warning' : 'success'} />
            </View>
          ) : null}
          {bar.reset ? <AppText variant="caption" muted>{bar.reset}</AppText> : null}
        </View>
      ))}
      {text.fresh ? <AppText variant="caption" muted>{text.fresh}</AppText> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: { gap: spacing.xs },
  bar: { gap: 2 },
  line: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  flex: { flex: 1 },
});
