import { useEffect, useMemo, useRef, useState } from 'react';
import { Animated, Easing, Image, Modal, PanResponder, Pressable, ScrollView, StyleSheet, View, useWindowDimensions, type Text } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { useAuth } from '../../auth/AuthContext';
import { useLocale } from '../../i18n/LocaleContext';
import { useReducedMotion } from '../../lib/accessibility';
import { useNavDrawer } from '../../navigation/NavDrawerContext';
import { useTheme } from '../../theme/ThemeContext';
import { CHROME_MAX_FONT_SCALE, radius, spacing } from '../../theme/typography';
import { AppText, IconButton } from '../ui';
import { MODAL_ORIENTATIONS } from '../ui/modalOrientations';
import { useModalFocus } from '../ui/useModalFocus';
import { NavigationList } from './NavigationList';
import { NotEncryptedIndicator } from './NotEncryptedIndicator';
import { useSignOut } from './useSignOut';

/** The widest the drawer gets; on a phone it leaves a strip of the screen showing, which closes it when tapped. */
export const DRAWER_MAX_WIDTH = 320;
/** How much of the screen stays visible beside the drawer. */
export const DRAWER_EDGE = 56;
export const DRAWER_SLIDE_MS = 220;
/** A drag left past this share of the drawer's width (or a quick flick) closes it on release. */
const CLOSE_DRAG_SHARE = 0.33;
const CLOSE_FLICK_SPEED = 0.5;

/** Whether a swipe released with this offset (dx, negative to the left) and speed (vx) closes a drawer this wide. */
export function swipeCloses(dx: number, vx: number, width: number): boolean {
  return dx < -width * CLOSE_DRAG_SHARE || vx < -CLOSE_FLICK_SPEED;
}

/** Whether a move is a swipe to the left (vertical drags scroll the list instead). */
export function isCloseSwipe(dx: number, dy: number): boolean {
  return dx < -8 && Math.abs(dx) > Math.abs(dy) * 1.5;
}

/** The drawer's width in a window `windowWidth` wide. */
export function drawerWidth(windowWidth: number): number {
  return Math.max(240, Math.min(DRAWER_MAX_WIDTH, windowWidth - DRAWER_EDGE));
}

/**
 * The phone's menu drawer: every place in the app (NavigationList, the same list as the tablet sidebar), sliding in
 * from the left over a dimmed backdrop. It opens from the Menu tab and from the menu button at the top left of each
 * tab's first screen, and closes when a place is chosen, on a tap on the backdrop, on a swipe to the left, and on
 * Android back. Screen readers stay inside it (a modal), start on its title, and return to the button that opened
 * it. Under Reduce Motion it fades in instead of sliding.
 */
export function NavDrawer() {
  const { isOpen, closeDrawer, returnFocusRef } = useNavDrawer();
  const { colors } = useTheme();
  const { t } = useLocale();
  const insets = useSafeAreaInsets();
  const { width } = useWindowDimensions();
  const reduceMotion = useReducedMotion();
  const { activeProfile } = useAuth();
  const { signOut, signOutSheet } = useSignOut();
  const titleRef = useRef<Text | null>(null);
  const onShow = useModalFocus(isOpen, titleRef, returnFocusRef);
  const panelWidth = drawerWidth(width);
  // 0 = off screen (or transparent), 1 = in place; drag is the finger's offset while swiping it shut.
  const [progress] = useState(() => new Animated.Value(0));
  const [drag] = useState(() => new Animated.Value(0));

  useEffect(() => {
    drag.setValue(0);
    if (!isOpen) {
      progress.setValue(0);
      return undefined;
    }
    const animation = Animated.timing(progress, { toValue: 1, duration: DRAWER_SLIDE_MS, easing: Easing.out(Easing.cubic), useNativeDriver: true });
    animation.start();
    return () => animation.stop();
  }, [isOpen, progress, drag]);

  const pan = useMemo(() => PanResponder.create({
    onMoveShouldSetPanResponder: (_event, g) => isCloseSwipe(g.dx, g.dy),
    onPanResponderMove: (_event, g) => drag.setValue(Math.min(0, g.dx)),
    onPanResponderRelease: (_event, g) => {
      if (swipeCloses(g.dx, g.vx, panelWidth)) closeDrawer();
      else Animated.spring(drag, { toValue: 0, useNativeDriver: true }).start();
    },
    onPanResponderTerminate: () => Animated.spring(drag, { toValue: 0, useNativeDriver: true }).start(),
  }), [drag, panelWidth, closeDrawer]);

  const entrance = reduceMotion
    ? { opacity: progress }
    : { transform: [{ translateX: Animated.add(progress.interpolate({ inputRange: [0, 1], outputRange: [-panelWidth - insets.left, 0] }), drag) }] };

  return (
    <Modal
      supportedOrientations={MODAL_ORIENTATIONS}
      visible={isOpen}
      transparent
      animationType="none"
      onRequestClose={closeDrawer}
      onShow={onShow}
      statusBarTranslucent
      navigationBarTranslucent
    >
      <Pressable
        testID="nav-drawer-backdrop"
        style={[StyleSheet.absoluteFill, { backgroundColor: colors.overlay }]}
        onPress={closeDrawer}
        accessibilityRole="button"
        accessibilityLabel={t('Close')}
      />
      <Animated.View
        testID="nav-drawer"
        accessibilityViewIsModal
        {...pan.panHandlers}
        style={[
          styles.panel,
          {
            width: panelWidth + insets.left,
            paddingLeft: insets.left,
            paddingTop: insets.top,
            backgroundColor: colors.surface,
            borderRightColor: colors.border,
          },
          entrance,
        ]}
      >
        <View style={styles.header}>
          <Image source={require('../../../assets/images/icon.png')} style={styles.logo} accessible={false} />
          <View style={styles.flex}>
            <AppText ref={titleRef} variant="heading" accessibilityRole="header" maxFontSizeMultiplier={CHROME_MAX_FONT_SCALE} numberOfLines={1}>
              {t('Menu')}
            </AppText>
            {activeProfile ? <AppText variant="caption" muted numberOfLines={1} maxFontSizeMultiplier={CHROME_MAX_FONT_SCALE}>{activeProfile.name}</AppText> : null}
            <NotEncryptedIndicator />
          </View>
          <IconButton icon="close" label={t('Close')} onPress={closeDrawer} color="textMuted" testID="nav-drawer-close" />
        </View>
        <View style={[styles.divider, { backgroundColor: colors.border }]} />
        <ScrollView testID="nav-drawer-scroll" contentContainerStyle={{ paddingBottom: insets.bottom + spacing.lg }}>
          <NavigationList testIDPrefix="nav" onNavigate={closeDrawer} onSignOut={signOut} />
        </ScrollView>
        {signOutSheet}
      </Animated.View>
    </Modal>
  );
}

const styles = StyleSheet.create({
  // The shadow sets it off from the content in the dark theme, where the dimmed backdrop is close to the drawer's color.
  panel: {
    position: 'absolute', top: 0, bottom: 0, left: 0, borderRightWidth: StyleSheet.hairlineWidth,
    shadowColor: '#000', shadowOpacity: 0.3, shadowRadius: 16, shadowOffset: { width: 4, height: 0 }, elevation: 16,
  },
  header: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, paddingLeft: spacing.md, paddingRight: spacing.xs, paddingVertical: spacing.sm },
  logo: { width: 36, height: 36, borderRadius: radius.sm },
  flex: { flex: 1 },
  divider: { height: StyleSheet.hairlineWidth },
});
