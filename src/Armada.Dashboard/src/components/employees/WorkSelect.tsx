import type { SelectHTMLAttributes } from 'react';
import type { Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { readWorkChoice, WORK_CHOICE_HINT, workChoiceGroups, workChoiceValue, type WorkChoice } from '../../lib/workChoice';

interface WorkSelectProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, 'value' | 'onChange'> {
  employees: readonly Employee[];
  /** The value is what the choice carries: an id, or a name where the record stores names. */
  pipelines: readonly { value: string; label: string }[];
  choice: WorkChoice;
  onChange: (choice: WorkChoice) => void;
  /** Already-translated text of the empty choice. */
  emptyLabel: string;
}

/** Choose who does dispatched work: an employee, whoever holds a duty, or a pipeline. */
export default function WorkSelect({ employees, pipelines, choice, onChange, emptyLabel, ...select }: WorkSelectProps) {
  const { t } = useLocale();
  return (
    <select title={t(WORK_CHOICE_HINT)} {...select} value={workChoiceValue(choice)} onChange={(event) => onChange(readWorkChoice(event.target.value))}>
      <option value="">{emptyLabel}</option>
      {workChoiceGroups(t, employees, pipelines, choice).map((group) => (
        <optgroup key={group.label} label={group.label}>
          {group.options.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
        </optgroup>
      ))}
    </select>
  );
}
