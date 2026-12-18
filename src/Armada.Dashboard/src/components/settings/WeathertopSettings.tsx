import { useCallback, useEffect, useState } from 'react';
import { getUsagePricingStatus, refreshUsagePricing, updateSettings } from 'armada-ai-client';
import { useLocale } from '../../context/LocaleContext';
import {
  WEATHERTOP_DEFAULT_BASE_URL,
  WEATHERTOP_REFRESH_RANGE,
  WEATHERTOP_TIMEOUT_RANGE,
  isValidWeathertopUrl,
  isWholeInRange,
} from '../../lib/usageCost';
import type { UsagePricingStatus, WeathertopSettingsData } from 'armada-ai-client/types/models';

interface WeathertopSettingsProps {
  weathertop: WeathertopSettingsData | null | undefined;
  /** Disable editing (remote proxy mode or insufficient permission). */
  locked: boolean;
  /** Called with the full settings payload the server returned after a save. */
  onSaved: (updated: Record<string, unknown>) => void;
  /** Toast helper from the host page. */
  notify: (severity: 'success' | 'error', message: string) => void;
}

interface Draft {
  enabled: boolean;
  baseUrl: string;
  refreshIntervalMinutes: string;
  requestTimeoutSeconds: string;
}

function toDraft(s: WeathertopSettingsData | null | undefined): Draft {
  return {
    enabled: s?.enabled ?? false,
    baseUrl: s?.baseUrl ?? WEATHERTOP_DEFAULT_BASE_URL,
    refreshIntervalMinutes: String(s?.refreshIntervalMinutes ?? WEATHERTOP_REFRESH_RANGE.defaultValue),
    requestTimeoutSeconds: String(s?.requestTimeoutSeconds ?? WEATHERTOP_TIMEOUT_RANGE.defaultValue),
  };
}

/** Validation errors by field; an empty object means the draft can be saved. */
export function validateWeathertopDraft(draft: Draft): Partial<Record<keyof Draft, true>> {
  const errors: Partial<Record<keyof Draft, true>> = {};
  if (!isValidWeathertopUrl(draft.baseUrl)) errors.baseUrl = true;
  if (!isWholeInRange(draft.refreshIntervalMinutes, WEATHERTOP_REFRESH_RANGE.min, WEATHERTOP_REFRESH_RANGE.max)) errors.refreshIntervalMinutes = true;
  if (!isWholeInRange(draft.requestTimeoutSeconds, WEATHERTOP_TIMEOUT_RANGE.min, WEATHERTOP_TIMEOUT_RANGE.max)) errors.requestTimeoutSeconds = true;
  return errors;
}

/**
 * Server settings section for the optional Weathertop integration (`Weathertop`): turn API-equivalent cost on the Usage
 * tab on or off, choose the Weathertop instance and how often its rate cards are refreshed, and test the connection.
 * Saves the whole group, which the server applies live. Off (the default) makes no outbound request.
 */
