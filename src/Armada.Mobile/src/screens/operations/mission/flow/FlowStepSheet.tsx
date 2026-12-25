import { useRef, useState } from 'react';
import { ScrollView, StyleSheet, View, type Text } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import { getMissionDiff, getMissionInstructions, getMissionLog } from 'armada-ai-client';
import type { MissionFlow } from 'armada-ai-client/types/models';
import type { FlowGraph, FlowNode, FlowStats } from '@dashboard/lib/missionFlow';
import type { FlowWords } from '@dashboard/lib/missionFlowWords';
import { Markdown } from '../../../../components/ask/Markdown';
import { DiffView } from '../../../../components/app/DiffView';
import { AppText, Button, CodeBlock, IconButton, KeyValueRow, LoadingState, ModalOverlay } from '../../../../components/ui';
import { useModalBack } from '../../../../components/ui/useModalBack';
import { useModalFocus } from '../../../../components/ui/useModalFocus';
import { useQuery } from '../../../../data/useQuery';
import { useLocale } from '../../../../i18n/LocaleContext';
import { formSheetFits, useLayout } from '../../../../navigation/useLayout';
import { useNotifications } from '../../../../notifications/NotificationContext';
import { copyText } from '../../../../platform/shareText';
import { useTheme } from '../../../../theme/ThemeContext';
import { radius, spacing } from '../../../../theme/typography';
import { sectionMarkdown } from './flowItems';
import { isRunNode, resultSections, useRequestSections, useRunSections, type FlowPageKind, type FlowSectionModel } from './useStepSections';

/** Lines of the run's log the Log page reads, as on the dashboard. */
export const FLOW_LOG_LINES = 500;
/** A sheet this wide puts its sections two to a row. */
export const TWO_COLUMN_SHEET_WIDTH = 760;

/** Copy text and say so. */
function useCopy(): (text: string) => Promise<void> {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  return async (text: string) => {
    try {
      await copyText(text);
      pushToast('success', t('Copied.'));
    } catch {
      pushToast('error', t('Copy failed.'));
    }
  };
}

/** One section: its title with the copy control in the upper right, its facts and prose, and its buttons. */
function StepSection({ section, onOpen, wide }: { section: FlowSectionModel; onOpen: (page: FlowPageKind) => void; wide: boolean }) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const copy = useCopy();
  return (
    <View testID={`flow-section-${section.name}`} style={[styles.section, wide ? styles.half : null, { backgroundColor: colors.surface, borderColor: colors.border }]}>
      <View style={styles.sectionHead}>
        <AppText variant="subheading" muted accessibilityRole="header" style={styles.sectionTitle}>{section.title}</AppText>
        <IconButton
          icon="copy-outline"
          color="textMuted"
          label={t('Copy {{section}}', { section: section.title })}
          onPress={() => void copy(sectionMarkdown(section.title, section.blocks))}
          testID={`flow-copy-${section.name}`}
        />
      </View>
      {section.blocks.map((block, index) => (block.kind === 'fact'
        ? <KeyValueRow key={`${block.label}${index}`} label={block.label} value={block.value} />
        : (
          <View key={`${block.label ?? ''}${index}`} style={[styles.prose, { borderBottomColor: colors.border }]} testID={`flow-prose-${section.name}-${index}`}>
            {block.label ? <AppText variant="caption" muted>{block.label}</AppText> : null}
            <Markdown preserveLineBreaks>{block.text}</Markdown>
          </View>
        )))}
      {section.actions.length > 0 ? (
        <View style={styles.actions}>
          {section.actions.map((action) => (
            <Button key={action.key} label={action.label} icon={action.icon} variant="secondary" onPress={() => onOpen(action.key)} testID={`flow-open-${action.key}`} />
          ))}
        </View>
      ) : null}
    </View>
  );
}

function Sections({ sections, onOpen, wide }: { sections: FlowSectionModel[]; onOpen: (page: FlowPageKind) => void; wide: boolean }) {
  return <View style={[styles.sections, wide ? styles.sectionsWide : null]}>{sections.map((section) => <StepSection key={section.name} section={section} onOpen={onOpen} wide={wide} />)}</View>;
}

function RunStep({ flow, node, words, now, onOpen, wide }: StepProps & { node: FlowNode }) {
  const { formatDateTime } = useLocale();
  const sections = useRunSections(flow, node.stage!, node.run!, words, now, formatDateTime);
  return <Sections sections={sections} onOpen={onOpen} wide={wide} />;
}

