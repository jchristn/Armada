import { useEffect, useState } from 'react';
import { StyleSheet } from 'react-native';
import { createCaptain, enumerateModelEndpoints, setCaptainCliPermissionPolicy, updateCaptain } from '@armada/client';
import { listAll } from '@armada/client/paging';
import { supportsAutoApproveSwitch } from '@dashboard/lib/captainApproval';
import {
  buildCaptainCreatePayload,
  buildCaptainPayload,
  CAPTAIN_RUNTIMES,
  CAPTAIN_TIERS,
  captainFormError,
  captainFormErrorMessage,
  captainFormFromCaptain,
  captainModelPlaceholder,
  captainModelTooltip,
  cliPolicyChanged,
  emptyCaptainForm,
  REASONING_EFFORTS,
  type CaptainFormState,
} from '@dashboard/lib/captainForm';
import type { Captain, Duty, ModelEndpoint } from '@armada/client/types/models';
import { useRuntimeLoginOptions } from '@dashboard/lib/useRuntimeLoginOptions';
import { SwitchField } from '../../build/fields';
import { errorMessage } from '../../build/useLiveResource';
import { useAuth } from '../../auth/AuthContext';
import { DutySwitches } from '../../components/app/DutySwitches';
import { CliPermissionPolicyField } from '../../components/cliPermissions/CliPermissionPolicyField';
import { AppText, BottomSheet, Button, FormActions, TextField } from '../../components/ui';
import { Banner } from '../../components/ui/Banner';
import { SelectField, type SelectOption } from '../../components/ui/SelectSheet';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { UsageCaptureFields } from '../usage/UsageCaptureFields';
import { buildUsageCapturePayload, usageCaptureFormFromCaptain, usageCaptureFormError, USAGE_CAPTURE_FORM_ERROR_TEXT } from '@dashboard/lib/usageCaptureForm';
import { MuxFields } from './MuxFields';
import { CaptainLoginField } from './logins/CaptainLoginField';
import { DUTY_EXPLANATION } from '../../lib/duties';
import { loginErrorText } from './logins/loginsModel';
import type { CaptainWithLaunchHost } from './logins/loginsMobile';
import { spacing } from '../../theme/typography';

export interface CaptainFormSheetProps {
  open: boolean;
  /** The captain to edit, or null to create one. */
  captain: Captain | null;
  onClose: () => void;
  /** After a successful save (the created or updated captain when the server returned it). */
  onSaved: (captain: Captain | null) => void;
}

/**
 * Create or edit a captain (the dashboard's captain modals): name, runtime, model, inference endpoint for API-endpoint
 * captains, the runtime login it runs as (1.6.0; Host default login when none), reasoning effort, capability tier, auto-approve, CLI tool permission policy (admins; saved through its
 * own endpoint on edit), Mux options, the duties it may take, and system instructions.
 */
