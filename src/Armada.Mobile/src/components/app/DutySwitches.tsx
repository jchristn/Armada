import type { Duty } from 'armada-ai-client/types/models';
import { useLocale } from '../../i18n/LocaleContext';
import { DUTIES, DUTY_DESCRIPTIONS, dutyName } from '../../lib/duties';
import { SwitchField } from '../ui/SwitchField';

/** One switch per duty, each with what the duty means. */
export function DutySwitches({ value, onChange, disabled, testID }: { value: readonly Duty[]; onChange: (value: Duty[]) => void; disabled?: boolean; testID: string }) {
  const { t } = useLocale();
  return (
    <>
      {DUTIES.map((duty) => (
        <SwitchField
          key={duty}
          label={dutyName(duty, t)}
          hint={t(DUTY_DESCRIPTIONS[duty])}
          value={value.includes(duty)}
          disabled={disabled}
          onChange={(on) => onChange(DUTIES.filter((candidate) => (candidate === duty ? on : value.includes(candidate))))}
          testID={`${testID}-${duty}`}
        />
      ))}
    </>
  );
}
