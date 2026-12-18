import { useLocalSearchParams } from 'expo-router';
import { AskScreen } from '../../../../screens/AskScreen';

/** /conversations/:conversationId: one conversation (deep links, notifications, and links from other screens). */
export default function ConversationRoute() {
  const { conversationId } = useLocalSearchParams<{ conversationId?: string }>();
  return <AskScreen routeConversationId={conversationId || null} />;
}