export default function WeathertopSettings({ weathertop, locked, onSaved, notify }: WeathertopSettingsProps) {
  const { t, formatDateTime } = useLocale();
  const [draft, setDraft] = useState<Draft>(() => toDraft(weathertop));
  const [dirty, setDirty] = useState(false);
  const [saving, setSaving] = useState(false);
  const [testing, setTesting] = useState(false);
  const [status, setStatus] = useState<UsagePricingStatus | null>(null);

  useEffect(() => { if (!dirty) setDraft(toDraft(weathertop)); }, [weathertop, dirty]);

  const loadStatus = useCallback(async () => {
    try { setStatus(await getUsagePricingStatus()); } catch { setStatus(null); }
  }, []);
  useEffect(() => { void loadStatus(); }, [loadStatus]);

  const errors = validateWeathertopDraft(draft);
  const valid = Object.keys(errors).length === 0;

  function set<K extends keyof Draft>(field: K, value: Draft[K]) {
    setDraft((d) => ({ ...d, [field]: value }));
    setDirty(true);
  }

  async function save() {
    if (!valid) return;
    setSaving(true);
    try {
      const updated = await updateSettings({
        weathertop: {
          enabled: draft.enabled,
          baseUrl: draft.baseUrl.trim() || WEATHERTOP_DEFAULT_BASE_URL,
          refreshIntervalMinutes: Number(draft.refreshIntervalMinutes),
          requestTimeoutSeconds: Number(draft.requestTimeoutSeconds),
        },
      });
      setDirty(false);
      onSaved(updated as Record<string, unknown>);
      notify('success', t('Weathertop settings saved and applied.'));
      await loadStatus();
    } catch (e: unknown) {
      notify('error', t('Failed: {{message}}', { message: e instanceof Error ? e.message : t('Unknown error') }));
    } finally {
      setSaving(false);
    }
  }

  async function testConnection() {
    setTesting(true);
    try {
      const result = await refreshUsagePricing();
      setStatus(result);
      if (result.state === 'Ready') notify('success', t('Connected to Weathertop: {{count}} priced models.', { count: result.modelCount }));
      else notify('error', t('Weathertop could not be reached: {{message}}', { message: result.lastError ?? t(result.state) }));
    } catch (e: unknown) {
      notify('error', t('Failed: {{message}}', { message: e instanceof Error ? e.message : t('Unknown error') }));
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
  const enableHelp = t('Show the API-equivalent cost of token usage on the Usage tab, priced from Weathertop rate cards. Armada downloads the rate cards and computes cost itself; usage is never sent to Weathertop.');

  return (
    <div className="settings-section" style={{ marginTop: '1.5rem' }}>
      <h3>{t('Usage Cost (Weathertop)')}</h3>
      <p className="text-muted" style={{ marginBottom: '0.75rem' }}>
        {t('Weathertop publishes AI provider rate cards. When this is on, the Usage tab shows what token usage would cost at the provider\'s published API rates. Captains on a subscription login do not pay per token, so the figure is a comparison, not a bill.')}
      </p>
      <fieldset disabled={locked} className="settings-fieldset">
        <div className="settings-grid">
          <div className="form-group">
            <label className="settings-checkbox" htmlFor="weathertop-enabled" title={enableHelp}>
              <input id="weathertop-enabled" title={enableHelp} type="checkbox" checked={draft.enabled} onChange={(e) => set('enabled', e.target.checked)} aria-describedby="weathertop-enabled-help" />
              {' '}{t('Show usage cost')}
            </label>
            <span id="weathertop-enabled-help" className="text-dim form-help">{enableHelp}</span>
          </div>
          <div className="form-group">
            <label htmlFor="weathertop-base-url" title={urlHelp}>{t('Weathertop URL')}</label>
            <input id="weathertop-base-url" title={urlHelp} type="url" value={draft.baseUrl} placeholder={WEATHERTOP_DEFAULT_BASE_URL} onChange={(e) => set('baseUrl', e.target.value)} aria-invalid={Boolean(errors.baseUrl)} aria-describedby="weathertop-base-url-help" />
            <span id="weathertop-base-url-help" className={errors.baseUrl ? 'field-error' : 'text-dim form-help'}>{errors.baseUrl ? t('Must be an absolute http or https URL without a query.') : urlHelp}</span>
          </div>
          <div className="form-group">
            <label htmlFor="weathertop-refresh" title={refreshHelp}>{t('Refresh interval (minutes)')}</label>
            <input id="weathertop-refresh" title={refreshHelp} type="number" min={WEATHERTOP_REFRESH_RANGE.min} max={WEATHERTOP_REFRESH_RANGE.max} value={draft.refreshIntervalMinutes} onChange={(e) => set('refreshIntervalMinutes', e.target.value)} aria-invalid={Boolean(errors.refreshIntervalMinutes)} aria-describedby="weathertop-refresh-help" />
            <span id="weathertop-refresh-help" className={errors.refreshIntervalMinutes ? 'field-error' : 'text-dim form-help'}>{refreshHelp}</span>
          </div>
          <div className="form-group">
            <label htmlFor="weathertop-timeout" title={timeoutHelp}>{t('Request timeout (seconds)')}</label>
            <input id="weathertop-timeout" title={timeoutHelp} type="number" min={WEATHERTOP_TIMEOUT_RANGE.min} max={WEATHERTOP_TIMEOUT_RANGE.max} value={draft.requestTimeoutSeconds} onChange={(e) => set('requestTimeoutSeconds', e.target.value)} aria-invalid={Boolean(errors.requestTimeoutSeconds)} aria-describedby="weathertop-timeout-help" />
            <span id="weathertop-timeout-help" className={errors.requestTimeoutSeconds ? 'field-error' : 'text-dim form-help'}>{timeoutHelp}</span>
          </div>
        </div>
        {status && (
          <dl className="weathertop-status" aria-label={t('Weathertop status')}>
            <dt>{t('Status')}</dt>
            <dd data-testid="weathertop-state">{stateText[status.state] ?? status.state}</dd>
            {status.enabled && status.lastSuccessUtc && (<><dt>{t('Last refresh')}</dt><dd>{formatDateTime(status.lastSuccessUtc)}</dd></>)}
            {status.enabled && status.modelCount > 0 && (<><dt>{t('Priced models')}</dt><dd>{status.modelCount.toLocaleString()}</dd></>)}
            {status.enabled && status.lastError && (<><dt>{t('Last error')}</dt><dd className="field-error">{status.lastError}</dd></>)}
          </dl>
        )}
        <div className="settings-actions">
          <button type="button" className="btn-primary btn-sm" onClick={() => void save()} disabled={!valid || saving || !dirty} title={t('Save this section to the Admiral. It applies immediately; other sections are saved separately.')}>
            {saving ? t('Saving...') : t('Save Weathertop Settings')}
          </button>
          <button type="button" className="btn btn-sm" onClick={() => void testConnection()} disabled={testing || dirty || !(status?.enabled ?? weathertop?.enabled ?? false)} title={t('Fetch the Weathertop rate cards now with the saved settings and show the result. Save first; only GET requests are sent.')}>
            {testing ? t('Testing...') : t('Test connection')}
          </button>
          {dirty && <button type="button" className="btn btn-sm" onClick={() => { setDirty(false); setDraft(toDraft(weathertop)); }} title={t('Throw away the unsaved edits in this section and show the saved values again.')}>{t('Discard changes')}</button>}
          {dirty && <span className="text-dim">{t('Unsaved changes')}</span>}
        </div>
      </fieldset>
    </div>
  );
}
