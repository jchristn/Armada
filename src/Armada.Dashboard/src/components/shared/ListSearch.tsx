import { useEffect, useRef, useState } from 'react';
import { useLocale } from '../../context/LocaleContext';

const WAIT_MS = 250;

/** The search box of a list that the server pages: it asks the server once typing pauses, so every page is searched. */
export default function ListSearch({ placeholder, onSearch }: { placeholder: string; onSearch: (text: string) => void }) {
  const { t } = useLocale();
  const [text, setText] = useState('');
  const timer = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);
  useEffect(() => () => clearTimeout(timer.current), []);
  return (
    <input
      type="search"
      className="filter-input"
      style={{ width: 190 }}
      aria-label={t('Search')}
      placeholder={placeholder}
      title={t('Searches every page of this list, not only the one shown. Not case sensitive.')}
      value={text}
      onChange={(e) => {
        const next = e.target.value;
        setText(next);
        clearTimeout(timer.current);
        timer.current = setTimeout(() => onSearch(next.trim()), WAIT_MS);
      }}
    />
  );
}
