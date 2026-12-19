import { Stack, useLocalSearchParams } from 'expo-router';
import { useLocale } from '../../../i18n/LocaleContext';
import { inboxShow, NeedsYouScreen } from '../../../screens/NeedsYouScreen';

/** /inbox: Needs You, the root of its tab. `?show=` filters by what an item wants (a brief's figures link with `?tier=`), `?executive=` by who asks. */
export default function InboxRoute() {
  const { t } = useLocale();
  const { show, tier, executive } = useLocalSearchParams<{ show?: string; tier?: string; executive?: string }>();
  return (
    <>
      <Stack.Screen options={{ title: t('Needs You') }} />
      <NeedsYouScreen initialShow={inboxShow(show, tier)} initialExecutiveId={executive || null} />
    </>
  );
}
