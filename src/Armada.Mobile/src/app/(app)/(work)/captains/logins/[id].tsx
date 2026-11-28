import { useLocalSearchParams } from 'expo-router';
import { ListDetailRoute } from '@/navigation/listDetail';
import { CaptainsHubScreen } from '@/screens/captains/CaptainsHubScreen';
import { RuntimeLoginDetailScreen } from '@/screens/captains/logins/RuntimeLoginDetailScreen';

/**
 * /captains/logins/:id: one runtime login. Opened on a window wide enough for list and detail, it shows the Captains
 * hub's Logins list with this login selected beside it (deep links and notifications land with the list on the left);
 * narrower windows show the login alone.
 */
export default function Screen() {
  const params = useLocalSearchParams<{ id?: string }>();
  const key = String(params.id ?? '');
  return (
    <ListDetailRoute
      path={`/captains/logins/${encodeURIComponent(key)}`}
      id={key}
      tab="logins"
      list={<CaptainsHubScreen />}
      detail={<RuntimeLoginDetailScreen id={key} />}
    />
  );
}
