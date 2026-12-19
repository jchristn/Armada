import { cancelVoyage, createMission, getMission, getVoyage, getVoyageBlockers, listMissions, purgeVoyage } from 'armada-ai-client';
import { BLOCKER_REASON_LABEL, blockersByMission } from '@dashboard/lib/voyageBlockers';
import { listAll } from 'armada-ai-client/paging';
import { findLandingMode, getVoyageLandingModes } from '@dashboard/lib/vesselForm';
import {
  formatDeliveryMode,
  isVoyageActive,
  retryMissionPayload,
  splitVoyageResponse,
  voyageProgressFromDetail,
  VOYAGE_MISSION_PAGE_SIZE,
  voyageCaptainAssignments,
} from '@dashboard/lib/voyageDetail';
import { describeCaptainTarget } from '@dashboard/lib/captainTarget';
import { loginIdentity } from '@dashboard/lib/runtimeLogins';
import { useLoginLookup } from '../../data/useLoginLookup';
import { assignmentPath, assignmentText } from './voyage/voyageAssignments';
import type { EnumerationResult, Mission, MissionPlaybookSnapshot, Voyage, VoyageBlockerReport, VoyageProgress } from 'armada-ai-client/types/models';
import { Stack, useRouter, type Href } from 'expo-router';
import { useMemo, useState } from 'react';
import { RefreshControl, StyleSheet, View } from 'react-native';
import { EntityStatusBadge } from '../../components/app/EntityStatusBadge';
import { JsonSheet } from '../../components/app/JsonSheet';
import { useConfirm } from '../../components/app/useConfirm';
import { ActionSheet, AppText, Button, EmptyState, ErrorState, ListRow, LoadingState, Screen, Section } from '../../components/ui';
import { KeyValueRow } from '../../components/ui/KeyValueRow';
import { ProgressBar } from '../../components/ui/ProgressBar';
import { detailLoadError } from '../../data/errors';
import { useLiveRefresh } from '../../data/useLiveRefresh';
import { useNameLookups } from '../../data/useNameLookups';
import { useQuery } from '../../data/useQuery';
import { opensHere } from '../../contract/legacy/server';
import { useLocale } from '../../i18n/LocaleContext';
import { tellRemainder } from './voyageRemainder';
import { useNotifications } from '../../notifications/NotificationContext';
import { useTheme } from '../../theme/ThemeContext';
import { spacing } from '../../theme/typography';
import type { OperationsDetailProps } from './listTypes';
import { MissionOutputSheet, type MissionOutputRequest } from '../../components/app/MissionOutputSheet';
import { BlackBoxPanel } from '../blackbox/BlackBoxPanel';
import { voyageMayHaveBlackBox } from '../blackbox/blackBoxModel';
import { VoyageCascadeSection } from '../blackbox/VoyageCascadeSection';
import { VoyageTreeSection } from './voyage/VoyageTreeSection';
import { VoyageBlockerBadge, VoyageBlockerSection } from './voyage/VoyageBlockerSection';
import { dispatchWarningsOf, firstWarningMessage, mergeWarnings, warningCount } from '../blackbox/insightModel';

interface VoyageData {
  voyage: Voyage;
  /** Server counts over every mission of the voyage (null for a bare voyage reply). */
  detail: VoyageProgress | null;
  /** The first `pages` pages of the voyage's missions, oldest first. */
  missions: Mission[];
  /** Missions in the voyage, from the paged read. */
  totalMissions: number;
  /** Playbook snapshots of the voyage's first mission (list reads carry none). */
  snapshots: MissionPlaybookSnapshot[];
}

/** Loads a voyage with its counts and the first `pages` pages of its missions (never the whole list at once). */
export async function loadVoyageData(id: string, pages = 1): Promise<VoyageData> {
  const parts = splitVoyageResponse(await getVoyage(id));
  const missions: Mission[] = [];
  let totalMissions = parts.detail?.totalMissions ?? 0;
  try {
    let continuationToken: string | null | undefined;
    for (let read = 0; read < pages; read++) {
      const result: EnumerationResult<Mission> | null = await listMissions({ maxResults: VOYAGE_MISSION_PAGE_SIZE, continuationToken, filters: { voyageId: id, order: 'CreatedAscending' } });
      missions.push(...(result?.objects ?? []));
      totalMissions = result?.totalRecords ?? totalMissions;
      continuationToken = result?.continuationToken;
      if (!continuationToken) break;
    }
  } catch {
    // The voyage stays readable when its missions cannot be listed.
  }
  let snapshots: MissionPlaybookSnapshot[] = [];
  if (missions[0]) snapshots = (await getMission(missions[0].id).catch(() => null))?.playbookSnapshots ?? [];
  return { voyage: parts.voyage, detail: parts.detail, missions, totalMissions, snapshots };
}

