import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { enumerateArtifacts } from 'armada-ai-client';
import { formatBytes } from '@dashboard/lib/format';
import { AppText, Button, ListRow, Section } from '../../components/ui';
import { useLocale } from '../../i18n/LocaleContext';
import { artifactPath } from '../../navigation/hubLinks';
import { useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';

/** Artifacts listed at first, and how many more each "Show more" adds. */
const PAGE = 10;

/**
 * The files a mission stored or was given, newest first, each opening in the viewer. `expected` is a mission without a
 * repository, whose answer is an artifact: there an empty list says so. Otherwise an empty list shows nothing.
 */
export function MissionArtifacts({ missionId, expected, onOpen }: { missionId: string; expected: boolean; onOpen: (path: string) => void }) {
  const { t, formatRelativeTime } = useLocale();
  const [count, setCount] = useState(PAGE);
  const { data, loading, error, reload } = useLoad(() => enumerateArtifacts({ missionId, maxResults: count }), [missionId, count], { live: ['artifact.'], fallbackError: t('The artifacts could not be read.') });
  const rows = data?.objects ?? [];
  if (!expected && rows.length === 0 && !error) return null;
  const total = data?.totalRecords ?? rows.length;
  return (
    <Section title={total > 0 ? t('Artifacts ({{count}})', { count: total }) : t('Artifacts')}>
      {rows.map((artifact) => (
        <ListRow
          key={artifact.id}
          icon="document-outline"
          title={artifact.name}
          subtitle={`${formatBytes(artifact.sizeBytes)} \u00b7 ${formatRelativeTime(artifact.createdUtc)}`}
          onPress={() => onOpen(artifactPath(artifact.id))}
          testID={`artifact-row-${artifact.id}`}
        />
      ))}
      {error && rows.length === 0 ? (
        <View style={styles.pad}>
          <AppText color="danger" accessibilityRole="alert">{error}</AppText>
          <Button label={t('Try again')} variant="secondary" onPress={() => void reload()} testID="artifacts-retry" />
        </View>
      ) : rows.length === 0 ? (
        <View style={styles.pad}><AppText muted testID="artifacts-empty">{loading ? t('Loading...') : t('No artifacts yet. What this mission writes appears here.')}</AppText></View>
      ) : total > rows.length ? <Button label={t('Show more')} variant="ghost" onPress={() => setCount(count + PAGE)} testID="artifacts-more" /> : null}
    </Section>
  );
}

const styles = StyleSheet.create({
  pad: { paddingHorizontal: spacing.lg, paddingVertical: spacing.sm, gap: spacing.sm },
});
