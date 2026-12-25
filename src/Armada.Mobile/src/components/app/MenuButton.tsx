import { useRef } from 'react';
import type { View } from 'react-native';
import { useLocale } from '../../i18n/LocaleContext';
import { useNavDrawer } from '../../navigation/NavDrawerContext';
import { IconButton } from '../ui';

/** The menu button at the top left of each tab's first screen on phones: opens the drawer with every place. */
export function MenuButton() {
  const { t } = useLocale();
  const { openDrawer } = useNavDrawer();
  const ref = useRef<View | null>(null);
  return <IconButton ref={ref} testID="header-menu" icon="menu-outline" label={t('Menu')} onPress={() => openDrawer(ref)} />;
}
