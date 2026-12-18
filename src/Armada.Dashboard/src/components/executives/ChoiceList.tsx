import { useId, useState } from 'react';
import { useLocale } from '../../context/LocaleContext';

export interface Choice {
  id: string;
  name: string;
  note?: string | null;
}

interface ChoiceListProps {
  /** Already-localized name of the group. */
  legend: string;
  choices: Choice[];
  selected: readonly string[];
  onChange: (ids: string[]) => void;
  /** Already-localized text for a list without rows. */
  empty: string;
}

const FILTER_FROM = 9;

/** Check any number of named rows. A long list gets a filter box; a checked row stays in sight. */
export default function ChoiceList({ legend, choices, selected, onChange, empty }: ChoiceListProps) {
  const { t } = useLocale();
  const id = useId();
  const [filter, setFilter] = useState('');
  const wanted = filter.trim().toLowerCase();
  const shown = wanted ? choices.filter((choice) => selected.includes(choice.id) || choice.name.toLowerCase().includes(wanted)) : choices;
  return (
    <fieldset className="form-fieldset choice-list">
      <legend>{legend}</legend>
      {choices.length >= FILTER_FROM && (
        <input type="search" value={filter} onChange={(e) => setFilter(e.target.value)} placeholder={t('Filter by name')} aria-label={t('Filter {{list}} by name', { list: legend })} />
      )}
      {choices.length === 0 ? <p className="text-dim">{empty}</p> : (
        <ul>
          {shown.map((choice) => (
            <li key={choice.id}>
              <label htmlFor={`${id}-${choice.id}`} className="checkbox-row">
                <input id={`${id}-${choice.id}`} type="checkbox" checked={selected.includes(choice.id)}
                  onChange={(e) => onChange(e.target.checked ? [...selected, choice.id] : selected.filter((other) => other !== choice.id))} />
                <span>{choice.name}{choice.note && <span className="text-dim"> {choice.note}</span>}</span>
              </label>
            </li>
          ))}
        </ul>
      )}
    </fieldset>
  );
}
