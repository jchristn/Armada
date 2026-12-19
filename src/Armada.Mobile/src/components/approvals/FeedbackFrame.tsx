import { useRouter, type Href } from 'expo-router';
import type { ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import type { InboxItem } from 'armada-ai-client/types/models';
import { FEEDBACK_KIND_TEXT, type FeedbackKind } from '@dashboard/lib/feedbackWords';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import type { Palette } from '../../theme/palette';
import { radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Icon, type IconName } from '../ui/Icon';

/** How a question, a dispute and a freeze look: each has its own icon, color and words, so none is taken for another. */
export const FEEDBACK_LOOK: Record<FeedbackKind, { icon: IconName; color: keyof Palette }> = {
  escalation: { icon: 'arrow-up-circle', color: 'warning' },
  dispute: { icon: 'git-compare', color: 'dispute' },
  guard_freeze: { icon: 'stop-circle', color: 'danger' },
  lineage_renewal: { icon: 'hourglass', color: 'info' },
};

/** The kind of a card, as an icon with words. */
export function FeedbackKindLabel({ kind }: { kind: FeedbackKind }) {
  const { t } = useLocale();
  const look = FEEDBACK_LOOK[kind];
  return (
    <View style={styles.kind}>
      <Icon name={look.icon} color={look.color} size={20} />
      <AppText variant="label" color={look.color}>{t(FEEDBACK_KIND_TEXT[kind])}</AppText>
    </View>
  );
}

/** The card of one question, dispute or freeze: what it is, its body, what waits for it, and its actions. */
export function FeedbackFrame({ item, kind, path, pathLabel, children }: {
  item: InboxItem;
  kind: FeedbackKind;
  /** The page with the rest of the story, when there is one. */
  path?: string | null;
  pathLabel?: string;
  children: ReactNode;
}) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const router = useRouter();
  const waits = item.waitsKey ?? item.waits;
  return (
    <View testID={`feedback-${kind}-${item.entityId ?? ''}`} style={[styles.card, { backgroundColor: colors.surface, borderColor: colors.border, borderLeftColor: colors[FEEDBACK_LOOK[kind].color] }]}>
      <FeedbackKindLabel kind={kind} />
      {children}
      {waits ? <AppText variant="caption" muted>{t(waits)}</AppText> : null}
      {path && pathLabel ? <AppText variant="caption" color="primary" accessibilityRole="link" onPress={() => router.push(path as Href)} style={styles.link}>{pathLabel}</AppText> : null}
    </View>
  );
}

export const feedbackStyles = StyleSheet.create({
  actions: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'flex-end', gap: spacing.sm },
  noMargin: { marginBottom: 0 },
});

const styles = StyleSheet.create({
  card: { borderWidth: StyleSheet.hairlineWidth, borderLeftWidth: 4, borderRadius: radius.md, marginHorizontal: spacing.md, marginBottom: spacing.sm, padding: spacing.md, gap: spacing.sm },
  kind: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  link: { paddingVertical: spacing.xs },
});
