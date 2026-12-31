import { createVoyage, getSettings, listPipelines, listVessels } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import { sortByName } from '@dashboard/lib/sortByName';
import { findLandingMode, getVoyageLandingModes } from '@dashboard/lib/vesselForm';
import {
  buildVoyageCreateRequest,
  emptyVoyageForm,
  newVoyageMissionRow,
  parseOwnedPaths,
  validateVoyageForm,
  voyageWideAssignments,
  type VoyageFormState,
  type VoyageMissionRow,
} from '@dashboard/lib/voyageForm';
import { emptyTargetDraft, targetDraftError, type CaptainTargetDraft } from '@dashboard/lib/captainTarget';
import type { Employee, Pipeline, Vessel } from 'armada-ai-client/types/models';
import { Stack, useRouter, type Href } from 'expo-router';
import { useEffect, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { AppText, Banner, Button, FormActions, IconButton, Screen, Section, TextField } from '../../components/ui';
import { SelectField } from '../../components/ui/SelectField';
import { usePickerData } from '../../data/usePickerData';
import { PickerLoadError } from '../../components/app/PickerLoadError';
import { useLocale } from '../../i18n/LocaleContext';
import { loadEmployees } from '../../resource/employees';
import { useNotifications } from '../../notifications/NotificationContext';
import { spacing } from '../../theme/typography';
import { PlaybookPicker } from '../../components/app/PlaybookPicker';
import { CaptainTargetPicker } from '../../components/app/CaptainTargetPicker';
import { effectiveDefaultLandingMode, globalLandingModeFrom } from './voyage/landingDefault';
import { DispatchWarningsSheet, OverlapPreviewPanel, useOverlapPreview } from '../blackbox/DispatchWarnings';
import { dispatchWarningsOf, warningCount, type DispatchWarnings } from '../blackbox/insightModel';

/** The live overlap and brief check of one mission row. */
function MissionRowPreview({ vesselId, mission, pipeline, testID }: { vesselId: string; mission: VoyageMissionRow; pipeline: string; testID: string }) {
  const state = useOverlapPreview(vesselId, mission.title, mission.description, {
    mode: mission.mode || null, ownedPaths: parseOwnedPaths(mission.ownedPaths), employee: mission.employee || null, duty: mission.employee ? mission.duty : null, pipeline: pipeline || null,
  });
  return <OverlapPreviewPanel state={state} testID={testID} />;
}

/**
 * Create Voyage (the dashboard's /voyages/create): title, description, vessel, pipeline, landing mode, playbooks,
 * who runs it (1.6.0: one captain target for every step of every mission, and optionally one per mission for its first
 * step, each with its live preview), and one or more missions. The landing mode defaults to "Default" (inherit) exactly as on the dashboard; the hint
 * names what that resolves to (the vessel's mode, else the server's Default Landing Mode setting).
 */
export function VoyageCreateScreen() {
  const { t } = useLocale();
  const router = useRouter();
  const { pushToast } = useNotifications();
  const landingModes = getVoyageLandingModes(t);
  const [form, setForm] = useState<VoyageFormState>(emptyVoyageForm);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [pipelines, setPipelines] = useState<Pipeline[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [globalLanding, setGlobalLanding] = useState<string | null>(null);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [created, setCreated] = useState<{ voyageId: string; warnings: DispatchWarnings } | null>(null);
  const [voyageTarget, setVoyageTarget] = useState<CaptainTargetDraft>(() => emptyTargetDraft());
  const [targetTried, setTargetTried] = useState(false);

  const pickers = usePickerData(() => [
    listAll(listVessels).then((r) => setVessels(sortByName(r?.objects))),
    listAll(listPipelines).then((r) => setPipelines(r?.objects ?? [])),
    loadEmployees().then(setEmployees),
  ], t('Request failed.'));
  // Only the hint under the landing mode uses this, and not everyone may read the settings.
  useEffect(() => {
    let mounted = true;
    getSettings().then((s) => { if (mounted) setGlobalLanding(globalLandingModeFrom(s)); }).catch(() => undefined);
    return () => { mounted = false; };
  }, []);

  const set = (patch: Partial<VoyageFormState>) => setForm((current) => ({ ...current, ...patch }));
  const updateMission = (index: number, patch: Partial<VoyageMissionRow>) =>
    setForm((current) => ({ ...current, missions: current.missions.map((m, i) => (i === index ? { ...m, ...patch } : m)) }));

  const vessel = vessels.find((v) => v.id === form.vesselId);
  const selectedMode = findLandingMode(landingModes, form.landingMode);
  const resolvedDefault = findLandingMode(landingModes, effectiveDefaultLandingMode(vessel?.landingMode, globalLanding));
  const landingHint = form.landingMode
    ? selectedMode.description
    : `${selectedMode.description} ${t('Currently: {{mode}}', { mode: resolvedDefault.label })}`;

  async function submit() {
    setError('');
    const problem = validateVoyageForm(form) ?? targetDraftError(voyageTarget);
    if (problem) {
      setTargetTried(true);
      setError(t(problem));
      return;
    }
    setSubmitting(true);
    try {
      // The voyage-wide choice runs every step of every mission (the Dispatch page's "all steps" assignment).
      const captainAssignments = voyageWideAssignments(voyageTarget);
      const voyage = await createVoyage({ ...buildVoyageCreateRequest(form), ...(captainAssignments ? { captainAssignments } : {}) });
      pushToast('success', t('Voyage "{{title}}" created.', { title: form.title.trim() }), `/voyages/${voyage.id}`);
      const warnings = dispatchWarningsOf(voyage);
      if (warningCount(warnings) > 0) setCreated({ voyageId: voyage.id, warnings });
      else router.replace(`/voyages/${voyage.id}` as Href);
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : t('Failed to create voyage.'));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <Screen
      testID="voyage-create"
      footer={(
        <FormActions>
          <Button testID="voyage-create-cancel" label={t('Cancel')} variant="ghost" onPress={() => router.back()} />
          <Button testID="voyage-create-submit" label={submitting ? t('Creating...') : t('Create Voyage')} busy={submitting} onPress={() => void submit()} />
        </FormActions>
      )}
    >
      <Stack.Screen options={{ title: t('Create Voyage') }} />
      {error ? <Banner tone="danger" title={error} testID="voyage-create-error" /> : null}
      <PickerLoadError data={pickers} />

      <Section title={t('Voyage Details')}>
        <View style={styles.body}>
          <TextField
            testID="voyage-title"
            label={t('Title')}
            value={form.title}
            onChangeText={(title) => set({ title })}
            placeholder={t('Name for this batch of missions')}
            returnKeyType="next"
          />
          <TextField
            testID="voyage-description"
            label={t('Description')}
            value={form.description}
            onChangeText={(description) => set({ description })}
            placeholder={t('Optional description for the voyage...')}
            multiline
          />
          <SelectField
            testID="voyage-vessel"
            label={t('Vessel')}
            value={form.vesselId}
            onChange={(vesselId) => set({ vesselId })}
            placeholder={t('Select a vessel...')}
            searchLabel={t('Search...')}
            closeLabel={t('Close')}
            options={vessels.map((v) => ({ value: v.id, label: `${v.name} (${v.id})` }))}
          />
          <SelectField
            testID="voyage-pipeline"
            label={t('Pipeline')}
            value={form.pipeline}
            onChange={(pipeline) => set({ pipeline })}
            allowEmpty
            placeholder={t('Inherit (vessel, then fleet, then WorkerOnly)')}
            closeLabel={t('Close')}
            options={pipelines.map((p) => ({ value: p.name, label: `${p.name} (${p.stages.map((s) => s.employeeName).join(' -> ')})` }))}
          />
          <SelectField
            testID="voyage-landing-mode"
            label={t('Landing Mode')}
            value={form.landingMode}
            onChange={(landingMode) => set({ landingMode })}
            placeholder={landingModes[0].label}
            closeLabel={t('Close')}
            options={landingModes.map((m) => ({ value: m.value, label: m.label, description: m.description }))}
            hint={landingHint}
          />
        </View>
      </Section>

      <Section title={t('Who runs it')} footer={t('Who runs every step of every mission in this voyage. It overrides the employees\' captain priorities. Automatic leaves the choice to normal routing by employee and tier.')}>
        <View style={styles.body}>
          <CaptainTargetPicker value={voyageTarget} onChange={setVoyageTarget} vesselId={form.vesselId || undefined} disabled={submitting} showValidation={targetTried} testID="voyage-target" />
        </View>
      </Section>

      <PlaybookPicker value={form.selectedPlaybooks} onChange={(selectedPlaybooks) => set({ selectedPlaybooks })} disabled={submitting} />

      <Section title={`${t('Missions')} (${form.missions.length})`}>
        <View style={styles.body}>
          {form.missions.map((m, i) => (
            <View key={i} style={styles.mission} testID={`voyage-mission-${i}`}>
              <View style={styles.missionHead}>
                <AppText variant="label" style={styles.flex}>{t('Mission {{index}}', { index: i + 1 })}</AppText>
                {form.missions.length > 1 ? (
                  <IconButton
                    icon="trash-outline"
                    color="danger"
                    label={t('Remove')}
                    onPress={() => set({ missions: form.missions.filter((_, j) => j !== i) })}
                    testID={`voyage-mission-remove-${i}`}
                  />
                ) : null}
              </View>
              <TextField
                testID={`voyage-mission-title-${i}`}
                label={t('Title')}
                value={m.title}
                onChangeText={(title) => updateMission(i, { title })}
                placeholder={t('What needs to be done?')}
              />
              <TextField
                testID={`voyage-mission-priority-${i}`}
                label={t('Priority')}
                value={String(m.priority)}
                keyboardType="number-pad"
                onChangeText={(text) => updateMission(i, { priority: Number(text.replace(/[^0-9]/g, '')) })}
              />
              <TextField
                testID={`voyage-mission-description-${i}`}
                label={t('Description')}
                value={m.description}
                onChangeText={(description) => updateMission(i, { description })}
                placeholder={t('Detailed instructions for the AI captain...')}
                multiline
              />
              <SelectField
                testID={`voyage-mission-employee-${i}`}
                label={t('Employee')}
                value={m.employee ?? ''}
                onChange={(employee) => updateMission(i, { employee })}
                allowEmpty
                placeholder={t('From the pipeline')}
                closeLabel={t('Close')}
                options={[...new Set(employees.map((p) => p.name))].map((name) => ({ value: name, label: name }))}
                hint={t('When every mission names an employee and no pipeline is chosen, each runs as one step with its employee. A multi-step pipeline picks its own employees.')}
              />
              <SelectField
                testID={`voyage-mission-mode-${i}`}
                label={t('Mode')}
                value={m.mode ?? ''}
                onChange={(mode) => updateMission(i, { mode: mode as VoyageMissionRow['mode'] })}
                allowEmpty
                placeholder={t('Implementation (changes code)')}
                closeLabel={t('Close')}
                options={[
                  { value: 'Audit', label: t('Audit (read-only report)') },
                  { value: 'Research', label: t('Research (read-only report)') },
                ]}
              />
              {m.targetDraft ? (
                <View style={styles.missionTarget}>
                  <CaptainTargetPicker
                    label={t('Who runs this mission')}
                    value={m.targetDraft}
                    onChange={(targetDraft) => updateMission(i, { targetDraft })}
                    employee={m.employee || undefined}
                    vesselId={form.vesselId || undefined}
                    disabled={submitting}
                    showValidation={targetTried}
                    testID={`voyage-mission-target-${i}`}
                  />
                  <Button label={t('Use the voyage choice')} variant="ghost" onPress={() => updateMission(i, { targetDraft: undefined })} testID={`voyage-mission-target-clear-${i}`} />
                </View>
              ) : (
                <Button label={t('Choose who runs this mission')} variant="ghost" icon="person-outline" onPress={() => updateMission(i, { targetDraft: emptyTargetDraft('captain') })} testID={`voyage-mission-target-add-${i}`} />
              )}
              <MissionRowPreview vesselId={form.vesselId} mission={m} pipeline={form.pipeline} testID={`voyage-mission-preview-${i}`} />
            </View>
          ))}
          {form.missions.length === 0 ? (
            <AppText muted style={styles.center}>{t('No missions added. Click "+ Add Mission" to add one.')}</AppText>
          ) : null}
          <Button
            testID="voyage-add-mission"
            label={`+ ${t('Add Mission')}`}
            variant="secondary"
            onPress={() => set({ missions: [...form.missions, newVoyageMissionRow()] })}
          />
        </View>
      </Section>
      <DispatchWarningsSheet
        warnings={created?.warnings ?? null}
        continueLabel={t('Open Voyage')}
        onContinue={() => { const id = created?.voyageId; setCreated(null); if (id) router.replace(`/voyages/${id}` as Href); }}
        onClose={() => { const id = created?.voyageId; setCreated(null); if (id) router.replace(`/voyages/${id}` as Href); }}
        testID="voyage-create-warnings"
      />
    </Screen>
  );
}

const styles = StyleSheet.create({
  body: { padding: spacing.md },
  mission: { gap: spacing.xs, marginBottom: spacing.md, paddingBottom: spacing.sm },
  missionHead: { flexDirection: 'row', alignItems: 'center' },
  missionTarget: { gap: spacing.xs },
  flex: { flex: 1 },
  center: { textAlign: 'center', padding: spacing.lg },
});
