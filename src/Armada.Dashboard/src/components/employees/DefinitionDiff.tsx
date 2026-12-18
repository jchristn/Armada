import { useLocale } from '../../context/LocaleContext';
import type { DefinitionChange } from '../../lib/employees';
import TextDiff from '../shared/TextDiff';

/** The fields of a definition that a revision or a retune changes: short values as before and after, long text line by line. */
export default function DefinitionDiff({ changes }: { changes: readonly DefinitionChange[] }) {
  const { t } = useLocale();
  return (
    <ul className="revision-changes">
      {changes.map((change) => (
        <li key={change.field}>
          <strong>{t(change.field)}</strong>
          {change.long
            ? <TextDiff before={change.before} after={change.after} label={t(change.field)} />
            : (
              <div className="revision-change">
                <div><span className="text-dim">{t('Before')}</span><span>{change.before}</span></div>
                <div><span className="text-dim">{t('After')}</span><span>{change.after}</span></div>
              </div>
            )}
        </li>
      ))}
    </ul>
  );
}
