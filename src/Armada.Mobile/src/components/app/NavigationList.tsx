import { usePathname, useRouter, type Href } from 'expo-router';
import { Platform, Pressable, StyleSheet, View } from 'react-native';
import { openPortalPage } from '../../auth/portal';
import { useLocale } from '../../i18n/LocaleContext';
import { NEEDS_YOU_ITEM, NOTIFICATIONS_ITEM, activeNavKey, navGroups, type MobileNavItem } from '../../navigation/navItems';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useTheme } from '../../theme/ThemeContext';
import { CHROME_MAX_FONT_SCALE, MIN_TOUCH, spacing } from '../../theme/typography';
import { AppText, CountBadge, Icon } from '../ui';
import { PORTAL_ACCOUNT_LINKS, useSessionPortal } from './AccountPortalSection';

export interface NavigationListProps {
  /** The tablet's icon rail: icons only, a divider for each heading, the names still spoken. */
  collapsed?: boolean;
  /** 'sidebar' (tablet) or 'nav' (the phone's drawer): row ids are `<prefix>-<path>`. */
  testIDPrefix: 'sidebar' | 'nav';
  /** Called before a row opens its place (the drawer closes itself here). */
  onNavigate?: () => void;
  /** Sign out (the caller owns the confirmation sheet). */
  onSignOut: () => void;
}

/**
 * Every place in the app, in the dashboard's order and with its labels (navGroups): Executives, Needs You,
 * Notifications and Dashboard, the dashboard's sections, then the app's own section with the account portal links
 * (hosted Admirals) and Sign out. One list for the tablet sidebar and the phone's menu drawer, so both reach the same
 * places. The current place is marked selected, for sight (accent bar, tint) and for screen readers.
 */
export function NavigationList({ collapsed = false, testIDPrefix, onNavigate, onSignOut }: NavigationListProps) {
  const { colors } = useTheme();
  const { t } = useLocale();
  const router = useRouter();
  const pathname = usePathname();
  const { count } = useApprovals();
  const { unreadCount } = useNotifications();
  const { portalUrl } = useSessionPortal();
  const active = activeNavKey(pathname);

  const badgeFor = (entry: MobileNavItem) => (entry.key === NEEDS_YOU_ITEM.key ? count : entry.key === NOTIFICATIONS_ITEM.key ? unreadCount : 0);

  const item = (entry: MobileNavItem) => {
    const selected = entry.key === active;
    const badge = badgeFor(entry);
    return (
      <Pressable
        key={entry.key}
        testID={`${testIDPrefix}-${entry.to}`}
        accessibilityRole="link"
        accessibilityLabel={badge ? `${t(entry.label)}, ${badge}` : t(entry.label)}
        accessibilityHint={entry.tooltip ? t(entry.tooltip) : undefined}
        accessibilityState={{ selected }}
        onPress={() => {
          onNavigate?.();
          router.navigate(entry.to as Href);
        }}
        style={({ pressed }) => [
          collapsed ? styles.railItem : styles.item,
          { backgroundColor: selected ? colors.surfaceRaised : pressed ? colors.background : 'transparent' },
          selected ? { borderLeftColor: colors.primary } : null,
        ]}
      >
        <Icon name={entry.icon} size={collapsed ? 22 : 20} color={selected ? 'primary' : 'textMuted'} />
        {collapsed ? (
          badge > 0 ? <View style={styles.railBadge} pointerEvents="none"><CountBadge count={badge} /></View> : null
        ) : (
          <>
            <AppText variant="label" numberOfLines={1} maxFontSizeMultiplier={CHROME_MAX_FONT_SCALE} style={styles.label} color={selected ? 'primary' : 'text'}>
              {t(entry.label)}
            </AppText>
            <CountBadge count={badge} />
          </>
        )}
      </Pressable>
    );
  };

  const sectionHeader = (label: string) => (collapsed ? (
    <View style={[styles.railDivider, { backgroundColor: colors.border }]} accessible={false} />
  ) : (
    <AppText variant="subheading" muted accessibilityRole="header" maxFontSizeMultiplier={CHROME_MAX_FONT_SCALE} style={styles.sectionLabel}>
      {t(label)}
    </AppText>
  ));

  const portalId = (id: string) => (testIDPrefix === 'sidebar' ? `sidebar-${id}` : id);

  return (
    <>
      {navGroups().map((group) => (
        <View key={group.key} style={group.label ? (collapsed ? styles.railSection : styles.section) : null}>
          {group.label ? sectionHeader(group.label) : null}
          {group.items.map(item)}
          {group.key === 'app' ? (
            <>
              {/* Hosted Admirals: the account portal pages (Delete account included), opened in the browser. */}
              {portalUrl ? PORTAL_ACCOUNT_LINKS.map((link) => (
                <Pressable
                  key={link.page}
                  testID={portalId(link.testID)}
                  accessibilityRole="link"
                  accessibilityLabel={t(link.label)}
                  accessibilityHint={t('Opens the account portal in your browser')}
                  onPress={() => {
                    onNavigate?.();
                    void openPortalPage(portalUrl, link.page);
                  }}
                  style={({ pressed }) => [collapsed ? styles.railItem : styles.item, pressed ? { backgroundColor: colors.background } : null]}
                >
                  <Icon name={link.icon} size={collapsed ? 22 : 20} color={link.destructive ? 'danger' : 'textMuted'} />
                  {collapsed ? null : (
                    <AppText variant="label" numberOfLines={1} maxFontSizeMultiplier={CHROME_MAX_FONT_SCALE} style={styles.label} color={link.destructive ? 'danger' : 'text'}>
                      {t(link.label)}
                    </AppText>
                  )}
                </Pressable>
              )) : null}
              <Pressable
                testID={testIDPrefix === 'sidebar' ? 'sidebar-sign-out' : 'sign-out'}
                accessibilityRole="button"
                accessibilityLabel={t('Sign out')}
                onPress={onSignOut}
                style={({ pressed }) => [collapsed ? styles.railItem : styles.item, pressed ? { backgroundColor: colors.background } : null]}
              >
                <Icon name="log-out-outline" size={collapsed ? 22 : 20} color="danger" />
                {collapsed ? null : <AppText variant="label" color="danger" maxFontSizeMultiplier={CHROME_MAX_FONT_SCALE} style={styles.label}>{t('Sign out')}</AppText>}
              </Pressable>
            </>
          ) : null}
        </View>
      ))}
    </>
  );
}

const ROW_HEIGHT = Platform.OS === 'ios' ? 44 : MIN_TOUCH;

const styles = StyleSheet.create({
  section: { marginTop: spacing.sm },
  sectionLabel: { paddingHorizontal: spacing.md, marginBottom: 2 },
  // Rows stay a full touch target (44 pt on iOS, 48 dp on Android) with tighter spacing around them.
  item: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: ROW_HEIGHT, paddingHorizontal: spacing.md, borderLeftWidth: 3, borderLeftColor: 'transparent' },
  label: { flex: 1 },
  railSection: { marginTop: spacing.sm },
  railDivider: { height: StyleSheet.hairlineWidth, marginHorizontal: spacing.md, marginBottom: spacing.sm },
  railItem: { alignItems: 'center', justifyContent: 'center', minHeight: MIN_TOUCH + 4, borderLeftWidth: 3, borderLeftColor: 'transparent' },
  railBadge: { position: 'absolute', top: 2, right: 8 },
});
