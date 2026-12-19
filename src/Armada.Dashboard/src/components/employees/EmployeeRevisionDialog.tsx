import type { EmployeeRevision } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useUserNames } from '../../lib/useUserNames';
import { definitionChanges, definitionFields } from '../../lib/employees';
import type { PrioritySummaryNames } from '../../lib/employeePriorities';
import { useEmployeeName } from '../../lib/useEmployeeNames';
import DialogShell from '../shared/DialogShell';
import DefinitionDiff from './DefinitionDiff';
import EmployeeRef from './EmployeeRef';
import RevisionEffectSection from './RevisionEffectSection';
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
  const authorName = useEmployeeName(shown?.revision.authorEmployeeId);
  if (!shown) return null;
  const { revision, previous } = shown;
  const changes = previous ? definitionChanges(previous.definition, revision.definition, t, names) : [];
  return (
    <DialogShell open title={t('Revision {{number}}', { number: revision.number })} onClose={onClose} size="lg"
      subtitle={`${formatDateTime(revision.createdUtc)} \u00b7 ${t(REVISION_ORIGIN_TEXT[revision.origin] ?? revision.origin)}`}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose}>{t('Close')}</button>
          {onRollBack && <button type="button" className="btn btn-primary" onClick={onRollBack} title={t('Put this definition back in use, as a new revision. You confirm first.')}>{t('Roll Back to This')}</button>}
        </>
      )}>
      <dl className="approval-facts">
        <div><dt>{t('Changed by')}</dt><dd>{revision.authorEmployeeId
          ? <EmployeeRef name={authorName ?? revision.authorEmployeeId} id={revision.authorEmployeeId} />
          : userName(revision.authorUserId) ?? t(REVISION_ORIGIN_TEXT[revision.origin] ?? revision.origin)}</dd></div>
        {(revision.authorEmployeeId || revision.directedByUserId) && (
          <div><dt>{t('Directed by')}</dt><dd>{revision.directedByUserId ? userName(revision.directedByUserId) ?? revision.directedByUserId : t('Nobody. It decided this on its own.')}</dd></div>
        )}
        <div><dt>{t('Reason')}</dt><dd>{revision.reason || <span className="text-dim">{t('No reason was given.')}</span>}</dd></div>
        {revision.evidence.length > 0 && <div><dt>{t('Evidence')}</dt><dd>{revision.evidence.join(', ')}</dd></div>}
      </dl>
      <section className="revision-section" aria-labelledby="revision-changes-heading">
        <h4 id="revision-changes-heading">{t('What changed')}</h4>
        {!previous ? <p className="text-dim">{revision.number === 1 ? t('This is the first revision.') : t('The revision before this one could not be loaded.')}</p>
          : changes.length === 0 ? <p className="text-dim">{t('Nothing in the definition differs from the revision before it.')}</p>
            : <DefinitionDiff changes={changes} />}
      </section>
      <RevisionEffectSection revision={revision} />
      <details className="revision-section">
        <summary>{t('The whole definition')}</summary>
        <dl className="revision-definition">
          {definitionFields(revision.definition, t, names).map(({ field, text, long }) => (
            <div key={field} className={long ? 'revision-definition-long' : undefined}><dt>{t(field)}</dt><dd>{long ? <pre tabIndex={0} aria-label={t(field)}>{text}</pre> : text}</dd></div>
          ))}
        </dl>
      </details>
    </DialogShell>
  );
}
