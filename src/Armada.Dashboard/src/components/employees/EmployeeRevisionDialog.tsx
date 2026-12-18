import type { EmployeeRevision } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useUserNames } from '../../lib/useUserNames';
import { definitionChanges, definitionFields } from '../../lib/employees';
import type { PrioritySummaryNames } from '../../lib/employeePriorities';
import DialogShell from '../shared/DialogShell';
import { REVISION_ORIGIN_TEXT } from './revisionText';

interface EmployeeRevisionDialogProps {
  shown: { revision: EmployeeRevision; previous: EmployeeRevision | null } | null;
  names: PrioritySummaryNames;
  onClose: () => void;
  /** Offered when the viewer may go back to this revision. */
  onRollBack?: () => void;
}

/** One revision: what it changed from the one before it, and the whole definition. */
export default function EmployeeRevisionDialog({ shown, names, onClose, onRollBack }: EmployeeRevisionDialogProps) {
  const { t, formatDateTime } = useLocale();
  const userName = useUserNames();
  if (!shown) return null;
  const { revision, previous } = shown;
  const changes = previous ? definitionChanges(previous.definition, revision.definition, t, names) : [];
  return (
    <DialogShell open title={t('Revision {{number}}', { number: revision.number })} onClose={onClose} size="lg"
      subtitle={`${formatDateTime(revision.createdUtc)} \u00b7 ${t(REVISION_ORIGIN_TEXT[revision.origin] ?? revision.origin)}`}
      footer={(
        <>
          {onRollBack && <button type="button" className="btn btn-primary" onClick={onRollBack} title={t('Put this definition back in use, as a new revision. You confirm first.')}>{t('Roll Back to This')}</button>}
          <button type="button" className="btn" onClick={onClose}>{t('Close')}</button>
        </>
      )}>
      {revision.reason && <p><strong>{t('Reason')}:</strong> {revision.reason}</p>}
      {revision.directedByUserId && <p><strong>{t('Directed by')}:</strong> {userName(revision.directedByUserId) ?? revision.directedByUserId}</p>}
      {revision.evidence.length > 0 && <p><strong>{t('Evidence')}:</strong> {revision.evidence.join(', ')}</p>}
      <section aria-labelledby="revision-changes-heading">
        <h4 id="revision-changes-heading">{t('What changed')}</h4>
        {!previous ? <p className="text-dim">{revision.number === 1 ? t('This is the first revision.') : t('The revision before this one could not be loaded.')}</p>
          : changes.length === 0 ? <p className="text-dim">{t('Nothing in the definition differs from the revision before it.')}</p>
            : (
              <ul className="revision-changes">
                {changes.map((change) => (
                  <li key={change.field}>
                    <strong>{t(change.field)}</strong>
                    <div className="revision-change">
                      <div><span className="text-dim">{t('Before')}</span>{change.long ? <pre tabIndex={0} aria-label={t('Before')}>{change.before}</pre> : <span>{change.before}</span>}</div>
                      <div><span className="text-dim">{t('After')}</span>{change.long ? <pre tabIndex={0} aria-label={t('After')}>{change.after}</pre> : <span>{change.after}</span>}</div>
                    </div>
                  </li>
                ))}
              </ul>
            )}
      </section>
      <section aria-labelledby="revision-definition-heading">
        <h4 id="revision-definition-heading">{t('The whole definition')}</h4>
        <dl className="revision-definition">
          {definitionFields(revision.definition, t, names).map(({ field, text, long }) => (
            <div key={field} className={long ? 'revision-definition-long' : undefined}><dt>{t(field)}</dt><dd>{long ? <pre tabIndex={0} aria-label={t(field)}>{text}</pre> : text}</dd></div>
          ))}
        </dl>
      </section>
    </DialogShell>
  );
}
