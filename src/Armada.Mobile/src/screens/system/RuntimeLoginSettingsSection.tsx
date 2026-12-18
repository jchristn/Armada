import type { RuntimeLoginIdentityDisplay, RuntimeLoginSettings } from 'armada-ai-client/types/models';
import { runtimeLabel } from '@dashboard/lib/runtimeLogins';
import {
  buildRuntimeLoginSettings, RUNTIME_LOGIN_RANGES, runtimeLoginDraft, validateRuntimeLoginDraft, type RuntimeLoginNumberField,
} from '@dashboard/lib/runtimeLoginSettings';
import { AppText } from '../../components/ui/AppText';
import { SelectField } from '../../components/ui/SelectSheet';
import { SwitchField } from '../../components/ui/SwitchField';
import { TextField } from '../../components/ui/TextField';
import { useLocale } from '../../i18n/LocaleContext';
import { useSettingsSave, type SectionProps } from './ServerConfigSections';
import { useDraft } from './settingsModel';
import { ListEditor, NumberField, SaveRow, SettingsSection } from './settingsParts';

/** The on/off members of the group (1.6.0 fix-up): scheduled verification, automatic renewal, Admiral sign-in terminals. */
export interface RuntimeLoginSwitches {
  verificationEnabled: boolean;
  renewalEnabled: boolean;
  admiralOpensSignInTerminal: boolean;
}

/** The switches as the server reports them, with the backend defaults (on, on, off) when absent. */
export function runtimeLoginSwitches(source: Partial<RuntimeLoginSwitches> | null | undefined): RuntimeLoginSwitches {
  return {
    verificationEnabled: source?.verificationEnabled ?? true,
    renewalEnabled: source?.renewalEnabled ?? true,
    admiralOpensSignInTerminal: source?.admiralOpensSignInTerminal ?? false,
  };
}

/**
 * Runtime Logins (`RuntimeLogins`, 1.6.0; the dashboard's RuntimeLoginSettings): how often logins are verified and
 * their usage refreshed, the timeout of one check, when to warn before a sign-in expires, idle renewal lead, how
 * account emails are shown, the managed login directory, how API keys reach a harness at launch, the credential
 * variables removed at launch, and the Antigravity version gate. The server replaces the whole group, so the save
 * sends every field (the shared lib builds it); changes apply immediately.
 */
