import { Redirect, useLocalSearchParams, useRouter, type Href } from 'expo-router';
import { ExecutiveDetailScreen } from '../../../../screens/executives/ExecutiveDetailScreen';

/** /executives/:executiveId: its conversations in the Executives tab, or with `?tab=desk` and `?tab=members` its own page. */
export default function ExecutiveRoute() {
  const { executiveId, tab, prompt } = useLocalSearchParams<{ executiveId?: string; tab?: string; prompt?: string }>();
  const router = useRouter();
  const key = String(executiveId ?? '');
  if (tab === 'desk' || tab === 'members') return <ExecutiveDetailScreen id={key} tab={tab} onTabChange={(next) => router.setParams({ tab: next })} />;
  return <Redirect href={`/executives?executive=${encodeURIComponent(key)}${prompt ? `&prompt=${encodeURIComponent(prompt)}` : ''}` as Href} />;
}
