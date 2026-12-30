import { useLocalSearchParams } from 'expo-router';
import { AskScreen } from '../../../../screens/AskScreen';

/**
 * /conversations/:conversationId: one conversation (deep links, notifications, and links from other screens). `?prompt=`
 * leaves that text in its composer (a conversation opened to plan a backlog item, an incident or a workspace selection);
 * `?question=` opens it at the card of that question set (Needs You, a notification).
 */
export default function ConversationRoute() {
  const { conversationId, prompt, question } = useLocalSearchParams<{ conversationId?: string; prompt?: string; question?: string }>();
  return <AskScreen routeConversationId={conversationId || null} prefill={prompt || null} routeQuestionSetId={question || null} />;
}
