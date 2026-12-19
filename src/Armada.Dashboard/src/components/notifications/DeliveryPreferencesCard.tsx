import { useCallback, useEffect, useState } from 'react';
import { apiErrorMessage, getDeliveryPreferences, setDeliveryPreferences } from 'armada-ai-client';
import type { DeliveryMode, DeliveryPreferences, QuietHours } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { DELIVERY_KIND_TEXT, DELIVERY_MODE_TEXT, DELIVERY_MODES, DELIVERY_TIERS, withKind, withTier } from '../../lib/deliveryPreferences';
import { deviceTimeZone } from '../../lib/standingOrders';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import TimeZoneInput from '../shared/TimeZoneInput';

/** How Needs You reaches the person who is signed in: a choice for each group, exceptions for single kinds, and quiet hours. */
export default function DeliveryPreferencesCard() {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [saved, setSaved] = useState<DeliveryPreferences | null>(null);
  const [draft, setDraft] = useState<DeliveryPreferences | null>(null);
  const [error, setError] = useState('');
  const [saveError, setSaveError] = useState('');
  const [busy, setBusy] = useState(false);

  const load = useCallback(() => {
    getDeliveryPreferences().then((stored) => { const read = { ...stored, quietHours: stored.quietHours ?? null }; setSaved(read); setDraft(read); setError(''); }).catch((err: unknown) => setError(apiErrorMessage(err, t('Your choices could not be read.'))));
  }, [t]);
  useEffect(() => { load(); }, [load]);
  if (!draft) return <section className="card"><h3>{t('What reaches you')}</h3>{error ? <ErrorState message={error} onRetry={load} /> : <LoadingState />}</section>;

  const quiet = draft.quietHours;
  const setQuiet = (patch: Partial<QuietHours>) => setDraft({ ...draft, quietHours: { ...(quiet as QuietHours), ...patch } });
  const dirty = JSON.stringify(draft) !== JSON.stringify(saved);
  const incomplete = !!quiet && (!quiet.start || !quiet.end || !quiet.timeZone.trim());

  async function save() {
    if (!draft) return;
    try {
      setBusy(true);
      setSaveError('');
      const stored = await setDeliveryPreferences(draft);
      const result = { ...stored, quietHours: stored.quietHours ?? null };
      setSaved(result);
      setDraft(result);
      pushToast('success', t('Your choices are saved.'));
    } catch (err: unknown) {
      setSaveError(apiErrorMessage(err, t('Your choices could not be saved.')));
    } finally {
      setBusy(false);
    }
  }
  const modes = DELIVERY_MODES.map((mode) => <option key={mode} value={mode}>{t(DELIVERY_MODE_TEXT[mode])}</option>);

  return (
    <section className="card" aria-labelledby="delivery-heading">
      <h3 id="delivery-heading">{t('What reaches you')}</h3>
      <p className="text-dim">{t('This is only about pushes to your phone. Everything always waits for you in Needs You.')}</p>
      <div className="form-stack">
        {DELIVERY_TIERS.map((group) => {
          const mode = draft.tiers.find((entry) => entry.tier === group.tier)?.mode ?? 'InAppOnly';
          const exceptions = draft.kinds.filter((entry) => group.kinds.includes(entry.kind)).length;
          return (
            <div key={group.tier} className="delivery-tier">
              <label className="form-field"><span><strong>{t(group.label)}</strong> <span className="text-dim">{t(group.detail)}</span></span>
                <select value={mode} disabled={busy} onChange={(event) => setDraft(withTier(draft, group.tier, event.target.value as DeliveryMode))}>{modes}</select>
              </label>
              <details>
                <summary>{exceptions > 0 ? t('{count, plural, one {# exception} other {# exceptions}}', { count: exceptions }) : t('Make an exception')}</summary>
                <div className="form-grid-2">
                  {group.kinds.map((kind) => (
                    <label key={kind} className="form-field"><span>{t(DELIVERY_KIND_TEXT[kind] ?? kind)}</span>
                      <select value={draft.kinds.find((entry) => entry.kind === kind)?.mode ?? ''} disabled={busy} onChange={(event) => setDraft(withKind(draft, kind, (event.target.value || null) as DeliveryMode | null))}><option value="">{t('Like the others here')}</option>{modes}</select>
                    </label>
                  ))}
                </div>
              </details>
            </div>
          );
        })}
        <fieldset className="form-fieldset" disabled={busy}>
          <legend>{t('Quiet hours')}</legend>
          <label className="checkbox-row"><input type="checkbox" checked={!!quiet} onChange={(event) => setDraft({ ...draft, quietHours: event.target.checked ? saved?.quietHours ?? { timeZone: deviceTimeZone(), start: '22:00', end: '07:00', firstTierBreaks: true } : null })} /> <span>{t('Push nothing at night')}</span></label>
          {quiet && (
            <>
              <div className="form-grid-2">
                <label className="form-field"><span>{t('From')}</span><input type="time" value={quiet.start} onChange={(event) => setQuiet({ start: event.target.value })} /></label>
                <label className="form-field"><span>{t('To')}</span><input type="time" value={quiet.end} onChange={(event) => setQuiet({ end: event.target.value })} /></label>
                <TimeZoneInput label={t('Time zone')} value={quiet.timeZone} onChange={(timeZone) => setQuiet({ timeZone })} />
              </div>
              <label className="checkbox-row"><input type="checkbox" checked={quiet.firstTierBreaks} onChange={(event) => setQuiet({ firstTierBreaks: event.target.checked })} /> <span>{t('Decisions still come through')}</span></label>
            </>
          )}
        </fieldset>
        {saveError && <div className="alert alert-error" role="alert">{saveError}</div>}
        <div className="settings-actions">
          <button type="button" className="btn btn-primary btn-sm" onClick={() => void save()} disabled={!dirty || busy || incomplete} title={incomplete ? t('Choose both times and the time zone.') : undefined}>{busy ? t('Saving...') : t('Save')}</button>
          {dirty && <button type="button" className="btn btn-sm" onClick={() => setDraft(saved)} disabled={busy}>{t('Discard changes')}</button>}
          {dirty && <span className="text-dim">{t('Unsaved changes')}</span>}
        </div>
      </div>
    </section>
  );
}
