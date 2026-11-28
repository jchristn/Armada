import { StyleSheet, View } from 'react-native';
import { useTheme } from '../../theme/ThemeContext';
import { radius } from '../../theme/typography';
import type { Palette } from '../../theme/palette';

/**
 * A horizontal progress bar (0-100). Spoken as a percentage, or as `valueText` when the number alone is ambiguous
 * (a usage bar says "38% used, 62% left" rather than a bare 38).
 */
export function ProgressBar({ percent, label, valueText, color = 'success', testID }: { percent: number; label: string; valueText?: string; color?: keyof Palette; testID?: string }) {
  const { colors } = useTheme();
  const value = Math.max(0, Math.min(100, Math.round(percent)));
  return (
    <View
      testID={testID}
      accessible
      accessibilityRole="progressbar"
      accessibilityLabel={label}
      accessibilityValue={valueText ? { min: 0, max: 100, now: value, text: valueText } : { min: 0, max: 100, now: value }}
      style={[styles.track, { backgroundColor: colors.track }]}
    >
      <View style={[styles.fill, { width: `${value}%`, backgroundColor: colors[color] }]} />
    </View>
  );
}

const styles = StyleSheet.create({
  track: { height: 8, borderRadius: radius.pill, overflow: 'hidden', flex: 1 },
  fill: { height: '100%', borderRadius: radius.pill },
});
