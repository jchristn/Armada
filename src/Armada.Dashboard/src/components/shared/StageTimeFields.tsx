import type { FirstResponseObservation, StageOverrunAction } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import {
  FIRST_RESPONSE_MAX_SECONDS,
  FIRST_RESPONSE_MIN_SECONDS,
  observedFirstResponseHint,
  STAGE_BUDGET_MAX_MINUTES,
  STAGE_BUDGET_MIN_MINUTES,
  STAGE_OVERRUN_ACTION_TEXT,
  STAGE_OVERRUN_ACTIONS,
  type StageTimeForm,
} from '../../lib/stageTime';

const FIRST_RESPONSE_TIP = 'Seconds to wait for the first output of an attempt before it counts as a slow start. Blank inherits (stage, then employee, captain, endpoint, server). Armada never changes it for you.';
const BUDGET_TIP = 'Total minutes the stage may run, counted across relaunches and not while it waits for a person or a captain. Blank inherits.';
const ACTION_TIP = 'What happens when the stage runs over: reroute to another eligible captain and keep the work, then move up one tier, else hold for a person; warn only; or fail the stage. Blank inherits (server default: reroute, then tier up).';

export interface StageTimeFieldsProps {
  value: StageTimeForm;
  onChange: (next: StageTimeForm) => void;
  /** Observed first response of the captain or endpoint, shown as a hint (display only). */
  observation?: FirstResponseObservation | null;
  disabled?: boolean;
}

/** Editor for the stage time settings (1.7.0) of a pipeline stage, employee or captain. */
export default function StageTimeFields({ value, onChange, observation, disabled }: StageTimeFieldsProps) {
  const { t } = useLocale();
  const hint = observedFirstResponseHint(observation);
  return (
    <fieldset className="stage-time-fields" style={{ border: 'none', padding: 0, margin: 0, display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
      <label title={t(FIRST_RESPONSE_TIP)}>{t('First-response timeout (seconds)')}
        <input
          type="number"
          inputMode="numeric"
          min={FIRST_RESPONSE_MIN_SECONDS}
          max={FIRST_RESPONSE_MAX_SECONDS}
          step="1"
          title={t(FIRST_RESPONSE_TIP)}
          aria-label={t('First-response timeout (seconds)')}
          placeholder={t('Inherit')}
          disabled={disabled}
          value={value.firstResponseSeconds}
          onChange={e => onChange({ ...value, firstResponseSeconds: e.target.value })}
        />
        {hint && (
          <span className="text-dim" data-testid="first-response-hint" style={{ fontSize: '0.75rem', display: 'block', marginTop: '0.3rem' }}>
            {t('Observed: p50 {{p50}} s, p95 {{p95}} s over {{samples}} attempts', { p50: hint.p50Seconds, p95: hint.p95Seconds, samples: hint.samples })}
          </span>
        )}
      </label>
      <label title={t(BUDGET_TIP)}>{t('Stage budget (minutes)')}
        <input
          type="number"
          inputMode="numeric"
          min={STAGE_BUDGET_MIN_MINUTES}
          max={STAGE_BUDGET_MAX_MINUTES}
          step="1"
          title={t(BUDGET_TIP)}
          aria-label={t('Stage budget (minutes)')}
          placeholder={t('Inherit')}
          disabled={disabled}
          value={value.stageBudgetMinutes}
          onChange={e => onChange({ ...value, stageBudgetMinutes: e.target.value })}
        />
      </label>
      <label title={t(ACTION_TIP)}>{t('On overrun')}
        <select
          title={t(ACTION_TIP)}
          aria-label={t('On overrun')}
          disabled={disabled}
          value={value.overrunAction}
          onChange={e => onChange({ ...value, overrunAction: e.target.value as '' | StageOverrunAction })}
        >
          <option value="">{t('Inherit')}</option>
          {STAGE_OVERRUN_ACTIONS.map(action => <option key={action} value={action}>{t(STAGE_OVERRUN_ACTION_TEXT[action])}</option>)}
        </select>
      </label>
    </fieldset>
  );
}
