import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { listPipelines, listVessels } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, Pipeline, Vessel } from 'armada-ai-client/types/models';
import { buildDispatchArguments, validateDispatch, type DispatchDraft } from '@dashboard/lib/askQuickActions';
import { isRemote } from '@dashboard/lib/remoteAgents';
import { readWorkChoice, WORK_CHOICE_HINT, workChoiceGroups, workChoiceValue, type WorkChoice } from '@dashboard/lib/workChoice';
import { buildCaptainTarget, emptyTargetDraft, targetDraftError, type CaptainTargetDraft } from '@dashboard/lib/captainTarget';
import { CaptainTargetPicker } from '../app/CaptainTargetPicker';
import { loadEmployees } from '../../resource/employees';
import { usePickerData } from '../../data/usePickerData';
import { PickerLoadError } from '../../components/app/PickerLoadError';
import { useLocale } from '../../i18n/LocaleContext';
import { spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { IconButton } from '../ui/IconButton';
import { SelectField } from '../ui/SelectSheet';
import { TextField } from '../ui/TextField';

const MAX_MISSIONS = 25;

export interface QuickActionFormProps {
  busy: boolean;
  onSubmit: (args: Record<string, unknown>) => void;
  onCancel: () => void;
}

/**
 * The `/dispatch` form (the dashboard's AskDispatchForm): a vessel, one or more missions (title and optional
 * description), an optional voyage title, who does the work (an employee, a duty or a pipeline), and which captain runs it (1.6.0 captain target with its live
 * preview, sent as the tool's voyage-wide `captainTarget`). Submitting runs the MCP `dispatch` tool through the
 * thread's actions endpoint; the arguments and validation are the shared lib/askQuickActions and lib/captainTarget.
 */
export function DispatchForm({ busy, onSubmit, onCancel }: QuickActionFormProps) {
  const { t } = useLocale();
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [pipelines, setPipelines] = useState<Pipeline[]>([]);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [loading, setLoading] = useState(true);
  const [draft, setDraft] = useState<DispatchDraft>({ vesselId: '', title: '', missions: [{ title: '', description: '' }], pipelineId: '' });
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [target, setTarget] = useState<CaptainTargetDraft>(() => emptyTargetDraft());

  const pickers = usePickerData(() => [
    listAll(listVessels).then((v) => {
      const list = (v?.objects || []).slice().sort((a, b) => a.name.localeCompare(b.name));
      setVessels(list);
      if (list.length === 1) setDraft((d) => ({ ...d, vesselId: list[0].id }));
    }).finally(() => setLoading(false)),
    listAll(listPipelines).then((p) => setPipelines(p?.objects || [])),
    loadEmployees().then((all) => setEmployees(all.filter((employee) => !isRemote(employee)))),
  ], t('Failed to load vessels.'));

  function updateMission(index: number, field: 'title' | 'description', value: string) {
    setDraft((d) => ({ ...d, missions: d.missions.map((m, i) => (i === index ? { ...m, [field]: value } : m)) }));
  }

  function submit() {
    const found = validateDispatch(draft);
    const targetError = targetDraftError(target);
    if (targetError) found.target = targetError;
    setErrors(found);
    if (Object.keys(found).length > 0) return;
    const captainTarget = buildCaptainTarget(target);
    onSubmit({ ...buildDispatchArguments(draft), ...(captainTarget ? { captainTarget } : {}) });
  }

  const choice: WorkChoice = { pipeline: draft.pipelineId, employee: draft.employee ?? '', duty: draft.duty ?? null };
  return (
    <View testID="ask-dispatch-form">
      <PickerLoadError data={pickers} />
      <SelectField
        label={t('Vessel')}
        value={draft.vesselId}
        options={[{ value: '', label: loading ? t('Loading...') : t('Choose a vessel') }, ...vessels.map((v) => ({ value: v.id, label: v.name }))]}
        onChange={(vesselId) => setDraft((d) => ({ ...d, vesselId }))}
        closeLabel={t('Close')}
        disabled={loading || busy}
        error={errors.vessel ? t(errors.vessel) : null}
        testID="dispatch-vessel"
      />
      <SelectField
        label={t('Who does the work (optional)')}
        value={workChoiceValue(choice)}
        options={[{ value: '', label: t('Vessel default') }, ...workChoiceGroups(t, employees, pipelines.map((p) => ({ value: p.id, label: p.name })), choice).flatMap((group) => group.options.map((option) => ({ ...option, description: group.label })))]}
        onChange={(value) => { const { pipeline, employee, duty } = readWorkChoice(value); setDraft((d) => ({ ...d, pipelineId: pipeline, employee, duty })); }}
        hint={t(WORK_CHOICE_HINT)}
        closeLabel={t('Close')}
        disabled={busy}
        testID="dispatch-pipeline"
      />
      <TextField
        label={t('Voyage title (optional)')}
        value={draft.title}
        maxLength={200}
        placeholder={t('Defaults to the first mission title')}
        onChangeText={(title) => setDraft((d) => ({ ...d, title }))}
        editable={!busy}
        testID="dispatch-title"
      />
      <CaptainTargetPicker value={target} onChange={setTarget} vesselId={draft.vesselId || undefined} disabled={busy} showValidation={!!errors.target} testID="dispatch-target" />
      <AppText variant="subheading" muted accessibilityRole="header" style={styles.gap}>{t('Missions')}</AppText>
      {draft.missions.map((mission, index) => (
        <View key={index} style={styles.mission}>
          <View style={styles.missionFields}>
            <TextField
              label={t('Mission {{number}} title', { number: index + 1 })}
              value={mission.title}
              maxLength={200}
              placeholder={t('Mission title')}
              onChangeText={(value) => updateMission(index, 'title', value)}
              editable={!busy}
              testID={`dispatch-mission-${index}-title`}
            />
            <TextField
              label={t('Mission {{number}} description', { number: index + 1 })}
              value={mission.description}
              multiline
              placeholder={t('What should the captain do? (optional)')}
              onChangeText={(value) => updateMission(index, 'description', value)}
              editable={!busy}
              testID={`dispatch-mission-${index}-description`}
            />
          </View>
          {draft.missions.length > 1 ? (
            <IconButton
              icon="close"
              color="textMuted"
              label={t('Remove mission {{number}}', { number: index + 1 })}
              onPress={() => setDraft((d) => ({ ...d, missions: d.missions.filter((_, i) => i !== index) }))}
            />
          ) : null}
        </View>
      ))}
      {errors.missions ? <AppText variant="caption" color="danger" accessibilityRole="alert" style={styles.gap}>{t(errors.missions)}</AppText> : null}
      <Button
        label={`+ ${t('Add mission')}`}
        variant="secondary"
        onPress={() => setDraft((d) => ({ ...d, missions: [...d.missions, { title: '', description: '' }] }))}
        disabled={busy || draft.missions.length >= MAX_MISSIONS}
        testID="dispatch-add-mission"
      />
      <AppText variant="caption" muted style={styles.gap}>{t('Submitting this form is the confirmation; the voyage starts right away.')}</AppText>
      <Button label={busy ? t('Dispatching...') : t('Dispatch')} onPress={submit} disabled={busy || loading} busy={busy} testID="dispatch-submit" />
      <Button label={t('Cancel')} variant="ghost" onPress={onCancel} disabled={busy} />
    </View>
  );
}

const styles = StyleSheet.create({
  gap: { marginBottom: spacing.sm },
  mission: { flexDirection: 'row', alignItems: 'flex-start', gap: spacing.xs },
  missionFields: { flex: 1 },
});
