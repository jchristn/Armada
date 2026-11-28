import { StyleSheet, View } from 'react-native';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import { AppText } from './AppText';
import { Icon } from './Icon';
import { IconButton } from './IconButton';

interface BannerProps {
  tone: 'warning' | 'info' | 'danger';
  title: string;
  message?: string;
  testID?: string;
  /** A non-blocking notice (a failed action) can be dismissed; the close button needs its translated label. */
  onDismiss?: () => void;
  dismissLabel?: string;
}

/** An inline notice. Warnings are announced to screen readers when they appear. */
export function Banner({ tone, title, message, testID, onDismiss, dismissLabel }: BannerProps) {
  const { colors } = useTheme();
  const accent = tone === 'danger' ? colors.danger : tone === 'warning' ? colors.warning : colors.info;
  return (
    <View style={[styles.box, { borderColor: accent, backgroundColor: tone === 'info' ? colors.surface : colors.warningSurface }]}>
      <View
        testID={testID}
        accessible
        accessibilityRole={tone === 'info' ? 'text' : 'alert'}
        accessibilityLiveRegion={tone === 'info' ? 'none' : 'polite'}
        style={styles.body}
      >
        <Icon name={tone === 'info' ? 'information-circle-outline' : 'warning-outline'} color={tone === 'danger' ? 'danger' : tone === 'warning' ? 'warning' : 'info'} />
        <View style={styles.text}>
          <AppText variant="label">{title}</AppText>
          {message ? <AppText variant="caption" muted>{message}</AppText> : null}
        </View>
      </View>
      {onDismiss ? <IconButton icon="close" label={dismissLabel ?? 'Dismiss'} onPress={onDismiss} color="textMuted" testID={testID ? `${testID}-dismiss` : undefined} /> : null}
    </View>
  );
}

const styles = StyleSheet.create({
  box: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.sm, borderWidth: 1, borderLeftWidth: 4, borderRadius: radius.md, padding: spacing.md, marginHorizontal: spacing.md, marginBottom: spacing.lg },
  body: { flex: 1, flexDirection: 'row', gap: spacing.md },
  text: { flex: 1, gap: 2 },
});