/** The query string a prefilled form reads (Run Check, Draft Release): empty values are left out. */
export function prefillQuery(values: Record<string, string | null | undefined>): string {
  const pairs = Object.entries(values).filter(([, v]) => !!v).map(([k, v]) => `${encodeURIComponent(k)}=${encodeURIComponent(v as string)}`);
  return pairs.length ? `?${pairs.join('&')}` : '';
}

/**
 * Voyage detail (the dashboard's /voyages/:id): status, details, landing configuration, captain assignments,
 * timestamps, progress, playbooks, and the voyage's missions with their diff and log; cancel, retry failed,
 * delete, Run Check, Draft Release, and View JSON. A failed or cancelled voyage shows its black box. Follows the
 * voyage and its missions live.
 */
export function VoyageDetail({ id, embedded }: OperationsDetailProps) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { colors } = useTheme();
  const router = useRouter();
  const { pushToast } = useNotifications();
  const lookups = useNameLookups({ vessels: true, captains: true });
  const [pages, setPages] = useState(1);
  const query = useQuery(() => loadVoyageData(id, pages), [id, pages], t('Failed to load voyage.'));
  const [confirmElement, confirm] = useConfirm('voyage-confirm');
  const [error, setError] = useState('');
  const [jsonOpen, setJsonOpen] = useState(false);
  const [deleted, setDeleted] = useState(false);
  const [output, setOutput] = useState<MissionOutputRequest | null>(null);
  const [missionMenu, setMissionMenu] = useState<Mission | null>(null);
  const landingModes = getVoyageLandingModes(t);

  // Why the voyage is not finished (R17-6.4); a failed read shows no blockers.
  const blockerQuery = useQuery<VoyageBlockerReport | null>(() => Promise.resolve().then(() => getVoyageBlockers(id)).catch(() => null), [id]);
  const blockerMap = useMemo(() => blockersByMission(blockerQuery.data), [blockerQuery.data]);
  useLiveRefresh(['mission.', 'voyage.'], () => { void query.reload(); void blockerQuery.reload(); }, !deleted);
  const loaded = query.data?.voyage;
  // Login names for the assignment rows (any captain on a login) and the voyage's default target.
  const assignmentLogins = useLoginLookup(loaded ? [loaded.captainTarget?.loginId, ...voyageCaptainAssignments(loaded).map((a) => a.loginId)] : []);

  const title = query.data?.voyage.title || query.data?.voyage.id || t('Voyage');
  const header = embedded ? null : <Stack.Screen options={{ title }} />;

  if (deleted) {
    return <>{header}<EmptyState icon="trash-outline" title={t('Voyage "{{title}}" deleted.', { title })} /></>;
  }
  if (query.loading) return <>{header}<LoadingState label={t('Loading...')} /></>;
  if (!query.data) {
    const failed = detailLoadError(t, query.failure, query.error, t('Voyage not found.'), t('Failed to load voyage.'));
    return (
      <>
        {header}
        <ErrorState title={failed.title} message={failed.message} retryLabel={t('Retry')} onRetry={() => void query.refresh()} />
      </>
    );
  }

  const { voyage, missions, detail, totalMissions } = query.data;
  const targetNames = {
    captainName: (id: string) => lookups.captainName(id),
    loginName: (id: string) => { const l = assignmentLogins.get(id); return l ? loginIdentity(l) : null; },
  };
  const progress = voyageProgressFromDetail(detail ?? { totalMissions, missionCountsByStatus: {} });
  const landing = findLandingMode(landingModes, voyage.landingMode);
  // 1.6.0 voyages store assignment rows; the legacy JSON column is read only when there are none.
  const overrides = voyageCaptainAssignments(voyage);
  const snapshots = query.data.snapshots;
  const selections = voyage.selectedPlaybooks ?? [];
  const failedCount = progress.failed;
  const first = missions[0];
  const message = (e: unknown) => (e instanceof Error ? e.message : String(e));

  const handleCancel = () => confirm({
    title: t('Cancel Voyage'),
    message: t('Cancel this voyage? Missions that wait are cancelled. Missions that already run go on.'),
    confirmLabel: t('Cancel Voyage'),
    danger: true,
    onConfirm: async () => {
      try {
        const result = await cancelVoyage(voyage.id);
        pushToast('warning', t('Voyage "{{title}}" cancelled.', { title: voyage.title || voyage.id }));
        tellRemainder(t, confirm, result);
        void query.reload();
      } catch (e) {
        setError(t('Cancel failed: {{message}}', { message: message(e) }));
      }
    },
  });

  const handleDelete = () => confirm({
    title: t('Delete Voyage'),
    message: t('Permanently delete this voyage and all its missions? This cannot be undone.'),
    confirmLabel: t('Delete'),
    danger: true,
    onConfirm: async () => {
      try {
        await purgeVoyage(voyage.id);
        pushToast('warning', t('Voyage "{{title}}" deleted.', { title: voyage.title || voyage.id }));
        if (embedded) setDeleted(true);
        else if (router.canGoBack()) router.back();
        else router.replace('/missions?tab=voyages' as Href);
      } catch (e) {
        setError(t('Delete failed: {{message}}', { message: message(e) }));
      }
    },
  });

  const handleRetryFailed = () => confirm({
    title: t('Retry Failed Missions'),
    message: t('Retry {{count}} failed mission(s)? New missions will be created with the same parameters.', { count: failedCount }),
    confirmLabel: t('Retry Failed'),
    onConfirm: async () => {
      try {
        // Every failed mission, read explicitly in bounded pages (not only the missions loaded on screen).
        const failed = (await listAll(listMissions, { filters: { voyageId: voyage.id, status: 'Failed' } })).objects ?? [];
        const created = [];
        for (const m of failed) created.push(dispatchWarningsOf(await createMission(retryMissionPayload(m))));
        pushToast('success', t('Retried {{count}} failed mission(s).', { count: failed.length }));
        const dispatchWarnings = mergeWarnings(created);
        if (warningCount(dispatchWarnings) > 0) pushToast('warning', t('Dispatched with {{count}} warning(s): {{message}}', { count: warningCount(dispatchWarnings), message: firstWarningMessage(dispatchWarnings) }));
        void query.reload();
      } catch (e) {
        setError(t('Retry failed: {{message}}', { message: message(e) }));
      }
    },
  });

  return (
    <Screen
      testID="voyage-detail"
      refreshControl={<RefreshControl refreshing={query.refreshing} onRefresh={() => void query.refresh()} tintColor={colors.primary} />}
    >
      {header}
      {confirmElement}
      <View style={styles.head}>
        <AppText variant="heading" accessibilityRole="header" testID="voyage-detail-title" selectable>{title}</AppText>
        <EntityStatusBadge status={voyage.status} testID="voyage-detail-status" />
      </View>
      {error || query.error ? (
        <View style={styles.pad}>
          <AppText color="danger" accessibilityRole="alert" testID="voyage-detail-error">{error || query.error}</AppText>
        </View>
      ) : null}

      <View style={styles.actions}>
        {opensHere('/checks') ? <Button
          testID="voyage-run-check"
          variant="secondary"
          label={t('Run Check')}
          onPress={() => router.push(`/checks${prefillQuery({ vesselId: detail?.vesselId ?? first?.vesselId, voyageId: voyage.id, branchName: first?.branchName, label: voyage.title })}` as Href)}
        /> : null}
        {opensHere('/releases/new') ? <Button
          testID="voyage-draft-release"
          variant="secondary"
          label={t('Draft Release')}
          onPress={() => router.push(`/releases/new${prefillQuery({
            vesselId: detail?.vesselId ?? first?.vesselId,
            // The release links the voyage; its missions follow from it.
            voyageIds: voyage.id,
            title: voyage.title ? `${voyage.title} Release` : 'Voyage Release',
          })}` as Href)}
        /> : null}
        {isVoyageActive(voyage.status) ? <Button testID="voyage-cancel" variant="danger" label={t('Cancel Voyage')} onPress={handleCancel} /> : null}
        {failedCount > 0 ? <Button testID="voyage-retry-failed" variant="secondary" label={`${t('Retry Failed')} (${failedCount})`} onPress={handleRetryFailed} /> : null}
        <Button testID="voyage-json" variant="ghost" label={t('View JSON')} onPress={() => setJsonOpen(true)} />
        {!isVoyageActive(voyage.status) ? <Button testID="voyage-delete" variant="danger" label={t('Delete')} onPress={handleDelete} /> : null}
      </View>

      {progress.total > 0 ? (
        <View style={styles.progress}>
          <ProgressBar percent={progress.percent} color="primary" label={t('Progress')} testID="voyage-progress" />
          <AppText variant="caption" muted testID="voyage-progress-text">
            {t('{{completed}}/{{total}} complete, {{failed}} failed', { completed: progress.completed, total: progress.total, failed: progress.failed })}
          </AppText>
        </View>
      ) : null}

      {opensHere('/blackbox') && voyageMayHaveBlackBox(voyage.status) ? <BlackBoxPanel source={{ kind: 'voyage', id: voyage.id }} /> : null}
      {opensHere('/blackbox') && (voyageMayHaveBlackBox(voyage.status) || failedCount > 0) ? <VoyageCascadeSection voyageId={voyage.id} /> : null}
      <VoyageBlockerSection
        report={blockerQuery.data}
        captains={lookups.captains}
        onChanged={() => { void query.reload(); void blockerQuery.reload(); }}
        onError={setError}
      />
      <VoyageTreeSection voyageId={voyage.id} missionLimit={missions[0]?.vesselId ? lookups.vessels.find(v => v.id === missions[0].vesselId)?.maxParallelMissionsPerVoyage : undefined} />

      <Section title={t('Details')}>
        <KeyValueRow label={t('ID')} value={voyage.id} mono />
        <KeyValueRow label={t('Description')} value={voyage.description} />
      </Section>

      <Section title={t('Configuration')}>
        <KeyValueRow
          label={t('Auto-Merge PRs')}
          value={voyage.autoMergePullRequests != null ? (voyage.autoMergePullRequests ? t('Yes') : t('No')) : '-'}
        />
        <KeyValueRow label={t('Landing Mode')} testID="voyage-landing-mode">
          <AppText>{`${voyage.landingMode || t('Default')} (${landing.short})`}</AppText>
          <AppText variant="caption" muted>{landing.description}</AppText>
        </KeyValueRow>
      </Section>

      {overrides.length > 0 || voyage.captainTarget ? (
        <Section title={t('Captain Assignments')} footer={t('Who this voyage asked to run its work, by employee. Strict assignments wait for their match; the others fall back to the usual routing when it is busy.')}>
          {voyage.captainTarget ? (
            <KeyValueRow label={t('Every mission')} value={describeCaptainTarget(voyage.captainTarget, t, targetNames)} testID="voyage-default-target" />
          ) : null}
          {overrides.map((o, i) => {
            const path = assignmentPath(o);
            return (
              <KeyValueRow
                key={`${o.employeeName}-${i}`}
                label={o.employeeName}
                value={assignmentText(o, t, targetNames)}
                onPress={path && opensHere(path) ? () => router.push(path as Href) : undefined}
                testID={`voyage-assignment-${i}`}
              />
            );
          })}
        </Section>
      ) : null}

      <Section title={t('Timestamps')}>
        <KeyValueRow label={t('Created')} value={`${formatDateTime(voyage.createdUtc)} (${formatRelativeTime(voyage.createdUtc)})`} />
        {voyage.completedUtc ? (
          <KeyValueRow label={t('Completed')} value={`${formatDateTime(voyage.completedUtc)} (${formatRelativeTime(voyage.completedUtc)})`} />
        ) : null}
      </Section>

      {snapshots.length > 0 || selections.length > 0 ? (
        <Section
          title={t('Playbooks')}
          footer={snapshots.length > 0
            ? t('These snapshots show the actual playbook content and delivery mode that were applied to the voyage missions.')
            : t('This voyage has playbook selections recorded, but mission snapshots are not available yet.')}
        >
          {snapshots.length > 0
            ? snapshots.map((s, i) => (
              <ListRow
                key={`${s.fileName}-${i}`}
                title={s.fileName}
                subtitle={`${t(formatDeliveryMode(s.deliveryMode))} - ${s.worktreeRelativePath || s.resolvedPath || '-'}\n${s.description || t('No description')}`}
              />
            ))
            : selections.map((s, i) => (
              <ListRow
                key={`${s.playbookId}-${i}`}
                title={s.playbookId}
                subtitle={`${t(formatDeliveryMode(s.deliveryMode))} - ${t('Playbook details are available after mission snapshots are created.')}`}
              />
            ))}
        </Section>
      ) : null}

      <Section title={totalMissions > missions.length ? `${t('Missions')} (${missions.length}/${totalMissions})` : t('Missions')}>
        {missions.length === 0 ? (
          <View style={styles.pad}><AppText muted>{t('No missions in this voyage.')}</AppText></View>
        ) : missions.map((m) => (
          <ListRow
            key={m.id}
            testID={`voyage-mission-row-${m.id}`}
            title={m.title}
            subtitle={[m.id, m.vesselId ? `${t('Vessel')}: ${lookups.vesselName(m.vesselId)}` : t('No repository'), `${t('Captain')}: ${lookups.captainName(m.captainId)}`, m.branchName ? `${t('Branch')}: ${m.branchName}` : null].filter(Boolean).join('\n')}
            accessory={blockerMap.has(m.id) ? (
              <View style={styles.badges}>
                <EntityStatusBadge status={m.status} />
                <VoyageBlockerBadge blocker={blockerMap.get(m.id)} />
              </View>
            ) : <EntityStatusBadge status={m.status} />}
            accessibilityValue={[t(m.status), blockerMap.has(m.id) ? t(BLOCKER_REASON_LABEL[blockerMap.get(m.id)!.reason] ?? 'Unknown') : null]}
            menu={{ label: t('Actions'), onPress: () => setMissionMenu(m), testID: `voyage-mission-menu-${m.id}` }}
            onPress={() => router.push(`/missions/${m.id}` as Href)}
            onLongPress={() => setMissionMenu(m)}
          />
        ))}
        {totalMissions > missions.length ? (
          <View style={styles.pad}>
            <Button label={t('Load more')} variant="secondary" onPress={() => setPages((n) => n + 1)} testID="voyage-missions-load-more" />
          </View>
        ) : null}
      </Section>

      <ActionSheet
        open={missionMenu !== null}
        title={missionMenu?.title ?? ''}
        closeLabel={t('Close')}
        onClose={() => setMissionMenu(null)}
        testID="voyage-mission-actions"
        actions={missionMenu ? [
          { key: 'diff', label: t('View Diff'), icon: 'git-compare-outline', onPress: () => setOutput({ kind: 'diff', missionId: missionMenu.id, title: missionMenu.title }) },
          { key: 'log', label: t('View Log'), icon: 'document-text-outline', onPress: () => setOutput({ kind: 'log', missionId: missionMenu.id, title: missionMenu.title }) },
          { key: 'detail', label: t('View Detail'), icon: 'open-outline', onPress: () => router.push(`/missions/${missionMenu.id}` as Href) },
        ] : []}
      />
      <MissionOutputSheet request={output} onClose={() => setOutput(null)} />
      <JsonSheet open={jsonOpen} title={t('Voyage: {{title}}', { title })} data={detail ?? voyage} onClose={() => setJsonOpen(false)} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  head: { paddingHorizontal: spacing.lg, gap: spacing.sm, marginBottom: spacing.md },
  pad: { paddingHorizontal: spacing.lg, paddingVertical: spacing.sm },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, paddingHorizontal: spacing.md, marginBottom: spacing.md },
  progress: { paddingHorizontal: spacing.lg, gap: spacing.xs, marginBottom: spacing.lg },
  badges: { alignItems: 'flex-end', gap: spacing.xs },
});
