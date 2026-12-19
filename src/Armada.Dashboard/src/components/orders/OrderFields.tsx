import { useId } from 'react';
import { useLocale } from '../../context/LocaleContext';
import { CEILING_MINUTES, CRON_REPEAT_TEXT, FLOOR_MINUTES, intervalText, type CronRepeat, type StandingOrderForm } from '../../lib/standingOrders';
import TimeZoneInput from '../shared/TimeZoneInput';

interface OrderFieldsProps {
  form: StandingOrderForm;
  onChange: (patch: Partial<StandingOrderForm>) => void;
  busy: boolean;
  autoFocus?: boolean;
}

/** What a standing order watches, what it may do and when it wakes. Shared by its own dialog and by hiring an executive. */
export default function OrderFields({ form, onChange, busy, autoFocus = false }: OrderFieldsProps) {
  const { t } = useLocale();
  const id = useId();
  const min = Number(form.minMinutes);
  const max = Number(form.maxMinutes);
  const minutes = (key: 'minMinutes' | 'maxMinutes', label: string) => (
    <label className="form-field"><span>{label}</span>
      <input type="number" min={5} max={10080} step={1} value={form[key]} onChange={(event) => onChange({ [key]: event.target.value })} disabled={busy} />
      {Number(form[key]) >= 60 && <small className="text-dim">{intervalText(t, Number(form[key]))}</small>}
    </label>
  );
  return (
    <>
      <label className="form-field"><span>{t('What it watches or does')}</span>
        <textarea rows={4} value={form.objective} onChange={(event) => onChange({ objective: event.target.value })} disabled={busy} autoFocus={autoFocus} placeholder={t('Example: Look at the main branch. If the build is broken, find out why and have it fixed.')} />
      </label>
      <div className="form-grid-2">
        <label className="form-field"><span>{t('What healthy looks like (optional)')}</span>
          <textarea rows={2} value={form.healthy} onChange={(event) => onChange({ healthy: event.target.value })} disabled={busy} placeholder={t('Example: The build is green.')} />
          <small className="text-dim">{t('When it finds this, it ends quietly and tells nobody.')}</small>
        </label>
        <label className="form-field"><span>{t('What it may do (optional)')}</span>
          <textarea rows={2} value={form.mayDo} onChange={(event) => onChange({ mayDo: event.target.value })} disabled={busy} placeholder={t('Example: Dispatch a fix. Never change the release branch.')} />
          <small className="text-dim">{t('Its permissions still apply. This cannot give it more.')}</small>
        </label>
      </div>
      <div className="form-grid-2">
        <label className="form-field"><span>{t('Who it tells (optional)')}</span><input type="text" value={form.escalateTo} onChange={(event) => onChange({ escalateTo: event.target.value })} disabled={busy} placeholder={t('Example: The head of engineering')} /></label>
        <label className="form-field"><span>{t('Title (optional)')}</span><input type="text" value={form.title} onChange={(event) => onChange({ title: event.target.value })} disabled={busy} placeholder={t('The first line of the text above')} /></label>
      </div>
      <fieldset className="form-fieldset" disabled={busy}>
        <legend>{t('When it wakes')}</legend>
        <label className="checkbox-row"><input type="radio" name={`${id}-schedule`} checked={form.schedule === 'Interval'} onChange={() => onChange({ schedule: 'Interval' })} /> <span>{t('As often as needed')}</span></label>
        <label className="checkbox-row"><input type="radio" name={`${id}-schedule`} checked={form.schedule === 'Cron'} onChange={() => onChange({ schedule: 'Cron' })} /> <span>{t('At set times')}</span></label>
        {form.schedule === 'Interval' ? (
          <>
            <div className="form-grid-2">
              {minutes('minMinutes', t('At the soonest after (minutes)'))}
              {minutes('maxMinutes', t('At the latest after (minutes)'))}
            </div>
            {min >= FLOOR_MINUTES && min < max && max <= CEILING_MINUTES && <p className="text-dim">{t('While it finds nothing, it waits longer each time: from {{min}} up to {{max}}.', { min: intervalText(t, min), max: intervalText(t, max) })}</p>}
          </>
        ) : (
          <div className="form-grid-2">
            <label className="form-field"><span>{t('Days')}</span>
              <select value={form.repeat} onChange={(event) => onChange({ repeat: event.target.value as CronRepeat })}>
                {(Object.keys(CRON_REPEAT_TEXT) as CronRepeat[]).map((repeat) => <option key={repeat} value={repeat}>{t(CRON_REPEAT_TEXT[repeat])}</option>)}
              </select>
            </label>
            {form.repeat === 'custom'
              ? <label className="form-field"><span>{t('Cron expression')}</span><input type="text" className="mono" value={form.cronExpression} onChange={(event) => onChange({ cronExpression: event.target.value })} placeholder="0 8 1 * *" spellCheck={false} /><small className="text-dim">{t('Minute, hour, day, month, weekday.')}</small></label>
              : <label className="form-field"><span>{t('Time')}</span><input type="time" value={form.time} onChange={(event) => onChange({ time: event.target.value })} /></label>}
            <TimeZoneInput label={t('Time zone')} value={form.timeZone} onChange={(timeZone) => onChange({ timeZone })} />
          </div>
        )}
        <label className="checkbox-row"><input type="checkbox" checked={form.runMissed} onChange={(event) => onChange({ runMissed: event.target.checked })} /> <span>{t('If Armada was off when it was due, wake once as soon as it is back')}</span></label>
      </fieldset>
    </>
  );
}
