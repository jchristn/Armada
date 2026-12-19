import { useLocalSearchParams } from 'expo-router';
import { ArtifactScreen } from '@/screens/artifacts/ArtifactScreen';

/** /artifacts/:id: one artifact in its viewer. */
export default function Screen() {
  const params = useLocalSearchParams<{ id?: string }>();
  return <ArtifactScreen id={String(params.id ?? '')} />;
}
