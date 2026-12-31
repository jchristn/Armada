import { useRouter, type Href } from 'expo-router';
import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { StyleSheet, View } from 'react-native';
import { createVoyage, getVesselReadiness, listCaptains, listPipelines, listVessels } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import {
  ALL_STEPS_EMPLOYEE, buildDispatchVoyageRequest, dispatchPrefillNotice, effectiveStepEmployees, parseDispatchPriority,
  pipelineStepEmployees, seedStepAssignments, type DispatchPrefillState, type StepAssignment,
} from '@dashboard/lib/dispatchRequest';
import { sortByName } from '@dashboard/lib/sortByName';
import { buildCaptainTarget, emptyTargetDraft, targetDraftError, type CaptainTargetDraft } from '@dashboard/lib/captainTarget';
import type { Captain, Employee, Pipeline, SelectedPlaybook, Vessel, VesselReadinessResult } from 'armada-ai-client/types/models';
import { AppText, Banner, Button, Screen, Section, SelectField, TextField } from '../../components/ui';
import { errorMessage } from '../../data/errors';
import { usePickerData } from '../../data/usePickerData';
import { PickerLoadError } from '../../components/app/PickerLoadError';
import { useLocale } from '../../i18n/LocaleContext';
import { EMPLOYEES_PATH } from '../../navigation/hubLinks';
import { loadEmployees } from '../../resource/employees';
import { useNotifications } from '../../notifications/NotificationContext';
import { spacing } from '../../theme/typography';
import { DEFAULT_RUN_APPROVALS, RunApprovalFields, validRunApprovalOptions } from '../../components/app/RunApprovalFields';
import { SwitchField } from '../../components/ui/SwitchField';
import { CaptainPickerField, FallbackTierField } from './w24/CaptainFields';
import { PlaybookPicker } from '../../components/app/PlaybookPicker';
import { CaptainTargetPicker } from '../../components/app/CaptainTargetPicker';
import { ReadinessCard } from './w24/ReadinessCard';
import { DispatchWarningsSheet, OverlapPreviewPanel, useOverlapPreview } from '../blackbox/DispatchWarnings';
import { dispatchWarningsOf, warningCount, type DispatchWarnings } from '../blackbox/insightModel';

/** How long the success message shows before opening the new voyage (the dashboard waits 1.5 s). */
export const DISPATCH_NAVIGATE_DELAY_MS = 1500;

/**
 * The Dispatch tab (the dashboard's Dispatch page): vessel with its readiness, pipeline, priority, optional voyage
 * title, the description, playbooks, who runs it (1.6.0 captain target with its live preview: this captain, any captain
 * on a login, any captain of a runtime, or lowest usage of a runtime), and a captain per pipeline step (or one for every step). Dispatching creates a
 * voyage and opens it. `prefill` is the draft a link carried (from a vessel, workspace, incident,
 * or backlog item). The form is its own scrolling screen (`header` scrolls above it, for the hub's tab bar) with the
 * Dispatch button and its result in a footer that stays reachable.
 */
