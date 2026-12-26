import Ionicons from '@expo/vector-icons/Ionicons';
import type { ComponentProps } from 'react';
import { I18nManager } from 'react-native';
import { useTheme } from '../../theme/ThemeContext';
import type { Palette } from '../../theme/palette';

export type IconName = ComponentProps<typeof Ionicons>['name'];

export interface IconProps {
  name: IconName;
  size?: number;
  color?: keyof Palette;
  /** Decorative by default; pass a label only when the icon alone carries meaning. */
  accessibilityLabel?: string;
}

/** Icons that point along the line. They turn around where the line runs from right to left. */
const DIRECTIONAL = /^(chevron|arrow|caret)-(back|forward)|^(enter|exit|log-in|log-out|return-down-|send)/;

export function Icon({ name, size = 22, color = 'text', accessibilityLabel }: IconProps) {
  const { colors } = useTheme();
  return (
    <Ionicons
      name={name}
      size={size}
      color={colors[color]}
      style={I18nManager.isRTL && DIRECTIONAL.test(name) ? { transform: [{ scaleX: -1 }] } : undefined}
      accessible={!!accessibilityLabel}
      accessibilityLabel={accessibilityLabel}
      importantForAccessibility={accessibilityLabel ? 'yes' : 'no-hide-descendants'}
    />
  );
}