function RequestStep({ flow, words, onOpen, wide }: StepProps) {
  const { formatDateTime } = useLocale();
  return <Sections sections={useRequestSections(flow, words, formatDateTime)} onOpen={onOpen} wide={wide} />;
}

function ResultStep({ flow, graph, stats, words, onOpen, wide }: StepProps & { graph: FlowGraph; stats: FlowStats }) {
  const { formatDateTime } = useLocale();
  return <Sections sections={resultSections(flow, graph, stats, words, formatDateTime)} onOpen={onOpen} wide={wide} />;
}

interface StepProps {
  flow: MissionFlow;
  words: FlowWords;
  now: number;
  onOpen: (page: FlowPageKind) => void;
  wide: boolean;
}

/** The instructions, the diff or the log of a stage, read when opened, with a copy control for what it shows. */
function StepPage({ missionId, kind }: { missionId: string; kind: FlowPageKind }) {
  const { t } = useLocale();
  const copy = useCopy();
  const read = useQuery<string>(async () => {
    if (kind === 'log') return (await getMissionLog(missionId, FLOW_LOG_LINES)).log ?? '';
    if (kind === 'instructions') return (await getMissionInstructions(missionId)).content ?? '';
    const diff = await getMissionDiff(missionId);
    return diff?.diff ?? '';
  }, [missionId, kind]);
  if (read.loading && read.data === null) return <LoadingState label={kind === 'log' ? t('Loading log...') : t('Loading...')} />;
  const failed = read.error && read.data === null ? t('Could not be read: {{message}}', { message: read.error }) : null;
  const text = read.data ?? '';
  const empty = kind === 'log' ? t('No log output') : kind === 'instructions' ? t('No mission instructions found.') : '';
  return (
    <View style={styles.fill} testID={`flow-page-${kind}`}>
      <View style={styles.pageTools}>
        <AppText variant="caption" muted style={styles.fill}>{kind === 'log' ? t('Last {{count}} lines', { count: FLOW_LOG_LINES }) : ''}</AppText>
        {text ? <Button label={t('Copy')} icon="copy-outline" variant="ghost" onPress={() => void copy(text)} testID={`flow-page-copy-${kind}`} /> : null}
        <Button label={t('Refresh')} icon="refresh" variant="ghost" onPress={() => void read.reload()} testID={`flow-page-refresh-${kind}`} />
      </View>
      {kind === 'diff' && !failed ? <DiffView rawDiff={text} testID="flow-page-diff-view" /> : (
        <ScrollView contentContainerStyle={styles.pageBody} testID={`flow-page-scroll-${kind}`}>
          {failed ? <AppText color="danger">{failed}</AppText>
            : kind === 'instructions' && text ? <Markdown>{text}</Markdown>
              : <CodeBlock wrap text={text || empty} testID={`flow-page-text-${kind}`} />}
        </ScrollView>
      )}
    </View>
  );
}

export interface FlowStepSheetProps {
  flow: MissionFlow;
  graph: FlowGraph;
  stats: FlowStats;
  /** The step whose details are shown; null keeps the sheet closed. */
  node: FlowNode | null;
  words: FlowWords;
  now: number;
  onClose: () => void;
  /** Opens a stage's own mission screen. */
  onOpenMission: (missionId: string) => void;
}

/**
 * What is behind a step of the flow: Inputs, Output, Telemetry and Result, each with its copy control. A full-screen
 * sheet on a phone and a large centered sheet on a tablet, on the app's ModalOverlay, with the X in the upper right.
 * Instructions, Diff and Log open as a page inside the sheet, with Back to the step; Android back closes that page first.
 */
