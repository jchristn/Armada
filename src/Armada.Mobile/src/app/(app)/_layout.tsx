import { Tabs } from 'expo-router/tabs';
import { NavDrawer } from '../../components/app/NavDrawer';
import { Sidebar } from '../../components/app/Sidebar';
import { useEffect } from 'react';
import { Platform, StyleSheet, View, type ColorValue } from 'react-native';
import { AppText, CountBadge, Icon, type IconName } from '../../components/ui';
import { useLegacyServer } from '../../contract/legacy/server';
import { useLocale } from '../../i18n/LocaleContext';
import { anchorUnvisitedTabs } from '../../navigation/anchoredTabs';
import { NavDrawerProvider, useNavDrawer } from '../../navigation/NavDrawerContext';
import { useOpenWhatChanged } from '../../navigation/useOpenWhatChanged';
import { useLayout } from '../../navigation/useLayout';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { FreezeProvider } from '../../notifications/FreezeContext';
import { useTheme } from '../../theme/ThemeContext';
import { CHROME_MAX_FONT_SCALE } from '../../theme/typography';

function tabIcon(name: IconName, focusedName: IconName, badge = 0) {
  function TabIcon({ focused, size }: { focused: boolean; size: number }) {
    return (
      <View>
        <Icon name={focused ? focusedName : name} size={size} color={focused ? 'primary' : 'textMuted'} />
        {/* Our CountBadge caps its text growth like the label; the navigator's badge grows without limit and clips. */}
        {badge > 0 ? <View style={styles.badge}><CountBadge count={badge} /></View> : null}
      </View>
    );
  }
  return TabIcon;
}

/**
 * Tab labels grow with the text size up to the chrome cap (CHROME_MAX_FONT_SCALE): at the largest accessibility sizes
 * uncapped labels were cut to "Ex..." and "Wo...". The full name is still spoken (the tab's accessibility label), and
 * iOS shows it large in the Large Content Viewer on a long press.
 */
function TabLabel({ focused, color, children }: { focused: boolean; color: ColorValue; children: string }) {
  return (
    <AppText variant="caption" maxFontSizeMultiplier={CHROME_MAX_FONT_SCALE} numberOfLines={1} style={[styles.label, { color }, focused ? styles.focused : null]}>
      {children}
    </AppText>
  );
}

/**
 * The adaptive shell. Narrow windows (under 600 dp: phones in portrait, Slide Over, narrow Split View, folded
 * foldables): bottom tabs (Executives, Needs You, Work, Menu), each with its own stack. Menu does not switch tabs: it
 * opens the drawer that lists every place (NavDrawer), as does the menu button at the top left of each tab's first
 * screen; the screens the drawer opens from the setup sections live in the Menu tab's stack. Wider windows: the same
 * stacks behind the dashboard-style sidebar (an icon rail below 1024 dp) instead of the tab bar, and no drawer. The switch follows the
 * window (useLayout), so rotation, iPad Split View, Stage Manager, and Android multi-window re-layout live; the
 * tab navigator and its stacks stay mounted, so nothing on screen is lost.
 */
export default function AppTabsLayout() {
  return (
    <NavDrawerProvider>
      <AppTabs />
    </NavDrawerProvider>
  );
}

function AppTabs() {
  const { isTablet } = useLayout();
  const { openDrawer, closeDrawer } = useNavDrawer();
  // A window that grows to the sidebar layout (rotation, Split View) has no drawer.
  useEffect(() => { if (isTablet) closeDrawer(); }, [isTablet, closeDrawer]);
  const { t } = useLocale();
  const { colors } = useTheme();
  const { count } = useApprovals();
  const legacy = useLegacyServer();
  useOpenWhatChanged();

  return (
    <FreezeProvider enabled={!legacy}>
    <Tabs
      initialRouteName="(ask)"
      UNSTABLE_router={anchorUnvisitedTabs}
      tabBar={isTablet ? () => <Sidebar /> : undefined}
      screenOptions={{
        headerShown: false,
        tabBarPosition: isTablet ? 'left' : 'bottom',
        tabBarActiveTintColor: colors.primary,
        tabBarInactiveTintColor: colors.textMuted,
        tabBarStyle: [{ backgroundColor: colors.surface, borderTopColor: colors.border }, Platform.OS === 'web' ? styles.webBar : null],
        tabBarLabel: TabLabel,
        sceneStyle: { backgroundColor: colors.background },
      }}
    >
      <Tabs.Screen
        name="(ask)"
        options={{ title: t('Executives'), tabBarButtonTestID: 'tab-ask', tabBarAccessibilityLabel: t('Executives'), tabBarIcon: tabIcon('chatbubbles-outline', 'chatbubbles') }}
      />
      <Tabs.Screen
        name="(approvals)"
        options={{
          title: t('Needs You|tab'),
          tabBarButtonTestID: 'tab-approvals',
          tabBarAccessibilityLabel: count > 0 ? `${t('Needs You|tab')}, ${count}` : t('Needs You|tab'),
          tabBarIcon: tabIcon('file-tray-outline', 'file-tray', count),
        }}
      />
      <Tabs.Screen
        name="(work)"
        options={{ title: t('Work'), tabBarButtonTestID: 'tab-work', tabBarIcon: tabIcon('layers-outline', 'layers') }}
      />
      <Tabs.Screen
        name="(more)"
        options={{ title: t('Menu'), tabBarButtonTestID: 'tab-more', tabBarAccessibilityLabel: t('Menu'), tabBarIcon: tabIcon('menu-outline', 'menu') }}
        listeners={{ tabPress: (event) => { event.preventDefault(); openDrawer(); } }}
      />
    </Tabs>
    {isTablet ? null : <NavDrawer />}
    </FreezeProvider>
  );
}

export const unstable_settings = { initialRouteName: '(ask)' };

const styles = StyleSheet.create({
  /** The web bar is 49 pixels high, which cuts the labels; on a phone the system adds its own room. */
  webBar: { height: 60 },
  badge: { position: 'absolute', top: -6, right: -12 },
  label: { fontSize: 11, lineHeight: 16 },
  focused: { fontWeight: '600' },
});
