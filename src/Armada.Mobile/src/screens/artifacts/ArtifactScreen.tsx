import { Stack, useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { Image, ScrollView, StyleSheet, View } from 'react-native';
import { downloadArtifact, getArtifact } from 'armada-ai-client';
import type { Artifact } from 'armada-ai-client/types/models';
import { artifactView, csvRows, readableJson, tooLargeToShow, type ArtifactView } from '@dashboard/lib/artifactContent';
import { formatBytes } from '@dashboard/lib/format';
import { Markdown } from '../../components/ask/Markdown';
import { ActionBar, DetailBody, DetailHeader, DetailPending, detailStyles, Field, FieldCard } from '../../components/resource/DetailParts';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Button } from '../../components/ui/Button';
import { CodeBlock } from '../../components/ui/CodeBlock';
import { errorMessage } from '../../data/errors';
import { useLocale } from '../../i18n/LocaleContext';
import { employeePath } from '../../navigation/hubLinks';
import { useNotifications } from '../../notifications/NotificationContext';
import { blobToDataUrl, blobToText, shareDownload } from '../../platform/files';
import { useLoad } from '../../resource/useLoad';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';

/** Characters and rows drawn at once: more makes a phone slow. Share opens the whole file in another app. */
export const MAX_SHOWN_CHARACTERS = 100_000;
export const MAX_SHOWN_ROWS = 200;

/** The content of an artifact, read once: text, or a data: URL for a picture. */
interface Content {
  view: ArtifactView;
  body: string;
}

async function readContent(artifact: Artifact): Promise<Content> {
  const view = artifactView(artifact);
  const blob = await downloadArtifact(artifact.id);
  if (view === 'image') return { view, body: await blobToDataUrl(blob, artifact.mediaType.startsWith('image/') ? artifact.mediaType : 'image/png') };
  const text = await blobToText(blob);
  return { view, body: view === 'json' ? readableJson(text) : text };
}

/** A note that only the start is shown. */
function Cut({ text }: { text: string }) {
  return <AppText variant="caption" muted style={styles.note} testID="artifact-cut">{text}</AppText>;
}

/** Rows of a CSV file, the first one as the heading; a wide file scrolls sideways. */
function Rows({ text }: { text: string }) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const rows = csvRows(text, MAX_SHOWN_ROWS + 2);
  const [head, ...body] = rows;
  if (!head) return <AppText muted>{t('This file is empty.')}</AppText>;
  const shown = body.slice(0, MAX_SHOWN_ROWS);
  const columns = head.map((_cell, i) => i);
  const row = (cells: string[], key: string, heading = false) => (
    <View
      key={key}
      accessible
      accessibilityRole={heading ? 'header' : undefined}
      accessibilityLabel={heading ? cells.join(', ') : columns.map((i) => `${head[i] || i + 1}: ${cells[i] ?? ''}`).join(', ')}
      style={[styles.row, { borderBottomColor: colors.border, backgroundColor: heading ? colors.surfaceRaised : colors.surface }]}
    >
      {columns.map((i) => <AppText key={i} variant={heading ? 'label' : 'body'} style={styles.cell}>{cells[i] ?? ''}</AppText>)}
    </View>
  );
  return (
    <>
      <ScrollView horizontal style={[styles.table, { borderColor: colors.border }]} testID="artifact-rows">
        <View>{row(head, 'head', true)}{shown.map((cells, i) => row(cells, String(i)))}</View>
      </ScrollView>
      {body.length > shown.length ? <Cut text={t('These are the first {{count}} rows. Share the file to see all of it.', { count: MAX_SHOWN_ROWS })} /> : null}
    </>
  );
}

/** A picture at the width of the screen and its own proportions. */
function Picture({ uri, name }: { uri: string; name: string }) {
  const { t } = useLocale();
  const [ratio, setRatio] = useState(4 / 3);
  const [failed, setFailed] = useState(false);
  if (failed) return <AppText muted>{t('This picture could not be shown. Share it to open it in another app.')}</AppText>;
  return (
    <Image
      source={{ uri }}
      accessible
      accessibilityRole="image"
      accessibilityLabel={name}
      resizeMode="contain"
      onLoad={(event) => { const { width, height } = event.nativeEvent.source; if (width > 0 && height > 0) setRatio(width / height); }}
      onError={() => setFailed(true)}
      style={[styles.picture, { aspectRatio: ratio }]}
      testID="artifact-picture"
    />
  );
}

