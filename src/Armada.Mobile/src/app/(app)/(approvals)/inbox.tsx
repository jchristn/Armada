import { Stack, useLocalSearchParams } from 'expo-router';
import { useLocale } from '../../../i18n/LocaleContext';
import { NeedsYouScreen } from '../../../screens/NeedsYouScreen';

/** /inbox: Needs You, the root of its tab. `?show=` filters by what an item wants, `?executive=` by who asks; `?item=` puts one item first. */
export default function InboxRoute() {
  const { t } = useLocale();
  const { show, executive, item } = useLocalSearchParams<{ show?: string; executive?: string; item?: string }>();
  return (
    <>
      <Stack.Screen options={{ title: t('Needs You') }} />
      <NeedsYouScreen initialShow={show === 'decisions' || show === 'problems' ? show : 'all'} initialExecutiveId={executive || null} itemId={item || null} />
    </>
  );
}
