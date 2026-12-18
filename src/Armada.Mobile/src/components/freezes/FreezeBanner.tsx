import { useRouter, type Href } from 'expo-router';
import { Pressable } from 'react-native';
import { FREEZE_SCOPE_TEXT, FREEZES_PATH } from '@dashboard/lib/freezes';
import { useLocale } from '../../i18n/LocaleContext';
import { useActiveFreezes } from '../../notifications/FreezeContext';
import { Banner } from '../ui/Banner';

/** On every screen while anything is frozen: what waits and why. Opens the list of freezes, where it can be released. */
export function FreezeBanner() {
  const { t } = useLocale();
  const router = useRouter();
  const { total, only } = useActiveFreezes();
  if (total === 0) return null;
  const what = only ? `${t(FREEZE_SCOPE_TEXT[only.scope])}: ${only.reason}` : t('{{count}} freezes hold work back.', { count: total });
  return (
    <Pressable accessibilityRole="link" accessibilityLabel={`${t('Work is frozen.')} ${what}`} accessibilityHint={t('See what waits, who froze it and why.')} onPress={() => router.navigate(FREEZES_PATH as Href)} testID="freeze-banner">
      <Banner tone="warning" title={t('Work is frozen.')} message={what} />
    </Pressable>
  );
}
