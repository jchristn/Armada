import { Stack, useLocalSearchParams } from 'expo-router';
import { useLocale } from '../../../i18n/LocaleContext';
import { inboxShow, NeedsYouScreen } from '../../../screens/NeedsYouScreen';

/** /inbox: Needs You, the root of its tab. `?show=` filters by what an item wants (a brief's figures link with `?tier=`), `?executive=` by who asks; `?item=` puts one item first. */
export default function InboxRoute() {
  const { t } = useLocale();
  const { show, tier, executive, item } = useLocalSearchParams<{ show?: string; tier?: string; executive?: string; item?: string }>();
  return (
    <>
      <Stack.Screen options={{ title: t('Needs You') }} />
      <NeedsYouScreen initialShow={inboxShow(show, tier)} initialExecutiveId={executive || null} itemId={item || null} />
    </>
  );
}
