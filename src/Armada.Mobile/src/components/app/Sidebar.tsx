import { Image, Pressable, ScrollView, StyleSheet, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useAuth } from '../../auth/AuthContext';
import { useLocale } from '../../i18n/LocaleContext';
import { RAIL_WIDTH, SIDEBAR_WIDTH, navModeFor, useLayout, useSidebarPreference } from '../../navigation/useLayout';
import { useTheme } from '../../theme/ThemeContext';
import { CHROME_MAX_FONT_SCALE, MIN_TOUCH, radius, spacing } from '../../theme/typography';
import { AppText, Icon } from '../ui';
import { NavigationList } from './NavigationList';
import { useSignOut } from './useSignOut';
import { NotEncryptedIndicator } from './NotEncryptedIndicator';

/**
 * Tablet navigation: the dashboard sidebar (Executives, Needs You, Notifications, Dashboard, then the grouped
 * sections) plus the app's own entries. Replaces the bottom tab bar when the window is at least 600 dp wide. On
 * medium windows (iPad portrait, iPad mini, phones in landscape, foldables) it is an icon rail by default, so the
 * content keeps its width; the toggle at the top expands or collapses it (the choice is remembered).
 */
export function Sidebar() {
  const { colors } = useTheme();
  const { navMode, width } = useLayout();
  const { setPreference } = useSidebarPreference();
  const collapsed = navMode === 'rail';
  // Back to 'auto' when the choice matches what this window width gets anyway, so rotating keeps the default.
  const toggle = () => {
    const target = collapsed ? 'sidebar' : 'rail';
    setPreference(navModeFor(width, 'auto') === target ? 'auto' : target === 'sidebar' ? 'expanded' : 'collapsed');
  };
  const { t } = useLocale();
  const insets = useSafeAreaInsets();
  const { activeProfile } = useAuth();
  const { signOut, signOutSheet } = useSignOut();

  return (
    <View
      testID="sidebar"
      style={[
        styles.wrap,
        {
          width: (collapsed ? RAIL_WIDTH : SIDEBAR_WIDTH) + insets.left,
          paddingLeft: insets.left,
          backgroundColor: colors.surface,
          borderRightColor: colors.border,
          paddingTop: insets.top,
        },
      ]}
    >
      <View style={collapsed ? styles.railBrand : styles.brand}>
        <Image source={require('../../../assets/images/icon.png')} style={styles.logo} accessible={false} />
        {collapsed ? null : (
          <View style={styles.flex}>
            <AppText variant="heading" maxFontSizeMultiplier={CHROME_MAX_FONT_SCALE}>Armada</AppText>
            {activeProfile ? <AppText variant="caption" muted numberOfLines={1}>{activeProfile.name}</AppText> : null}
            <NotEncryptedIndicator />
          </View>
        )}
        <Pressable
          testID="sidebar-toggle"
          accessibilityRole="button"
          accessibilityLabel={collapsed ? t('Expand sidebar') : t('Collapse sidebar')}
          accessibilityState={{ expanded: !collapsed }}
          onPress={toggle}
          hitSlop={8}
          style={({ pressed }) => [styles.toggle, pressed ? { backgroundColor: colors.background } : null]}
        >
          <Icon name={collapsed ? 'chevron-forward' : 'chevron-back'} size={18} color="textMuted" />
        </Pressable>
      </View>
      {/* Icon only in the rail (the words do not fit in its width); the spoken name stays. */}
      {collapsed ? <View style={styles.railCenter}><NotEncryptedIndicator compact /></View> : null}
      <ScrollView testID="sidebar-scroll" contentContainerStyle={{ paddingBottom: insets.bottom + spacing.lg }}>
        <NavigationList collapsed={collapsed} testIDPrefix="sidebar" onSignOut={signOut} />
      </ScrollView>
      {signOutSheet}
    </View>
  );
}

const styles = StyleSheet.create({
  wrap: { borderRightWidth: StyleSheet.hairlineWidth, height: '100%' },
  brand: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingHorizontal: spacing.md, paddingVertical: spacing.sm },
  logo: { width: 36, height: 36, borderRadius: radius.sm },
  flex: { flex: 1 },
  railBrand: { alignItems: 'center', gap: spacing.sm, paddingVertical: spacing.md },
  toggle: { width: MIN_TOUCH, height: MIN_TOUCH, alignItems: 'center', justifyContent: 'center', borderRadius: radius.sm },
  railCenter: { alignItems: 'center' },
});
