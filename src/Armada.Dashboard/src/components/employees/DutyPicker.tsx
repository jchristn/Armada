import { useId } from 'react';
import type { Duty } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { DUTIES, DUTY_DESCRIPTIONS, dutyName, makeDefaultDuty, toggleDuty } from '../../lib/duties';

interface DutyPickerProps {
  value: readonly Duty[];
  onChange: (duties: Duty[]) => void;
  /** Already-translated name of the group. */
  legend: string;
  /** Already-translated text below the name. */
  help: string;
  /** An employee's first duty is its default; a captain's allowed duties have no order. */
  ordered?: boolean;
  disabled?: boolean;
}

/** Choose duties, each with what it means beside it. */
export default function DutyPicker({ value, onChange, legend, help, ordered = false, disabled = false }: DutyPickerProps) {
  const { t } = useLocale();
  const id = useId();
  return (
    <fieldset className="form-fieldset duty-picker" disabled={disabled} aria-describedby={`${id}-help`}>
      <legend>{legend}</legend>
      <p id={`${id}-help`} className="text-dim form-help">{help}</p>
      <ul className="duty-picker-list">
        {DUTIES.map((duty) => {
          const chosen = value.includes(duty);
          const first = ordered && chosen && value[0] === duty;
          return (
            <li key={duty} className="duty-picker-row">
              <input id={`${id}-${duty}`} type="checkbox" checked={chosen} onChange={() => onChange(toggleDuty(value, duty))} aria-describedby={`${id}-${duty}-text`} />
              <div className="duty-picker-text">
                <label htmlFor={`${id}-${duty}`}>{dutyName(duty, t)}</label>
                {first && <span className="tag duty">{t('Default duty')}</span>}
                <span id={`${id}-${duty}-text`} className="text-dim">{t(DUTY_DESCRIPTIONS[duty])}</span>
              </div>
              {ordered && chosen && !first && (
                <button type="button" className="btn btn-sm" onClick={() => onChange(makeDefaultDuty(value, duty))}
                  aria-label={t('Make {{duty}} the default duty', { duty: dutyName(duty, t) })}
                  title={t('Work that names this employee and no duty runs with its default duty.')}>{t('Make default')}</button>
              )}
            </li>
          );
        })}
      </ul>
    </fieldset>
  );
}
