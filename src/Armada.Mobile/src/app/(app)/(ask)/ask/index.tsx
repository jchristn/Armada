import { Redirect, useLocalSearchParams, type Href } from 'expo-router';

/** /ask: the old address of /executives. The text of a first message goes along. */
export default function AskIndexRoute() {
  const { prompt } = useLocalSearchParams<{ prompt?: string }>();
  return <Redirect href={`/executives${prompt ? `?prompt=${encodeURIComponent(prompt)}` : ''}` as Href} />;
}
