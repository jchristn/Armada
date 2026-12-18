import { useLocalSearchParams } from 'expo-router';
import { AskScreen } from '../../../../screens/AskScreen';

/**
 * /executives: a new conversation with the executive the person talked to last, or the last conversation on the first
 * visit of an app session. `?prompt=` opens a new conversation with that text in the composer, and `?executive=` picks
 * whom it is with.
 */
export default function ExecutivesRoute() {
  const { prompt, executive } = useLocalSearchParams<{ prompt?: string; executive?: string }>();
  return <AskScreen routeConversationId={null} routeExecutiveId={executive || null} prefill={prompt || null} />;
}
