import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { approveMissionReview, restartMission, retryMissionLanding, transitionMission } from 'armada-ai-client';
import { BLOCKER_ACTION_LABEL, BLOCKER_REASON_LABEL, blockerNeedsPerson, blockerSummary, blockerTagClass, blockerVesselPath, parseBudgetMinutes } from '@dashboard/lib/voyageBlockers';
import type { Captain, VoyageBlocker, VoyageBlockerAction, VoyageBlockerReport } from 'armada-ai-client/types/models';
import { AppText, Banner, Button, Section, SelectField, StatusBadge, TextField } from '../../../components/ui';
import type { StatusTone } from '../../../components/ui/StatusBadge';
import { useLocale } from '../../../i18n/LocaleContext';
import { spacing } from '../../../theme/typography';

/** The badge tone of a blocker reason, matching the dashboard's tag colors. */
export function blockerTone(blocker: VoyageBlocker): StatusTone {
  const tag = blockerTagClass(blocker.reason);
  if (tag === 'tag failed') return 'failed';
  if (tag === 'tag review') return 'warning';
  if (tag === 'tag working') return 'running';
  return 'pending';
}

/** The blocker chip on a mission row (the dashboard's VoyageBlockerChip): why this stage holds the voyage. */
export function VoyageBlockerBadge({ blocker }: { blocker: VoyageBlocker | undefined }) {
  const { t } = useLocale();
  if (!blocker) return null;
  return (
    <View testID={`voyage-blocker-badge-${blocker.missionId ?? 'voyage'}`}>
      <StatusBadge label={t(BLOCKER_REASON_LABEL[blocker.reason] ?? 'Unknown')} tone={blockerTone(blocker)} />
    </View>
  );
}

interface VoyageBlockerSectionProps {
  report: VoyageBlockerReport | null;
  captains: Captain[];
  /** Called after an action succeeded, to reload the voyage. */
  onChanged: () => void;
  /** Shows an action's failure. */
  onError: (message: string) => void;
  /** Opens an app path, such as the vessel whose parallel voyages hold the stage. */
  onOpen?: (path: string) => void;
}

/**
 * Why the voyage is not finished (the dashboard's VoyageBlockerBanner, R17-6.4): the main blocker in one sentence,
 * the others on request, and the suggested actions as buttons (retry landing, release hold, extend budget, choose
 * captain, restart, the vessel's parallel voyages). Nothing renders for a finished voyage or when the report could not be read.
 */