export function FlowStepSheet({ flow, graph, stats, node, words, now, onClose, onOpenMission }: FlowStepSheetProps) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const insets = useSafeAreaInsets();
  const { width, height } = useLayout();
  const centered = formSheetFits(width, height);
  const titleRef = useRef<Text | null>(null);
  const open = node !== null;
  const onShow = useModalFocus(open, titleRef);
  const [page, setPage] = useState<{ node: string; kind: FlowPageKind } | null>(null);
  const shownPage = page && node && page.node === node.id ? page.kind : null;
  const close = () => { setPage(null); onClose(); };
  const onBack = useModalBack(() => (shownPage ? setPage(null) : close()));
  const sheetWidth = centered ? Math.min(width * 0.94, 1200) : width;
  const wide = sheetWidth >= TWO_COLUMN_SHEET_WIDTH;

  const name = node ? words.title(node, flow) : '';
  const duty = node?.stage ? words.dutyOf(node.stage) : null;
  const subtitle = node ? [duty !== name ? duty : null, node.kind === 'request' ? null : t(node.status), words.attempts(node)].filter(Boolean).join(', ') : '';
  const pageTitle = shownPage === 'log' ? t('Log') : shownPage === 'diff' ? t('Diff') : shownPage === 'instructions' ? t('Instructions') : null;
  const openPage = (kind: FlowPageKind) => { if (node) setPage({ node: node.id, kind }); };

  return (
    <ModalOverlay
      visible={open}
      kind="sheet"
      onRequestClose={onBack}
      onShow={onShow}
      onBackdropPress={centered ? close : undefined}
      backdropLabel={t('Close')}
      contentStyle={centered ? styles.centeredHost : null}
    >
      <View
        testID="flow-step-sheet"
        accessibilityViewIsModal
        style={[
          centered ? [styles.large, { width: sheetWidth }] : styles.full,
          { backgroundColor: colors.background, borderColor: colors.border, paddingTop: centered ? spacing.sm : insets.top, paddingBottom: centered ? spacing.sm : insets.bottom, paddingLeft: centered ? 0 : insets.left, paddingRight: centered ? 0 : insets.right },
        ]}
      >
        <View style={[styles.header, { borderBottomColor: colors.border }]}>
          {shownPage ? <IconButton icon="chevron-back" label={t('Back to {{name}}', { name })} onPress={() => setPage(null)} testID="flow-page-back" /> : null}
          <View style={styles.titles}>
            <AppText ref={titleRef} variant="heading" accessibilityRole="header" numberOfLines={2} testID="flow-step-title">{pageTitle ? `${pageTitle}: ${name}` : name}</AppText>
            {subtitle && !shownPage ? <AppText variant="caption" muted testID="flow-step-subtitle">{subtitle}</AppText> : null}
          </View>
          <IconButton icon="close" color="textMuted" label={t('Close')} onPress={close} testID="flow-step-close" />
        </View>
        {node && shownPage && node.stage ? <StepPage missionId={node.stage.missionId} kind={shownPage} /> : null}
        {node && !shownPage ? (
          <ScrollView contentContainerStyle={styles.body} testID="flow-step-body">
            {node.stage ? (
              <Button
                label={t('Open the mission page of this stage')}
                icon="open-outline"
                variant="ghost"
                onPress={() => { close(); onOpenMission(node.stage!.missionId); }}
                testID="flow-step-open-mission"
                style={styles.openMission}
              />
            ) : null}
            {node.kind === 'request' ? <RequestStep flow={flow} words={words} now={now} onOpen={openPage} wide={wide} /> : null}
            {node.kind === 'result' ? <ResultStep flow={flow} graph={graph} stats={stats} words={words} now={now} onOpen={openPage} wide={wide} /> : null}
            {isRunNode(node) ? <RunStep key={node.id} flow={flow} node={node} words={words} now={now} onOpen={openPage} wide={wide} /> : null}
          </ScrollView>
        ) : null}
      </View>
    </ModalOverlay>
  );
}

const styles = StyleSheet.create({
  fill: { flex: 1 },
  centeredHost: { justifyContent: 'center', alignItems: 'center' },
  full: { flex: 1 },
  large: { height: '92%', maxHeight: '92%', borderRadius: radius.lg, borderWidth: StyleSheet.hairlineWidth, overflow: 'hidden' },
  header: { flexDirection: 'row', alignItems: 'center', paddingLeft: spacing.lg, paddingRight: spacing.xs, paddingVertical: spacing.xs, gap: spacing.xs, borderBottomWidth: StyleSheet.hairlineWidth },
  titles: { flex: 1, gap: 2 },
  body: { padding: spacing.md, paddingBottom: spacing.xxl, gap: spacing.md },
  openMission: { alignSelf: 'flex-start' },
  sections: { gap: spacing.md },
  sectionsWide: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'flex-start' },
  section: { borderRadius: radius.md, borderWidth: StyleSheet.hairlineWidth, overflow: 'hidden' },
  half: { flexBasis: '48%', flexGrow: 1 },
  sectionHead: { flexDirection: 'row', alignItems: 'center', paddingLeft: spacing.lg, paddingRight: spacing.xs },
  sectionTitle: { flex: 1, textTransform: 'uppercase' },
  prose: { paddingHorizontal: spacing.lg, paddingVertical: spacing.sm, gap: spacing.xs, borderBottomWidth: StyleSheet.hairlineWidth },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, padding: spacing.md },
  pageTools: { flexDirection: 'row', alignItems: 'center', paddingHorizontal: spacing.md, gap: spacing.xs },
  pageBody: { padding: spacing.md, paddingBottom: spacing.xxl },
});
