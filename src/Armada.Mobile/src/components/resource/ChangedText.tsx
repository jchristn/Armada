import { StyleSheet, View } from 'react-native';
import type { ChangedLine } from '@dashboard/lib/definitionDiff';
import { useLocale } from '../../i18n/LocaleContext';
import { spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';

/**
 * What changed in one field: its name, then the removed and the added lines. Each line wraps on a narrow phone, carries
 * its sign as well as its color, and is read as "Removed" or "Added" by a screen reader.
 */
export function ChangedText({ label, lines, testID }: { label: string; lines: readonly ChangedLine[]; testID?: string }) {
  const { t } = useLocale();
  return (
    <View style={styles.change} testID={testID}>
      <AppText variant="label">{label}</AppText>
      {lines.map((line, index) => {
        if (line.kind === 'same') return <AppText key={index} variant="caption" muted selectable>{line.text}</AppText>;
        const removed = line.kind === 'removed';
        return (
          <AppText key={index} variant="mono" color={removed ? 'danger' : 'success'} selectable accessibilityLabel={t(removed ? 'Removed: {{text}}' : 'Added: {{text}}', { text: line.text })}>
            {`${removed ? '-' : '+'} ${line.text}`}
          </AppText>
        );
      })}
    </View>
  );
}

const styles = StyleSheet.create({ change: { gap: 2, paddingVertical: spacing.xs } });
