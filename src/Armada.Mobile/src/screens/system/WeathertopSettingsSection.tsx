import { useCallback, useEffect, useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { getUsagePricingStatus, refreshUsagePricing } from 'armada-ai-client';
import {
  isValidWeathertopUrl, isWholeInRange, WEATHERTOP_DEFAULT_BASE_URL, WEATHERTOP_REFRESH_RANGE, WEATHERTOP_TIMEOUT_RANGE,
} from '@dashboard/lib/usageCost';
import type { UsagePricingStatus, WeathertopSettingsData } from 'armada-ai-client/types/models';
import { Button } from '../../components/ui/Button';
import { KeyValueRow } from '../../components/ui/KeyValueRow';
import { SwitchField } from '../../components/ui/SwitchField';
import { TextField } from '../../components/ui/TextField';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { errorText } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';
import { useSettingsSave, type SectionProps } from './ServerConfigSections';
import { useDraft } from './settingsModel';
import { NumberField, SaveRow, SettingsSection } from './settingsParts';

/** The Weathertop group as the section edits it (numbers as typed text). */
export interface WeathertopDraft {
  enabled: boolean;
  baseUrl: string;
  refreshIntervalMinutes: string;
  requestTimeoutSeconds: string;
}

/** The server's group, or the backend defaults (off, the public instance, 60 minutes, 15 seconds) when absent. */
export function weathertopDraft(source: Partial<WeathertopSettingsData> | null | undefined): WeathertopDraft {
  return {
    enabled: source?.enabled ?? false,
    baseUrl: source?.baseUrl ?? WEATHERTOP_DEFAULT_BASE_URL,
    refreshIntervalMinutes: String(source?.refreshIntervalMinutes ?? WEATHERTOP_REFRESH_RANGE.defaultValue),
    requestTimeoutSeconds: String(source?.requestTimeoutSeconds ?? WEATHERTOP_TIMEOUT_RANGE.defaultValue),
  };
}

/** Invalid fields of a draft (the dashboard's rules); an empty object means it can be saved. */
export function validateWeathertopDraft(draft: WeathertopDraft): Partial<Record<keyof WeathertopDraft, true>> {
  const errors: Partial<Record<keyof WeathertopDraft, true>> = {};
  if (!isValidWeathertopUrl(draft.baseUrl)) errors.baseUrl = true;
  if (!isWholeInRange(draft.refreshIntervalMinutes, WEATHERTOP_REFRESH_RANGE.min, WEATHERTOP_REFRESH_RANGE.max)) errors.refreshIntervalMinutes = true;
  if (!isWholeInRange(draft.requestTimeoutSeconds, WEATHERTOP_TIMEOUT_RANGE.min, WEATHERTOP_TIMEOUT_RANGE.max)) errors.requestTimeoutSeconds = true;
  return errors;
}

/** The whole group for PUT /api/v1/settings (the server replaces it); a blank URL restores the public instance. */
export function weathertopPayload(draft: WeathertopDraft): WeathertopSettingsData {
  return {
    enabled: draft.enabled,
    baseUrl: draft.baseUrl.trim() || WEATHERTOP_DEFAULT_BASE_URL,
    refreshIntervalMinutes: Number(draft.refreshIntervalMinutes),
    requestTimeoutSeconds: Number(draft.requestTimeoutSeconds),
  };
}

/**
 * Usage Cost (Weathertop) (`Weathertop`, global admins; the dashboard's WeathertopSettings): turn the API-equivalent
 * cost on the Token Usage tab on or off, choose the Weathertop instance, the refresh interval and the request timeout,
 * and test the connection (a refresh, then the status). The save sends the whole group, applied live. Off (the
 * default) makes no outbound request.
 */
export function WeathertopSettingsSection({ settings, locked, onSaved }: SectionProps) {
  const { t, formatDateTime } = useLocale();
  const { pushToast } = useNotifications();
  const source = (settings as unknown as { weathertop?: Partial<WeathertopSettingsData> | null }).weathertop;
  const draft = useDraft(weathertopDraft(source));
  const { save, saving } = useSettingsSave(onSaved);
  const [testing, setTesting] = useState(false);
  const [status, setStatus] = useState<UsagePricingStatus | null>(null);
  const v = draft.value;
  const errors = validateWeathertopDraft(v);
  const valid = Object.keys(errors).length === 0;

  const loadStatus = useCallback(async () => {
    try { setStatus(await getUsagePricingStatus()); } catch { setStatus(null); }
  }, []);
  useEffect(() => {
    let live = true;
    getUsagePricingStatus().then((next) => { if (live) setStatus(next); }, () => { if (live) setStatus(null); });
    return () => { live = false; };
  }, []);

  async function testConnection() {
    setTesting(true);
    try {
      const result = await refreshUsagePricing();
      setStatus(result);
      if (result.state === 'Ready') pushToast('success', t('Connected to Weathertop: {{count}} priced models.', { count: result.modelCount }));
      else pushToast('error', t('Weathertop could not be reached: {{message}}', { message: result.lastError ?? t(result.state) }));
    } catch (e: unknown) {
      pushToast('error', t('Failed: {{message}}', { message: errorText(e, t('Unknown error')) }));
    } finally {
      setTesting(false);
    }
  }

  const stateText: Record<string, string> = {
    Disabled: t('Off. No requests are made to Weathertop.'),
    Pending: t('Waiting for the first refresh.'),
    Ready: t('Rates loaded.'),
    Stale: t('The last refresh failed; the previous rates are still used.'),
    Error: t('No rates could be fetched yet.'),
  };
  const urlHelp = t('Absolute http or https URL of the Weathertop instance. The default is the public instance; a local container is usually http://weathertop:8000.');
  const refreshHelp = t('Minutes between rate card refreshes ({{min}}-{{max}}, default {{def}}).', { min: WEATHERTOP_REFRESH_RANGE.min, max: WEATHERTOP_REFRESH_RANGE.max, def: WEATHERTOP_REFRESH_RANGE.defaultValue });
  const timeoutHelp = t('Seconds to wait for one Weathertop request ({{min}}-{{max}}, default {{def}}).', { min: WEATHERTOP_TIMEOUT_RANGE.min, max: WEATHERTOP_TIMEOUT_RANGE.max, def: WEATHERTOP_TIMEOUT_RANGE.defaultValue });
  const enabledNow = status?.enabled ?? source?.enabled ?? false;

  return (
    <SettingsSection
      title={t('Usage Cost (Weathertop)')}
      description={t('Weathertop publishes AI provider rate cards. When this is on, the Usage tab shows what token usage would cost at the provider\'s published API rates. Captains on a subscription login do not pay per token, so the figure is a comparison, not a bill.')}
      testID="settings-weathertop"
    >
      <SwitchField
        label={t('Show usage cost')}
        hint={t('Show the API-equivalent cost of token usage on the Usage tab, priced from Weathertop rate cards. Armada downloads the rate cards and computes cost itself; usage is never sent to Weathertop.')}
        value={v.enabled}
        onChange={(enabled) => draft.set({ enabled })}
        disabled={locked}
        testID="settings-weathertop-enabled"
      />
      <TextField
        label={t('Weathertop URL')}
        value={v.baseUrl}
        onChangeText={(baseUrl) => draft.set({ baseUrl })}
        placeholder={WEATHERTOP_DEFAULT_BASE_URL}
        hint={urlHelp}
        error={errors.baseUrl ? t('Must be an absolute http or https URL without a query.') : null}
        keyboardType="url"
        autoCapitalize="none"
        autoCorrect={false}
        editable={!locked}
        testID="settings-weathertop-baseUrl"
      />
      <NumberField label={t('Refresh interval (minutes)')} hint={refreshHelp} error={errors.refreshIntervalMinutes ? refreshHelp : null} value={v.refreshIntervalMinutes} onChange={(refreshIntervalMinutes) => draft.set({ refreshIntervalMinutes })} disabled={locked} testID="settings-weathertop-refreshIntervalMinutes" />
      <NumberField label={t('Request timeout (seconds)')} hint={timeoutHelp} error={errors.requestTimeoutSeconds ? timeoutHelp : null} value={v.requestTimeoutSeconds} onChange={(requestTimeoutSeconds) => draft.set({ requestTimeoutSeconds })} disabled={locked} testID="settings-weathertop-requestTimeoutSeconds" />
      {status ? (
        <View accessibilityLabel={t('Weathertop status')} testID="settings-weathertop-status">
          <KeyValueRow label={t('Status')} value={stateText[status.state] ?? status.state} testID="settings-weathertop-state" />
          {status.enabled && status.lastSuccessUtc ? <KeyValueRow label={t('Last refresh')} value={formatDateTime(status.lastSuccessUtc)} /> : null}
          {status.enabled && status.modelCount > 0 ? <KeyValueRow label={t('Priced models')} value={status.modelCount.toLocaleString()} /> : null}
          {status.enabled && status.lastError ? <KeyValueRow label={t('Last error')} value={status.lastError} /> : null}
        </View>
      ) : null}
      <SaveRow
        label={t('Save Weathertop Settings')}
        saving={saving}
        disabled={locked || !valid || !draft.dirty}
        dirty={draft.dirty}
        onDiscard={draft.reset}
        onSave={async () => {
          const ok = await save({ weathertop: weathertopPayload(v) }, t('Weathertop settings saved and applied.'));
          if (ok) {
            draft.reset();
            await loadStatus();
          }
        }}
        testID="settings-weathertop-save"
      />
      <Button
        label={testing ? t('Testing...') : t('Test connection')}
        variant="secondary"
        icon="pulse-outline"
        busy={testing}
        disabled={locked || testing || draft.dirty || !enabledNow}
        accessibilityHint={t('Fetch the Weathertop rate cards now with the saved settings and show the result. Save first; only GET requests are sent.')}
        onPress={() => void testConnection()}
        style={styles.test}
        testID="settings-weathertop-test"
      />
    </SettingsSection>
  );
}

const styles = StyleSheet.create({
  test: { marginTop: spacing.sm, alignSelf: 'flex-start' },
});
