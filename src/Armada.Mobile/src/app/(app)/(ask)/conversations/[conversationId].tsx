import { useLocalSearchParams } from 'expo-router';
import { AskScreen } from '../../../../screens/AskScreen';

/**
 * /conversations/:conversationId: one conversation (deep links, notifications, and links from other screens). `?prompt=`
 * leaves that text in its composer (a conversation opened to plan a backlog item, an incident or a workspace selection).
 */
export default function ConversationRoute() {
  const { conversationId, prompt } = useLocalSearchParams<{ conversationId?: string; prompt?: string }>();
  return <AskScreen routeConversationId={conversationId || null} prefill={prompt || null} />;
}