export function VoyageBlockerSection({ report, captains, onChanged, onError, onOpen }: VoyageBlockerSectionProps) {
  const { t, formatRelativeTime } = useLocale();
  const [expanded, setExpanded] = useState(false);
  const [busy, setBusy] = useState(false);
  const [budgetFor, setBudgetFor] = useState<string | null>(null);
  const [budgetText, setBudgetText] = useState('');
  const [captainFor, setCaptainFor] = useState<string | null>(null);
  const [captainId, setCaptainId] = useState('');

  if (!report || report.finished) return null;
  const main = report.blockers[0];
  const footer = t('Computed from the voyage\'s stages now: the stage holding the voyage longest comes first.');
  if (!main) {
    return (
      <Section title={t('Why this voyage is not finished')} footer={footer}>
        <View style={styles.pad} testID="voyage-blocker-section">
          <AppText>{t('Nothing blocks this voyage: {{count}} stages running.', { count: report.runningMissions })}</AppText>
        </View>
      </Section>
    );
  }

  async function run(blocker: VoyageBlocker, action: VoyageBlockerAction, options?: { stageBudgetMinutes?: number; requestedCaptainId?: string }) {
    if (!blocker.missionId) return;
    setBusy(true);
    try {
      if (action.kind === 'RetryLanding') await retryMissionLanding(blocker.missionId);
      else if (action.kind === 'ReleaseHold') await approveMissionReview(blocker.missionId);
      else if (action.kind === 'RestartStage' && action.method === 'PUT') await transitionMission(blocker.missionId, { status: 'Pending' });
      else await restartMission(blocker.missionId, options);
      setBudgetFor(null);
      setCaptainFor(null);
      onChanged();
    } catch (e: unknown) {
      onError(t('{{action}} failed: {{message}}', { action: t(BLOCKER_ACTION_LABEL[action.kind]), message: e instanceof Error ? e.message : String(e) }));
    } finally {
      setBusy(false);
    }
  }

  function renderActions(blocker: VoyageBlocker) {
    if (blocker.actions.length === 0 || !blocker.missionId) return null;
    const key = blocker.missionId;
    return (
      <View style={styles.actions}>
        {blocker.actions.map((action) => {
          const label = t(BLOCKER_ACTION_LABEL[action.kind]);
          const testID = `voyage-blocker-action-${key}-${action.kind}`;
          if (action.kind === 'ExtendBudget' && budgetFor === key) {
            const minutes = parseBudgetMinutes(budgetText);
            return (
              <View key={action.kind} style={styles.form}>
                <TextField
                  label={t('Stage budget (minutes)')}
                  value={budgetText}
                  onChangeText={setBudgetText}
                  placeholder={t('minutes')}
                  keyboardType="number-pad"
                  testID={`${testID}-minutes`}
                />
                <View style={styles.row}>
                  <Button label={t('Extend and restart')} disabled={busy || minutes == null} busy={busy}
                    onPress={() => void run(blocker, action, { stageBudgetMinutes: minutes ?? undefined })} testID={`${testID}-submit`} />
                  <Button label={t('Cancel')} variant="ghost" onPress={() => setBudgetFor(null)} testID={`${testID}-cancel`} />
                </View>
              </View>
            );
          }
          if (action.kind === 'ChooseCaptain' && captainFor === key) {
            return (
              <View key={action.kind} style={styles.form}>
                <SelectField
                  label={t('Captain')}
                  value={captainId}
                  options={captains.map((c) => ({ value: c.id, label: c.name }))}
                  onChange={setCaptainId}
                  placeholder={t('Choose a captain')}
                  closeLabel={t('Close')}
                  searchLabel={t('Search')}
                  testID={`${testID}-captain`}
                />
                <View style={styles.row}>
                  <Button label={t('Run on this captain')} disabled={busy || !captainId} busy={busy}
                    onPress={() => void run(blocker, action, { requestedCaptainId: captainId })} testID={`${testID}-submit`} />
                  <Button label={t('Cancel')} variant="ghost" onPress={() => setCaptainFor(null)} testID={`${testID}-cancel`} />
                </View>
              </View>
            );
          }
          const vesselPath = blockerVesselPath(action, false);
          if (vesselPath) {
            return onOpen ? <Button key={action.kind} label={label} variant="secondary" onPress={() => onOpen(vesselPath)} testID={testID} /> : null;
          }
          const onPress = action.kind === 'ExtendBudget' ? () => { setBudgetFor(key); setBudgetText(''); }
            : action.kind === 'ChooseCaptain' ? () => { setCaptainFor(key); setCaptainId(''); }
              : () => void run(blocker, action);
          return (
            <Button key={action.kind} label={label} variant="secondary" disabled={busy}
              onPress={onPress} testID={testID} />
          );
        })}
      </View>
    );
  }

  function renderBlocker(blocker: VoyageBlocker, index: number) {
    const reason = t(BLOCKER_REASON_LABEL[blocker.reason] ?? 'Unknown');
    const when = [
      t('since {{time}}', { time: formatRelativeTime(blocker.sinceUtc) }),
      blocker.estimatedClearUtc ? t('expected to clear {{time}}', { time: formatRelativeTime(blocker.estimatedClearUtc) }) : null,
    ].filter(Boolean).join(' · ');
    return (
      <View key={(blocker.missionId ?? 'voyage') + index} style={styles.blocker} testID="voyage-blocker">
        <Banner
          tone={blockerNeedsPerson(blocker.reason) ? 'warning' : 'info'}
          title={blocker.missionTitle ? `${reason} · ${blocker.missionTitle}` : reason}
          message={blockerSummary(t, blocker)}
        />
        <AppText variant="caption" muted style={styles.when}>{when}</AppText>
        {renderActions(blocker)}
      </View>
    );
  }

  const rest = report.blockers.slice(1);
  return (
    <Section title={t('Why this voyage is not finished')} footer={footer}>
      <View testID="voyage-blocker-section">
        {renderBlocker(main, 0)}
        {rest.length > 0 ? (
          <View style={styles.pad}>
            <Button
              variant="ghost"
              label={expanded ? t('Hide other blockers') : t('{{count}} more blockers', { count: report.blockerCount - 1 })}
              onPress={() => setExpanded((e) => !e)}
              testID="voyage-blocker-more"
            />
          </View>
        ) : null}
        {expanded ? rest.map((b, i) => renderBlocker(b, i + 1)) : null}
      </View>
    </Section>
  );
}

const styles = StyleSheet.create({
  pad: { paddingHorizontal: spacing.lg, paddingVertical: spacing.sm },
  blocker: { paddingVertical: spacing.sm, gap: spacing.xs },
  when: { paddingHorizontal: spacing.lg },
  actions: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm, paddingHorizontal: spacing.lg },
  form: { flexBasis: '100%', gap: spacing.sm },
  row: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.sm },
});
