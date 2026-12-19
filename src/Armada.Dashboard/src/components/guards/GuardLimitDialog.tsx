import { useId, useState, type FormEvent } from 'react';
import { apiErrorMessage, setGuardLimit } from 'armada-ai-client';
import type { GuardExplanation, GuardLimitInForce } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { canSwitchOff, GUARD_HELP_TEXT, GUARD_NAME_TEXT, GUARD_SETTING_TEXT, guardLimitText, HIGHER_IS_STRICTER } from '../../lib/guards';
import DialogShell from '../shared/DialogShell';

interface GuardLimitDialogProps {
  guard: GuardExplanation;
  limit: GuardLimitInForce;
  /** The executive whose team it is for, or null for the whole tenant. */
  employee: { id: string; name: string } | null;
  stricterOnly: boolean;
  onClose: () => void;
  onSaved: () => void;
}

/** Change one limit for the tenant or for a team, or switch it off. */
export default function GuardLimitDialog({ guard, limit, employee, stricterOnly, onClose, onSaved }: GuardLimitDialogProps) {
  const { t, locale } = useLocale();
  const id = useId();
  const [value, setValue] = useState(String(limit.limit));
  const [enabled, setEnabled] = useState(limit.enabled);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const onlyStricter = stricterOnly || !!employee;
  const switchable = canSwitchOff(limit.setting) && !(onlyStricter && limit.enabled);
  const counted = limit.setting !== 'retuneOscillation';
  const ready = !enabled || !counted || (Number.isInteger(Number(value)) && Number(value) >= 1);

  async function save(event: FormEvent) {
    event.preventDefault();
    if (!ready || busy) return;
    setBusy(true);
    setError('');
    try {
      await setGuardLimit({ setting: limit.setting, limit: enabled && counted ? Number(value) : null, enabled: canSwitchOff(limit.setting) ? enabled : null, employeeId: employee?.id ?? null });
      onSaved();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The limit was not saved.')));
      setBusy(false);
    }
  }

  const setting = GUARD_SETTING_TEXT[limit.setting];
  return (
    <DialogShell open title={t(GUARD_NAME_TEXT[guard.guard])} subtitle={employee ? t('For {{name}} and its team', { name: employee.name }) : t('For everybody in this tenant')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form={id} className="btn btn-primary" disabled={busy || !ready}>{busy ? t('Saving...') : t('Save')}</button>
        </>
      )}>
      <form id={id} className="dialog-stack" onSubmit={(event) => void save(event)}>
        {error && <div className="alert alert-error" role="alert">{error}</div>}
        <p>{t(GUARD_HELP_TEXT[guard.guard])}</p>
        <p className="text-dim">{t('Now: {{limit}}', { limit: guardLimitText(t, limit, (number) => number.toLocaleString(locale)) })}</p>
        {onlyStricter && <p className="alert alert-info" role="note">{HIGHER_IS_STRICTER.has(limit.setting) ? t('Here you can only make it stricter: a higher number than now.') : t('Here you can only make it stricter: a lower number than now.')}</p>}
        {switchable && <label className="checkbox-row"><input type="checkbox" checked={enabled} onChange={(event) => setEnabled(event.target.checked)} />{t('This limit is on')}</label>}
        {enabled && counted && (
          <div className="form-group">
            <label htmlFor={`${id}-value`}>{setting ? `${t('Limit')}: ${t(setting)}` : t('Limit')}</label>
            <input id={`${id}-value`} type="number" min={1} step={1} required value={value} onChange={(event) => setValue(event.target.value)} />
          </div>
        )}
        {!enabled && <p className="alert alert-warning" role="note">{t('Without this limit, nothing stops this kind of work from running on.')}</p>}
      </form>
    </DialogShell>
  );
}