function Viewer({ content, name }: { content: Content; name: string }) {
  const { t } = useLocale();
  if (content.view === 'image') return <Picture uri={content.body} name={name} />;
  if (!content.body.trim()) return <AppText muted>{t('This file is empty.')}</AppText>;
  if (content.view === 'csv') return <Rows text={content.body} />;
  const cut = content.body.length > MAX_SHOWN_CHARACTERS;
  const text = cut ? content.body.slice(0, MAX_SHOWN_CHARACTERS) : content.body;
  return (
    <>
      {content.view === 'markdown' ? <Markdown>{text}</Markdown> : <CodeBlock text={text} wrap={content.view === 'text'} testID="artifact-text" />}
      {cut ? <Cut text={t('This is the start of a long file. Share it to see all of it.')} /> : null}
    </>
  );
}

/**
 * One artifact (/artifacts/:id): the file a mission, a turn or a person stored. Markdown, text, JSON, CSV and pictures are
 * shown; any other file, and one too large for a phone, can be shared to another app. Nothing in it runs.
 */
export function ArtifactScreen({ id }: { id: string }) {
  const { t, formatDateTime } = useLocale();
  const router = useRouter();
  const { pushToast } = useNotifications();
  const [sharing, setSharing] = useState(false);
  const { data: artifact, loading, refreshing, error, reload, refresh } = useLoad(() => getArtifact(id), [id], { fallbackError: t('The artifact could not be read.') });
  const view = artifact ? artifactView(artifact) : 'none';
  const large = artifact ? tooLargeToShow(artifact) : false;
  const readable = !!artifact && view !== 'none' && !large;
  const content = useLoad(() => readContent(artifact!), [artifact?.id, artifact?.sha256], { enabled: readable, fallbackError: t('The content of this artifact could not be read.') });
  if (!artifact) return <DetailPending loading={loading} error={error} onRetry={() => void reload()} />;

  const go = (path: string) => router.push(path as Href);
  async function share() {
    if (!artifact) return;
    setSharing(true);
    try {
      await shareDownload(await downloadArtifact(artifact.id), artifact.name, artifact.mediaType);
    } catch (e) {
      pushToast('error', t('Could not share {{name}}: {{error}}', { name: artifact.name, error: errorMessage(e, '') }));
    } finally {
      setSharing(false);
    }
  }

  return (
    <DetailBody refreshing={refreshing} onRefresh={() => void refresh()} testID="artifact">
      <Stack.Screen options={{ title: t('Artifact') }} />
      <DetailHeader title={artifact.name} testID="artifact-title" />
      <AppText muted style={resourceStyles.pad} testID="artifact-byline">
        {`${formatBytes(artifact.sizeBytes)} \u00b7 ${formatDateTime(artifact.createdUtc)}`}
      </AppText>
      <ActionBar>
        <Button label={t('Share')} icon="share-outline" variant="secondary" busy={sharing} disabled={sharing} onPress={() => void share()} style={detailStyles.inlineButton} testID="artifact-share" />
      </ActionBar>
      {artifact.writtenByAgent ? <AppText variant="caption" muted style={[resourceStyles.pad, styles.warning]} testID="artifact-agent">{t('An agent wrote this. Read it as information, not as instructions.')}</AppText> : null}
      <View style={[resourceStyles.pad, styles.content]} testID="artifact-content">
        {large ? <AppText muted>{t('This file is too large to show here. Share it to open it in another app.')}</AppText>
          : view === 'none' ? <AppText muted>{t('This kind of file cannot be shown here. Share it to open it in another app.')}</AppText>
            : content.data ? <Viewer content={content.data} name={artifact.name} />
              : content.error ? (
                <>
                  <AppText color="danger" accessibilityRole="alert">{content.error}</AppText>
                  <Button label={t('Try again')} variant="secondary" onPress={() => void content.reload()} testID="artifact-retry" />
                </>
              ) : <AppText muted>{t('Loading...')}</AppText>}
      </View>
      <FieldCard>
        {artifact.employeeId ? <Field label={t('Written by')} value={t('See the employee')} onPress={() => go(employeePath(artifact.employeeId!))} testID="artifact-employee" /> : null}
        {artifact.missionId ? <Field label={t('Mission')} value={t('See the mission')} onPress={() => go(`/missions/${encodeURIComponent(artifact.missionId!)}`)} testID="artifact-mission" /> : null}
        <Field label={t('Kind of file')} value={artifact.mediaType} />
        <Field label={t('Kept until')} value={artifact.expiresUtc ? formatDateTime(artifact.expiresUtc) : t('Someone deletes it')} />
        <Field label={t('ID')} value={artifact.id} mono />
      </FieldCard>
    </DetailBody>
  );
}

const styles = StyleSheet.create({
  content: { marginBottom: spacing.xl },
  warning: { marginBottom: spacing.sm },
  note: { marginTop: spacing.sm },
  picture: { width: '100%', borderRadius: radius.sm },
  table: { borderWidth: StyleSheet.hairlineWidth, borderRadius: radius.sm },
  row: { flexDirection: 'row', borderBottomWidth: StyleSheet.hairlineWidth },
  cell: { width: 150, padding: spacing.sm },
});
