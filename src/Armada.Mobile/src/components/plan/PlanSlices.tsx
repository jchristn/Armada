import { useCallback, useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { getPlanFit, isApiStatus } from 'armada-ai-client';
import type { PlanFitReport, SliceFit } from 'armada-ai-client/types/models';
import { describeCaptainTarget } from '@dashboard/lib/captainTarget';
import { fitSentences, fitWord, otherFindings, planFitSummary, sizeWords, SLICE_CHOICE_TEXT } from '@dashboard/lib/sliceFitWords';
import { loginIdentity } from '@dashboard/lib/runtimeLogins';
import { useLoginLookup } from '../../data/useLoginLookup';
import { useNameLookups } from '../../data/useNameLookups';
import { useLocale } from '../../i18n/LocaleContext';
import { dutyName } from '../../lib/duties';
import { useLoad, useReloadOnFocus } from '../../resource/useLoad';
import { useTheme } from '../../theme/ThemeContext';
import { MIN_TOUCH, radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { Icon } from '../ui/Icon';
import { StatusBadge } from '../ui/StatusBadge';

/** Slices shown before "Show all": the start of a long plan, so the answer buttons stay within reach. */
export const FIRST_SLICES = 8;

/** Says who a slice runs on, with the names this phone can read. */
type DescribeTarget = (target: SliceFit['captainTarget']) => string;

/** One slice: what it is, who does it, how large it is, its fit mark, and (always when it does not fit) why. */
function SliceRow({ slice, target }: { slice: SliceFit; target: DescribeTarget }) {
  const { t, locale } = useLocale();
  const { colors } = useTheme();
  const [open, setOpen] = useState(false);
  const number = (value: number) => { try { return value.toLocaleString(locale); } catch { return String(value); } };
  const fit = fitWord(slice.result);
  const title = `${slice.slice}. ${slice.title || t('Untitled')}`;
  const who = [
    `${slice.employeeName ?? t('No employee named')} (${dutyName(slice.duty, t)})`,
    target(slice.captainTarget),
    slice.tier ? t(slice.tier) : null,
  ].filter(Boolean).join(' \u00b7 ');
  const size = sizeWords(slice.estimate, t, number);
  const why = fitSentences(slice, t, number);
  const showWhy = open || slice.result !== 'Fits';
  return (
    <View style={[styles.slice, { borderTopColor: colors.border }]} testID={`slice-${slice.slice}`}>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel={[title, t(fit.text), who, size].filter(Boolean).join(', ')}
        accessibilityHint={open ? undefined : t('Shows why, and who checks it')}
        accessibilityState={{ expanded: open }}
        onPress={() => setOpen(!open)}
        style={({ pressed }) => [styles.head, { opacity: pressed ? 0.7 : 1 }]}
        testID={`slice-${slice.slice}-toggle`}
      >
        <View style={styles.text}>
          <AppText variant="label">{title}</AppText>
          <AppText variant="caption" muted>{who}</AppText>
          {size ? <AppText variant="caption" muted>{size}</AppText> : null}
          <View style={styles.mark}><StatusBadge label={t(fit.text)} tone={fit.tone} /></View>
        </View>
        <Icon name={open ? 'chevron-up' : 'chevron-down'} size={16} color="textMuted" />
      </Pressable>
      {showWhy ? (
        <View style={styles.why} testID={`slice-${slice.slice}-why`}>
          {why.map((line) => <AppText key={line} variant="caption">{line}</AppText>)}
        </View>
      ) : null}
      {open ? (
        <View style={styles.why} testID={`slice-${slice.slice}-more`}>
          <AppText variant="caption" muted>{slice.verifier ? t('Checked by {{name}}', { name: slice.verifier }) : t('Checked by the employees its pipeline names')}</AppText>
          <AppText variant="caption" muted>{t(SLICE_CHOICE_TEXT[slice.chosenBy] ?? SLICE_CHOICE_TEXT.Default)}</AppText>
        </View>
      ) : null}
    </View>
  );
}

/** The slices of a plan in a compact form: one line that sums them up, then a row for each with its fit mark. */
export function PlanSlicesView({ report }: { report: PlanFitReport }) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const [all, setAll] = useState(false);
  const targets = report.slices.map((slice) => slice.captainTarget);
  const names = useNameLookups({ captains: targets.some((target) => target?.kind === 'Captain') });
  const logins = useLoginLookup(targets.map((target) => target?.loginId));
  const describe: DescribeTarget = (target) => describeCaptainTarget(target, t, {
    captainName: (id) => names.captains.find((captain) => captain.id === id)?.name,
    loginName: (id) => { const login = logins.get(id); return login ? loginIdentity(login) : null; },
  });
  const summary = planFitSummary(report, t);
  const others = otherFindings(report);
  // A slice that does not fit is never behind "Show all".
  const shown = all ? report.slices : report.slices.filter((slice, index) => index < FIRST_SLICES || slice.result === 'TooLarge' || slice.result === 'NoCandidate');
  return (
    <View style={[styles.card, { borderColor: colors.border }]} testID="plan-slices">
      <View style={styles.summary}>
        <AppText variant="label" accessibilityRole="header">{t('Who does what')}</AppText>
        <StatusBadge label={summary.text} tone={summary.tone} />
      </View>
      {others.length > 0 ? (
        <View style={styles.why} testID="plan-findings">
          {others.map((finding, i) => <AppText key={`${finding.field}-${i}`} variant="caption" color="danger">{t('Slice {{number}}: {{problem}}', { number: finding.slice, problem: finding.message })}</AppText>)}
        </View>
      ) : null}
      {shown.map((slice) => <SliceRow key={slice.slice} slice={slice} target={describe} />)}
      {shown.length < report.slices.length ? (
        <Button label={t('Show all {{count}} slices', { count: report.slices.length })} variant="ghost" onPress={() => setAll(true)} style={styles.noMargin} testID="plan-slices-all" />
      ) : null}
      <AppText variant="caption" muted style={styles.note}>{t('To give a slice to someone else, open this plan on the dashboard.')}</AppText>
    </View>
  );
}

/**
 * The slices of the plan a Plan stage submitted, read from the Admiral. Nothing while it has submitted none, and nothing on
 * an Admiral that has no such route. It reads again when the plan is checked and when
 * the screen comes back to the front, so a slice given to someone else on the dashboard shows here.
 */
export function PlanSlices({ missionId, style }: { missionId: string; style?: 'section' }) {
  const { t } = useLocale();
  const read = useCallback(async (): Promise<{ report: PlanFitReport | null }> => {
    try {
      return { report: await getPlanFit(missionId) };
    } catch (err) {
      if (isApiStatus(err, 404) || isApiStatus(err, 409)) return { report: null };
      throw err;
    }
  }, [missionId]);
  const { data, loading, error, reload } = useLoad(read, [missionId], { live: ['plan.'], fallbackError: t('The slices of this plan could not be read.') });
  useReloadOnFocus(reload);
  if (data && !data.report?.slices?.length) return null;
  const body = data?.report
    ? <PlanSlicesView report={data.report} />
    : loading
      ? <AppText variant="caption" muted>{t('Reading who does what...')}</AppText>
      : (
        <View style={styles.failed}>
          <AppText variant="caption" color="danger" accessibilityRole="alert">{error}</AppText>
          <Button label={t('Try again')} variant="secondary" onPress={() => void reload()} style={styles.noMargin} testID="plan-slices-retry" />
        </View>
      );
  return style === 'section' ? <View style={styles.section}>{body}</View> : body;
}

const styles = StyleSheet.create({
  section: { marginHorizontal: spacing.md, marginBottom: spacing.xl },
  card: { borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.md, overflow: 'hidden' },
  summary: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between', gap: spacing.sm, padding: spacing.md },
  slice: { borderTopWidth: StyleSheet.hairlineWidth, paddingHorizontal: spacing.md, paddingVertical: spacing.sm },
  head: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: MIN_TOUCH },
  text: { flex: 1, gap: 2 },
  mark: { alignItems: 'flex-start', marginTop: 2 },
  why: { gap: spacing.xs, paddingTop: spacing.xs, paddingHorizontal: 2 },
  note: { padding: spacing.md },
  noMargin: { marginBottom: 0 },
  failed: { gap: spacing.sm },
});
