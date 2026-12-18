import { Redirect, useLocalSearchParams, type Href } from 'expo-router';

/** /ask/:conversationId: the old address of /conversations/:conversationId. */
export default function AskConversationRoute() {
  const { conversationId } = useLocalSearchParams<{ conversationId?: string }>();
  return <Redirect href={`/conversations/${encodeURIComponent(String(conversationId ?? ''))}` as Href} />;
}
