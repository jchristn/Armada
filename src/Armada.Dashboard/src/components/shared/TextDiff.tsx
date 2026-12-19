import { useMemo } from 'react';
import { useLocale } from '../../context/LocaleContext';
import { textDiff } from '../../lib/textDiff';

interface TextDiffProps {
  before: string;
  after: string;
  /** What the text is, already translated. */
  label: string;
}

/** The lines of a text that were added and removed, in one column so that it reads on a phone too. */
export default function TextDiff({ before, after, label }: TextDiffProps) {
  const { t } = useLocale();
  const rows = useMemo(() => textDiff(before, after), [before, after]);
  const count = (kind: 'added' | 'removed') => rows.filter((row) => row.kind === kind).length;
  return (
    <>
      <p className="text-dim text-diff-count">{t('{added, plural, one {# line added} other {# lines added}}, {removed, plural, one {# removed} other {# removed}}', { added: count('added'), removed: count('removed') })}</p>
      <div className="text-diff" role="group" tabIndex={0} aria-label={label}>
        {rows.map((row, index) => {
          if (row.kind === 'skipped') return <div key={index} className="text-diff-skipped">{t('{count, plural, one {# unchanged line} other {# unchanged lines}}', { count: row.count })}</div>;
          const changed = row.kind !== 'same';
          return (
            <div key={index} className={`text-diff-line${row.kind === 'added' ? ' diff-line-add' : row.kind === 'removed' ? ' diff-line-remove' : ''}`}>
              <span aria-hidden="true">{row.kind === 'added' ? '+' : row.kind === 'removed' ? '-' : ''}</span>
              {changed && <span className="sr-only">{row.kind === 'added' ? t('Added') : t('Removed')}: </span>}
              <span data-i18n-skip="true">{row.text}</span>
            </div>
          );
        })}
      </div>
    </>
  );
}
