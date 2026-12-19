import { Stack } from 'expo-router';
import { StyleSheet, View } from 'react-native';
import { HeaderActions } from '../components/app/HeaderActions';
import { FreezeBanner } from '../components/freezes/FreezeBanner';
import { LegacyScreen } from '../contract/legacy/LegacyScreen';
import { useLayout } from './useLayout';
import { webTitleStyle } from './webTitle';
import { useTheme } from '../theme/ThemeContext';

/**
 * The stack inside each tab. Headers follow the theme; phones show the notification bell in every header (tablets
 * have it in the sidebar), and every screen shows the banner while work is frozen. Titles come from each screen (placeholders set the route title).
 */
export function TabStack() {
  const { colors } = useTheme();
  const { isTablet, contentWidth } = useLayout();
  return (
    <Stack
      screenLayout={({ route, children }) => (
        <LegacyScreen routeName={route.name}>
          <View style={styles.fill}>
            <FreezeBanner />
            <View style={styles.fill}>{children}</View>
          </View>
        </LegacyScreen>
      )}
      screenOptions={{
        headerStyle: { backgroundColor: colors.surface },
        headerTintColor: colors.primary,
        headerTitleStyle: [{ color: colors.text }, webTitleStyle(contentWidth, isTablet ? 0 : 2)],
        headerBackButtonDisplayMode: 'minimal',
        contentStyle: { backgroundColor: colors.background },
        headerRight: isTablet ? undefined : () => <HeaderActions />,
      }}
    />
  );
}

const styles = StyleSheet.create({ fill: { flex: 1 } });
