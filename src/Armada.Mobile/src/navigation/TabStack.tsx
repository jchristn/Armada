import { Stack } from 'expo-router';
import { StyleSheet, View } from 'react-native';
import { HeaderActions } from '../components/app/HeaderActions';
import { MenuButton } from '../components/app/MenuButton';
import { FreezeBanner } from '../components/freezes/FreezeBanner';
import { LegacyScreen } from '../contract/legacy/LegacyScreen';
import { useNavDrawer } from './NavDrawerContext';
import { useLayout } from './useLayout';
import { webTitleStyle } from './webTitle';
import { useTheme } from '../theme/ThemeContext';

/**
 * The stack inside each tab. Headers follow the theme; phones show the notification bell in every header (tablets
 * have it in the sidebar), the first screen of each tab has the menu button at its top left (it opens the drawer with
 * every place; tablets have the sidebar), and every screen shows the banner while work is frozen. Titles come from
 * each screen (placeholders set the route title).
 */
export function TabStack() {
  const { colors } = useTheme();
  const { isTablet, contentWidth } = useLayout();
  const drawer = useNavDrawer();
  const withMenu = !isTablet && drawer.available;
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
      screenOptions={({ route, navigation }) => ({
        headerStyle: { backgroundColor: colors.surface },
        headerTintColor: colors.primary,
        headerTitleStyle: [{ color: colors.text }, webTitleStyle(contentWidth, isTablet ? 0 : 2)],
        headerBackButtonDisplayMode: 'minimal',
        contentStyle: { backgroundColor: colors.background },
        headerRight: isTablet ? undefined : () => <HeaderActions />,
        // Only the stack's first screen: the others keep their back button there.
        ...(withMenu && navigation.getState()?.routes[0]?.key === route.key ? { headerLeft: () => <MenuButton /> } : null),
      })}
    />
  );
}

const styles = StyleSheet.create({ fill: { flex: 1 } });
