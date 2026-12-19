import { ScrollView, StyleSheet } from 'react-native';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';

/**
 * Monospace, selectable (long-press to copy), horizontally scrollable text: arguments, results, commands. With wrap the
 * lines break instead, for a command someone decides about: its end must not lie outside the screen.
 */
export function CodeBlock({ text, testID, maxHeight = 320, wrap = false }: { text: string; testID?: string; maxHeight?: number; wrap?: boolean }) {
  const { colors } = useTheme();
  const body = <AppText variant="mono" selectable>{text}</AppText>;
  return (
    <ScrollView
      testID={testID}
      style={[styles.box, { backgroundColor: colors.background, borderColor: colors.border, maxHeight }]}
      contentContainerStyle={styles.content}
      nestedScrollEnabled
    >
      {wrap ? body : <ScrollView horizontal nestedScrollEnabled>{body}</ScrollView>}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  box: { borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.sm },
  content: { padding: spacing.sm },
});