export function CaptainFormSheet({ open, captain, onClose, onSaved }: CaptainFormSheetProps) {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const canManageCliPolicy = isAdmin || isTenantAdmin;
  const [usage, setUsage] = useState(() => usageCaptureFormFromCaptain(captain ?? {}));
  const [form, setForm] = useState<CaptainFormState>(emptyCaptainForm());
  const [duties, setDuties] = useState<Duty[]>([]);
  const [endpoints, setEndpoints] = useState<ModelEndpoint[]>([]);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const loginOptions = useRuntimeLoginOptions(open);

  useEffect(() => {
    if (!open) return;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- opening the sheet resets the form to the captain
    setUsage(usageCaptureFormFromCaptain(captain ?? {}));
    setForm(captain ? captainFormFromCaptain(captain, { withEndpoint: true, withLogin: true }) : { ...emptyCaptainForm(), loginId: '' });
    setDuties(captain?.allowedDuties ?? []);
    setError(null);
    // A picker needs every endpoint: read the pages explicitly (bounded by listAll's safety stop).
    listAll(enumerateModelEndpoints)
      .then((result) => setEndpoints((result?.objects ?? []).filter((e) => e.kind === 'Inference')))
      .catch(() => setEndpoints([]));
  }, [open, captain]);

  const patch = (next: Partial<CaptainFormState>) => setForm((current) => ({ ...current, ...next }));

  const runtimeOptions: SelectOption<string>[] = CAPTAIN_RUNTIMES.map((r) => ({ value: r.value, label: r.label }));
  if (form.runtime && !runtimeOptions.some((o) => o.value === form.runtime)) runtimeOptions.push({ value: form.runtime, label: form.runtime });
  const effortOptions: SelectOption<string>[] = [{ value: '', label: t('Runtime default') }, ...REASONING_EFFORTS.map((e) => ({ value: e, label: t(e) }))];
  const tierOptions: SelectOption<string>[] = [{ value: '', label: t('Auto (classify from model)') }, ...CAPTAIN_TIERS.map((e) => ({ value: e, label: t(e) }))];
  const endpointOptions: SelectOption<string>[] = endpoints.map((ep) => ({ value: ep.id, label: ep.name, description: `${ep.provider}${ep.model ? ` / ${ep.model}` : ''}` }));

  async function save() {
    if (saving) return;
    if (!form.name.trim()) { setError(t('Name is required.')); return; }
    if (!form.runtime) { setError(t('Select runtime...')); return; }
    const usageError = usageCaptureFormError(usage);
    if (usageError) { setError(t(USAGE_CAPTURE_FORM_ERROR_TEXT[usageError])); return; }
    const formError = captainFormError(form);
    if (formError) { setError(t(captainFormErrorMessage(formError))); return; }
    setSaving(true);
    setError(null);
    try {
      let saved: Captain | null;
      if (captain) {
        saved = (await updateCaptain(captain.id, { ...buildCaptainPayload(form), allowedDuties: duties, ...buildUsageCapturePayload(usage) })) ?? null;
        if (cliPolicyChanged(captain, form)) await setCaptainCliPermissionPolicy(captain.id, form.cliPermissionPolicy);
        pushToast('success', t('Captain "{{name}}" saved.', { name: form.name }));
      } else {
        saved = (await createCaptain({ ...buildCaptainCreatePayload(form), allowedDuties: duties, ...buildUsageCapturePayload(usage) })) ?? null;
        pushToast('success', t('Captain "{{name}}" created.', { name: form.name }));
      }
      onSaved(saved);
    } catch (e) {
      setError(loginErrorText(e, errorMessage(e) || t('Save failed.'), t));
    } finally {
      setSaving(false);
    }
  }

  return (
    <BottomSheet
      open={open}
      title={captain ? t('Edit Captain') : t('Create Captain')}
      onClose={onClose}
      closeLabel={t('Close')}
      testID="captain-form"
      footer={(
        <FormActions>
          <Button label={t('Cancel')} variant="ghost" onPress={onClose} disabled={saving} testID="captain-form-cancel" />
          <Button label={saving ? t('Saving...') : t('Save')} onPress={() => void save()} busy={saving} testID="captain-form-save" />
        </FormActions>
      )}
    >
      {error ? <Banner tone="danger" title={error} testID="captain-form-error" /> : null}
      <TextField label={t('Name')} value={form.name} onChangeText={(v) => patch({ name: v })} autoCapitalize="none" testID="captain-form-name" />
      <SelectField label={t('Runtime')} value={form.runtime} options={runtimeOptions} onChange={(v) => {
        // A login belongs to one runtime: changing the runtime drops a login of the old one.
        const current = loginOptions.logins.find((l) => l.id === form.loginId);
        patch(current && current.runtime !== v ? { runtime: v, loginId: '' } : { runtime: v });
      }} closeLabel={t('Close')} placeholder={t('Select runtime...')} testID="captain-form-runtime" />
      <CaptainLoginField
        runtime={form.runtime}
        hostId={usage.harborId !== undefined ? usage.harborId : (captain as CaptainWithLaunchHost | null)?.launchHarborId ?? ''}
        value={form.loginId ?? ''}
        onChange={(loginId) => patch({ loginId })}
        logins={loginOptions.logins}
        harbors={loginOptions.harbors}
        loading={loginOptions.loading}
        failed={loginOptions.failed}
        disabled={saving}
      />
      <TextField
        label={t('Model')}
        value={form.model}
        onChangeText={(v) => patch({ model: v })}
        placeholder={t(captainModelPlaceholder(form.runtime))}
        hint={t(captainModelTooltip(form.runtime))}
        autoCapitalize="none"
        autoCorrect={false}
        testID="captain-form-model"
      />
      {form.runtime === 'ApiEndpoint' ? (
        <SelectField
          label={t('Inference Endpoint')}
          value={form.modelEndpointId ?? ''}
          options={endpointOptions}
          onChange={(v) => patch({ modelEndpointId: v })}
          closeLabel={t('Close')}
          placeholder={t('Select an inference endpoint...')}
          hint={endpoints.length === 0 ? t('No inference endpoints configured. Add one under Configuration > Endpoints first.') : null}
          testID="captain-form-modelEndpointId"
        />
      ) : null}
      <SelectField label={t('Reasoning effort')} value={form.reasoningEffort} options={effortOptions} onChange={(v) => patch({ reasoningEffort: v })} closeLabel={t('Close')} testID="captain-form-reasoningEffort" />
      <SelectField
        label={t('Capability tier')}
        value={form.tier}
        options={tierOptions}
        onChange={(v) => patch({ tier: v })}
        closeLabel={t('Close')}
        hint={t('Missions requiring a tier route to captains at or above it. Leave on Auto to classify from the model name.')}
        testID="captain-form-tier"
      />
      <TextField label={t('Maximum concurrent missions')} value={form.maxConcurrency ?? ''} onChangeText={maxConcurrency => patch({ maxConcurrency })} keyboardType="number-pad" placeholder={form.runtime === 'ApiEndpoint' || form.runtime === 'Mux' ? '4' : '1'} hint={t('Most missions this captain can run at once. Blank uses the server default on create. Planning sessions remain exclusive.')} testID="captain-form-concurrency" />
      <SwitchField label={t('Active')} value={form.active ?? true} onChange={(v) => patch({ active: v })} testID="captain-form-active" />
      {supportsAutoApproveSwitch(form.runtime) ? (
        <SwitchField
          label={t('Auto-approve agent tool use (runs the CLI with its permission-bypass flag)')}
          value={form.autoApprove}
          onChange={(v) => patch({ autoApprove: v })}
          testID="captain-form-autoApprove"
        />
      ) : null}
      <CliPermissionPolicyField
        label={t('CLI tool permissions')}
        value={form.cliPermissionPolicy}
        onChange={(v) => patch({ cliPermissionPolicy: v })}
        allowBypass={canManageCliPolicy}
        disabled={!canManageCliPolicy}
        hint={`${t('How this captain handles shell commands, file edits, and fetches that need permission. Inherit: missions follow the auto-approve option when it is set, then the server default; Ask conversations use the server default (Settings > CLI Tool Permissions). A conversation can override it.')}${canManageCliPolicy ? '' : ` ${t('Only admins can change this.')}`}`}
        testID="captain-form-cliPermissionPolicy"
      />
      <MuxFields runtime={form.runtime} form={form} loginId={form.loginId} onChange={patch} />
      <AppText variant="subheading" muted accessibilityRole="header" style={styles.group}>{t('Allowed duties')}</AppText>
      <AppText variant="caption" muted style={styles.hint}>{`${t(DUTY_EXPLANATION)} ${t('With none switched on, this captain may take any duty.')}`}</AppText>
      <DutySwitches value={duties} onChange={setDuties} disabled={saving} testID="captain-form-duty" />
      <TextField
        label={t('System Instructions')}
        value={form.systemInstructions}
        onChangeText={(v) => patch({ systemInstructions: v })}
        placeholder={t('e.g., You are a testing specialist. Always run tests before committing...')}
        multiline
        numberOfLines={4}
        testID="captain-form-systemInstructions"
      />
      <AppText variant="subheading" muted accessibilityRole="header" style={styles.group}>{t('Usage capture')}</AppText>
      <UsageCaptureFields tenantId={captain?.tenantId ?? user?.tenant?.id} value={usage} onChange={(next) => {
        // A login belongs to one host: moving the captain to another host drops a login of the old one.
        const current = loginOptions.logins.find((l) => l.id === form.loginId);
        if (current && next.harborId !== undefined && (current.harborId ?? '') !== (next.harborId ?? '')) patch({ loginId: '' });
        setUsage(next);
      }} />
    </BottomSheet>
  );
}

const styles = StyleSheet.create({
  group: { textTransform: 'uppercase', marginTop: spacing.md, marginBottom: spacing.sm },
  hint: { marginBottom: spacing.sm },
});