export function DispatchForm({ prefill, header, testID = 'dispatch-screen', schedule = (fn, ms) => setTimeout(fn, ms) }: {
  prefill: DispatchPrefillState | null;
  /** Scrolls with the form, above it (the Dispatch hub's tab bar). */
  header?: ReactNode;
  /** The screen's test id. */
  testID?: string;
  /** Injectable for tests (the delay before opening the created voyage). */
  schedule?: (fn: () => void, ms: number) => unknown;
}) {
  const { t } = useLocale();
  const router = useRouter();
  const { pushToast } = useNotifications();
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [pipelines, setPipelines] = useState<Pipeline[]>([]);
  const [captains, setCaptains] = useState<Captain[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [vesselId, setVesselId] = useState(prefill?.vesselId ?? '');
  const [selectedPipeline, setSelectedPipeline] = useState(prefill?.pipelineName ?? '');
  const [priority, setPriority] = useState(100);
  const [priorityText, setPriorityText] = useState('100');
  const [voyageTitle, setVoyageTitle] = useState(prefill?.voyageTitle ?? '');
  const [prompt, setPrompt] = useState(prefill?.prompt ?? '');
  const [objectiveId] = useState(prefill?.objectiveId ?? '');
  const [selectedPlaybooks, setSelectedPlaybooks] = useState<SelectedPlaybook[]>(prefill?.selectedPlaybooks ?? []);
  const [assignments, setAssignments] = useState<Record<string, StepAssignment>>({});
  const [targetDraft, setTargetDraft] = useState<CaptainTargetDraft>(() => emptyTargetDraft());
  const [targetTried, setTargetTried] = useState(false);
  const [readiness, setReadiness] = useState<VesselReadinessResult | null>(null);
  const [readinessFor, setReadinessFor] = useState('');
  const [approvalOptions, setApprovalOptions] = useState({ ...DEFAULT_RUN_APPROVALS });
  const [dispatching, setDispatching] = useState(false);
  const [result, setResult] = useState<{ ok: boolean; message: string } | null>(null);
  // Warnings the dispatch returned: shown in a sheet before the new voyage opens.
  const [created, setCreated] = useState<{ voyageId: string; warnings: DispatchWarnings } | null>(null);
  const overlapPreview = useOverlapPreview(vesselId, prompt.trim().substring(0, 80), prompt, { pipeline: selectedPipeline || null });
  const mounted = useRef(true);
  useEffect(() => () => { mounted.current = false; }, []);

  const pickers = usePickerData(() => [
    listAll(listVessels).then((r) => setVessels(sortByName(r?.objects))),
    listAll(listPipelines).then((r) => setPipelines(r?.objects ?? [])),
    listAll(listCaptains).then((r) => setCaptains(r?.objects ?? [])),
    loadEmployees().then(setEmployees),
  ], t('Request failed.'));

  useEffect(() => {
    if (!vesselId) return undefined;
    let cancelled = false;
    getVesselReadiness(vesselId)
      .then((value) => { if (!cancelled) { setReadiness(value); setReadinessFor(vesselId); } })
      .catch(() => { if (!cancelled) { setReadiness(null); setReadinessFor(vesselId); } });
    return () => { cancelled = true; };
  }, [vesselId]);

  const pipeline = pipelines.find((p) => p.name === selectedPipeline) ?? null;
  const stepEmployees = useMemo(() => pipelineStepEmployees(pipeline), [pipeline]);
  const steps = useMemo(() => effectiveStepEmployees(stepEmployees), [stepEmployees]);
  // Each step's choice, seeded from the employee's default captain the first time the step appears.
  const effectiveAssignments = useMemo(() => seedStepAssignments(assignments, steps, employees), [assignments, steps, employees]);
  const notice = dispatchPrefillNotice(prefill);

  const dispatch = async () => {
    if (!prompt.trim() || !validRunApprovalOptions(approvalOptions)) return;
    if (!vesselId) {
      setResult({ ok: false, message: t('Please select a vessel.') });
      return;
    }
    const targetError = targetDraftError(targetDraft);
    if (targetError) {
      setTargetTried(true);
      setResult({ ok: false, message: t(targetError) });
      return;
    }
    const multiStage = pipeline != null && pipeline.stages.length > 1;
    setDispatching(true);
    setResult(null);
    try {
      const request = buildDispatchVoyageRequest({
        vesselId, prompt, priority, voyageTitle, objectiveId, pipeline: selectedPipeline, selectedPlaybooks,
        stepAssignments: effectiveAssignments, multiTaskTitle: t('Multi-task voyage'),
        captainTarget: buildCaptainTarget(targetDraft),
      });
      const voyage = await createVoyage({ ...request, approvalOptions });
      const missionCount = multiStage
        ? t('{{count}} pipeline stages', { count: pipeline!.stages.length })
        : t('{{count}} mission(s)', { count: request.missions.length });
      const message = t('Dispatched voyage with {{missionCount}}', { missionCount });
      setResult({ ok: true, message });
      pushToast('success', message, `/voyages/${voyage.id}`);
      setVoyageTitle('');
      setPrompt('');
      const warnings = dispatchWarningsOf(voyage);
      if (warningCount(warnings) > 0) setCreated({ voyageId: voyage.id, warnings });
      else schedule(() => { if (mounted.current) router.push(`/voyages/${voyage.id}` as Href); }, DISPATCH_NAVIGATE_DELAY_MS);
    } catch (e) {
      setResult({ ok: false, message: t('Failed: {{message}}', { message: errorMessage(e, t('Unknown error')) }) });
    } finally {
      if (mounted.current) setDispatching(false);
    }
  };

  const footer = (
    <View style={styles.footer}>
      {result ? (
        <AppText color={result.ok ? 'success' : 'danger'} accessibilityRole="alert" accessibilityLiveRegion="polite" testID="dispatch-result">{result.message}</AppText>
      ) : null}
      <Button
        label={dispatching ? t('Dispatching...') : t('Dispatch')}
        icon="paper-plane-outline"
        busy={dispatching}
        disabled={!vesselId || !prompt.trim() || !validRunApprovalOptions(approvalOptions)}
        onPress={() => void dispatch()}
        testID="dispatch-submit"
      />
    </View>
  );

  return (
    <Screen testID={testID} footer={footer}>
      {header}
      <View style={styles.wrap} testID="dispatch-form">
        <PickerLoadError data={pickers} />
        <View style={styles.pad} testID="dispatch-approvals"><RunApprovalFields value={approvalOptions} onChange={setApprovalOptions} disabled={dispatching} /></View>
        <AppText muted style={styles.intro}>{t('Describe the work you want Armada to dispatch through the selected vessel and pipeline.')}</AppText>
        {notice ? (
          <View>
            <Banner tone="info" title={t(notice)} testID="dispatch-prefill-notice" />
            {objectiveId ? (
              <View style={styles.pad}>
                <Button label={t('Open Backlog Item')} variant="ghost" icon="open-outline" onPress={() => router.push(`/backlog/${objectiveId}` as Href)} testID="dispatch-open-objective" />
              </View>
            ) : null}
          </View>
        ) : null}
        {vesselId ? (
          <ReadinessCard title={t('Vessel Readiness')} readiness={readinessFor === vesselId ? readiness : null} loading={readinessFor !== vesselId}
            emptyMessage={t('Select a vessel to inspect readiness.')} />
        ) : null}
        <View style={styles.pad}>
          <SelectField
            label={t('Vessel')}
            value={vesselId}
            onChange={setVesselId}
            placeholder={t('Select a vessel...')}
            closeLabel={t('Close')}
            searchLabel={t('Search vessels')}
            options={vessels.map((v) => ({ value: v.id, label: v.name }))}
            disabled={dispatching}
            testID="dispatch-vessel"
          />
          <SelectField
            label={t('Pipeline')}
            value={selectedPipeline}
            onChange={setSelectedPipeline}
            allowEmpty
            placeholder={t('Inherit (vessel, then fleet, then WorkerOnly)')}
            closeLabel={t('Close')}
            options={pipelines.map((p) => ({ value: p.name, label: `${p.name} (${p.stages.map((s) => s.employeeName).join(' -> ')})` }))}
            disabled={dispatching}
            testID="dispatch-pipeline"
          />
          <Button label={t('Manage pipelines')} variant="ghost" icon="git-branch-outline" onPress={() => router.push('/configuration?tab=pipelines' as Href)} testID="dispatch-manage-pipelines" />
          <TextField
            label={t('Priority')}
            hint={t('Higher priority missions are assigned first (default 100)')}
            value={priorityText}
            keyboardType="number-pad"
            onChangeText={(text) => { setPriorityText(text); setPriority(parseDispatchPriority(text)); }}
            onBlur={() => setPriorityText(String(priority))}
            testID="dispatch-priority"
          />
          <TextField label={t('Voyage Title')} value={voyageTitle} onChangeText={setVoyageTitle} placeholder={t('Optional override for the voyage title')} testID="dispatch-voyage-title" />
          <TextField
            label={t('Description')}
            value={prompt}
            onChangeText={setPrompt}
            multiline
            numberOfLines={8}
            textAlignVertical="top"
            placeholder={t('Describe what you need done.\n\nArmada will dispatch this request as a voyage on the selected vessel.')}
            testID="dispatch-prompt"
          />
          <OverlapPreviewPanel state={overlapPreview} testID="dispatch-overlap-preview" />
          <PlaybookPicker value={selectedPlaybooks} onChange={setSelectedPlaybooks} disabled={dispatching} testID="dispatch-playbooks" />
          <Button label={t('Manage playbooks')} variant="ghost" icon="book-outline" onPress={() => router.push('/configuration?tab=playbooks' as Href)} testID="dispatch-manage-playbooks" />
        </View>
        <Section
          title={t('Who runs it')}
          footer={targetDraft.mode !== 'auto' ? t('This choice runs the first step. Later steps use their captain below, their stage target or the usual routing.') : undefined}
        >
          <View style={styles.step}>
            <CaptainTargetPicker
              value={targetDraft}
              onChange={setTargetDraft}
              captains={captains}
              employee={stepEmployees[0]}
              vesselId={vesselId || undefined}
              disabled={dispatching}
              showValidation={targetTried}
              testID="dispatch-target"
            />
            <Button label={t('Manage logins')} variant="ghost" icon="key-outline" onPress={() => router.push('/captains?tab=logins' as Href)} testID="dispatch-manage-logins" />
          </View>
        </Section>
        <Section
          title={t('Captain Assignments')}
          footer={stepEmployees.length > 0
            ? t('Pick a preferred captain per pipeline step. When it is busy, Armada falls back to an idle captain at or above the fallback tier. Defaults come from each employee.')
            : t('No specific pipeline selected. This captain applies to every step of the mission; leave blank to let Armada auto-assign an idle captain.')}
        >
          {steps.map((employee) => {
            const assignment = effectiveAssignments[employee] ?? { captainId: null, fallbackTier: null };
            const stepLabel = employee === ALL_STEPS_EMPLOYEE ? t('All steps') : employee;
            const key = employee === ALL_STEPS_EMPLOYEE ? 'all' : employee;
            return (
              <View key={employee} style={styles.step} testID={`dispatch-step-${key}`}>
                <AppText variant="label">{stepLabel}</AppText>
                <CaptainPickerField
                  label={t('Preferred Captain')}
                  captains={captains}
                  value={assignment.captainId}
                  onChange={(captainId) => setAssignments(() => ({ ...effectiveAssignments, [employee]: { ...assignment, captainId, strictCaptain: captainId ? assignment.strictCaptain : false } }))}
                  disabled={dispatching}
                  testID={`dispatch-captain-${key}`}
                />
                {assignment.captainId ? <SwitchField label={t('Wait for selected captain')} value={!!assignment.strictCaptain} disabled={dispatching}
                  hint={t('Wait when busy; do not substitute another captain or automatically tier up.')}
                  onChange={(strictCaptain) => setAssignments(() => ({ ...effectiveAssignments, [employee]: { ...assignment, strictCaptain } }))}
                  testID={`dispatch-strict-${key}`} /> : null}
                <FallbackTierField
                  label={t('Fallback Tier')}
                  value={assignment.fallbackTier}
                  onChange={(fallbackTier) => setAssignments(() => ({ ...effectiveAssignments, [employee]: { ...assignment, fallbackTier } }))}
                  disabled={dispatching || !!assignment.strictCaptain}
                  testID={`dispatch-tier-${key}`}
                />
              </View>
            );
          })}
          <View style={styles.pad}>
            <Button label={t('Manage employee defaults')} variant="ghost" icon="people-outline" onPress={() => router.push(EMPLOYEES_PATH as Href)} testID="dispatch-manage-employees" />
          </View>
        </Section>
      </View>
      <DispatchWarningsSheet
        warnings={created?.warnings ?? null}
        continueLabel={t('Open Voyage')}
        onContinue={() => { const id = created?.voyageId; setCreated(null); if (id) router.push(`/voyages/${id}` as Href); }}
        onClose={() => setCreated(null)}
        testID="dispatch-warnings-sheet"
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  wrap: { paddingVertical: spacing.md },
  intro: { marginHorizontal: spacing.lg, marginBottom: spacing.lg },
  pad: { paddingHorizontal: spacing.lg },
  step: { paddingHorizontal: spacing.lg, paddingTop: spacing.md },
  footer: { gap: spacing.xs },
});