export function RuntimeLoginSettingsSection({ settings, locked, onSaved }: SectionProps) {
  const { t } = useLocale();
  const source = (settings as unknown as { runtimeLogins?: (RuntimeLoginSettings & Partial<RuntimeLoginSwitches>) | null }).runtimeLogins;
  const draft = useDraft({ ...runtimeLoginDraft(source), switches: runtimeLoginSwitches(source) });
  const { save, saving } = useSettingsSave(onSaved);
  const v = draft.value;
  const errors = validateRuntimeLoginDraft(v);
  const valid = Object.keys(errors).length === 0;

  const number = (field: RuntimeLoginNumberField, label: string, help: string) => {
    const range = RUNTIME_LOGIN_RANGES[field];
    const rangeHint = t('{{min}} to {{max}}, default {{default}}.', { min: range.min, max: range.max, default: range.defaultValue });
    return (
      <NumberField
        label={label}
        hint={`${help} ${rangeHint}`}
        error={errors[`numbers.${field}`] ? t(errors[`numbers.${field}`], { min: range.min, max: range.max }) : null}
        value={v.numbers[field]}
        onChange={(x) => draft.set({ numbers: { ...v.numbers, [field]: x } })}
        disabled={locked}
        testID={`runtime-login-${field}`}
      />
    );
  };
  const text = (value: string, onChange: (x: string) => void, label: string, help: string, error: string | undefined, testID: string) => (
    <TextField label={label} value={value} onChangeText={onChange} hint={help} error={error ? t(error) : null} autoCapitalize="none" autoCorrect={false} editable={!locked} testID={testID} />
  );

  return (
    <SettingsSection title={t('Runtime Logins')} description={t('How Armada checks, renews and shows the vendor accounts captains run as. Changes apply immediately; no restart is needed.')} testID="settings-runtime-logins">
      <AppText variant="subheading" muted accessibilityRole="header">{t('Verification and usage')}</AppText>
      <SwitchField
        label={t('Verify logins on a schedule')}
        value={v.switches.verificationEnabled}
        onChange={(verificationEnabled) => draft.set({ switches: { ...v.switches, verificationEnabled } })}
        hint={t('Checks every login on its host at the verify interval. When off, a login is checked only when someone verifies it.')}
        disabled={locked}
        testID="runtime-login-verification-enabled"
      />
      <SwitchField
        label={t('Renew sign-ins automatically')}
        value={v.switches.renewalEnabled}
        onChange={(renewalEnabled) => draft.set({ switches: { ...v.switches, renewalEnabled } })}
        hint={t('Renews a sign-in before it expires when the harness supports it. When off, an expiring login needs a manual sign-in.')}
        disabled={locked}
        testID="runtime-login-renewal-enabled"
      />
      <SwitchField
        label={t('Open sign-in terminals on the Admiral desktop')}
        value={v.switches.admiralOpensSignInTerminal}
        onChange={(admiralOpensSignInTerminal) => draft.set({ switches: { ...v.switches, admiralOpensSignInTerminal } })}
        hint={t('Lets Open sign-in terminal start a terminal on the Admiral host for its own logins. Turn on only when the Admiral runs in a desktop session someone sits at.')}
        disabled={locked}
        testID="runtime-login-admiral-terminal"
      />
      {number('verifyIntervalMinutes', t('Verify every (minutes)'), t('How often each active login is checked on its host. A login that is signed out or expired holds its captains until it verifies again.'))}
      {number('probeTimeoutSeconds', t('Check timeout (seconds)'), t('How long one sign-in check may run on the host before it counts as failed.'))}
      {number('expiryWarningDays', t('Warn before expiry (days)'), t('Home and the Logins tab warn when a sign-in expires within this many days.'))}
      {number('usageRefreshMinutes', t('Refresh usage every (minutes)'), t('How often each subscription login\'s usage is read, even when it has no missions, so lowest-usage choices stay current.'))}
      {number('renewalLeadMinutes', t('Renew before expiry (minutes)'), t('An idle Claude Code login is renewed when its sign-in expires within this many minutes. Renewal never runs while a mission uses the login.'))}
      <SelectField
        label={t('Account email display')}
        value={v.identityDisplay}
        options={[{ value: 'Full', label: t('Full (personal@example.com)') }, { value: 'Masked', label: t('Masked (p***@example.com)') }]}
        onChange={(identityDisplay) => draft.set({ identityDisplay: identityDisplay as RuntimeLoginIdentityDisplay })}
        closeLabel={t('Close')}
        hint={t('Masked shows only the first character and the domain, for shared screens and recordings.')}
        disabled={locked}
        testID="runtime-login-identity"
      />
      {text(v.managedRoot, (managedRoot) => draft.set({ managedRoot }), t('Managed login directory'),
        t('Where Armada creates a directory for each new signed-in login, on the login\'s host. Existing logins keep their directory.'), errors.managedRoot, 'runtime-login-root')}

      <AppText variant="subheading" muted accessibilityRole="header">{t('API keys at launch')}</AppText>
      {text(v.apiKeyFileName, (apiKeyFileName) => draft.set({ apiKeyFileName }), t('API key file name'),
        t('The file inside an API key login\'s directory that holds its key, with owner-only access.'), errors.apiKeyFileName, 'runtime-login-key-file')}
      {number('maxApiKeyFileBytes', t('Largest API key file (bytes)'), t('A key file larger than this is refused at launch.'))}
      <SwitchField
        label={t('Keep Gemini sign-ins in the login directory')}
        value={v.geminiForceFileStorage}
        onChange={(geminiForceFileStorage) => draft.set({ geminiForceFileStorage })}
        hint={t('Gemini logins keep their sign-in in a file inside the login directory instead of the shared OS keychain item, so two logins on one host stay apart.')}
        disabled={locked}
        testID="runtime-login-gemini-file"
      />
      {Object.keys(v.apiKeyVariables).sort().map((runtime) => (
        <TextField
          key={runtime}
          label={t('{{runtime}} key variable', { runtime: runtimeLabel(runtime) })}
          value={v.apiKeyVariables[runtime]}
          onChangeText={(x) => draft.set({ apiKeyVariables: { ...v.apiKeyVariables, [runtime]: x } })}
          hint={t('The environment variable the harness reads its API key from at launch.')}
          error={errors[`apiKeyVariables.${runtime}`] ? t(errors[`apiKeyVariables.${runtime}`]) : null}
          autoCapitalize="none"
          autoCorrect={false}
          editable={!locked}
          testID={`runtime-login-var-${runtime}`}
        />
      ))}
      <ListEditor
        label={t('Credential variables removed at launch')}
        help={t('Environment variables removed from a captain\'s inherited environment before its login is applied, so a key or token on the host never leaks into another account. Captains on the host default login keep their environment.')}
        placeholder="AWS_PROFILE"
        values={v.inheritedCredentialVariables}
        onChange={(inheritedCredentialVariables) => draft.set({ inheritedCredentialVariables })}
        disabled={locked}
        testID="runtime-login-inherited"
      />

      <AppText variant="subheading" muted accessibilityRole="header">{t('Antigravity')}</AppText>
      {text(v.antigravityMinimumVersion, (antigravityMinimumVersion) => draft.set({ antigravityMinimumVersion }), t('Minimum agy version'),
        t('Antigravity captains on an older agy are refused at launch with a message naming the version.'), errors.antigravityMinimumVersion, 'runtime-login-agy-min')}
      {number('antigravityProbeTimeoutSeconds', t('agy version check timeout (seconds)'), t('How long the agy capability check may run before launch.'))}
      <ListEditor
        label={t('Verified agy versions')}
        help={t('agy versions verified with Armada. A newer version that is not listed still runs, with a warning.')}
        placeholder="1.5.18"
        values={v.antigravityKnownGoodVersions}
        onChange={(antigravityKnownGoodVersions) => draft.set({ antigravityKnownGoodVersions })}
        disabled={locked}
        testID="runtime-login-agy-versions"
      />
      {errors.antigravityKnownGoodVersions ? <AppText variant="caption" color="danger" accessibilityRole="alert">{t(errors.antigravityKnownGoodVersions)}</AppText> : null}

      <SaveRow
        label={t('Save Runtime Login Settings')}
        saving={saving}
        disabled={locked || !valid || !draft.dirty}
        dirty={draft.dirty}
        onDiscard={draft.reset}
        testID="runtime-login-save"
        onSave={async () => {
          const ok = await save({ runtimeLogins: { ...buildRuntimeLoginSettings(v), ...v.switches } }, t('Runtime login settings saved and applied.'));
          if (ok) draft.reset();
        }}
      />
    </SettingsSection>
  );
}
