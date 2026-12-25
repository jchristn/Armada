import { useEffect, useState } from 'react';
import { apiErrorMessage, approveHireRequest, getEmployeeTemplate, previewRetune } from 'armada-ai-client';
import type { Duty, HireRequest, Proposal, RetunePreview } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { HIRE_TOOL, hireDefinitionLines, readToolArguments, RETUNE_TOOL, retuneChanges, type RetuneProposalArguments } from '../../lib/organization';
import { useEmployeeName } from '../../lib/useEmployeeNames';
import { usePlaceNames } from '../../lib/usePlaceNames';
import DefinitionDiff from '../employees/DefinitionDiff';
import DutyPicker from '../employees/DutyPicker';
import DialogShell from '../shared/DialogShell';

/** The employee a hire request proposes, field by field, and a way to change it before approving. */
function HireDetails({ proposal, canAnswer, onApproved }: { proposal: Proposal; canAnswer: boolean; onApproved: (proposal: Proposal | null) => void }) {
  const { t } = useLocale();
  const hire = readToolArguments<HireRequest>(proposal.argumentsText);
  const managerName = useEmployeeName(hire?.parentEmployeeId);
  const placeName = usePlaceNames((hire?.authority ?? []).flatMap((grant) => grant.scopes ?? []));
  const templateId = hire?.templateId ?? null;
  const [templateTitle, setTemplateTitle] = useState<string | null>(null);
  useEffect(() => {
    if (!templateId) return undefined;
    let active = true;
    getEmployeeTemplate(templateId).then((template) => { if (active) setTemplateTitle(template.title); }).catch(() => undefined);
    return () => { active = false; };
  }, [templateId]);
  const [editing, setEditing] = useState<HireRequest | null>(null);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  if (!hire) return null;

  async function approve() {
    if (!editing) return;
    try {
      setSaving(true);
      setError('');
      await approveHireRequest(proposal.id, { hire: editing, argumentsBasis: proposal.argumentsBasis ?? null });
      setEditing(null);
      onApproved(null);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The hire could not be approved.')));
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="org-request" aria-label={t('The employee it would hire')}>
      <h4>{t('The employee it would hire')}</h4>
      <dl className="revision-definition">
        {hireDefinitionLines(hire, t, { manager: managerName, template: templateTitle, place: placeName }).map((line) => (
          <div key={line.label} className={line.long ? 'revision-definition-long' : undefined}><dt>{t(line.label)}</dt><dd>{line.long ? <pre tabIndex={0} aria-label={t(line.label)}>{line.text}</pre> : line.text}</dd></div>
        ))}
      </dl>
      {canAnswer && <button type="button" className="btn btn-sm" onClick={() => setEditing({ ...hire })} title={t('Change the name, title, duties or instructions, then approve the hire as changed.')}>{t('Edit and approve')}</button>}
      {editing && (
        <DialogShell open size="lg" title={t('Edit the hire of {{name}}', { name: hire.name ?? '' })} onClose={() => setEditing(null)} dismissible={!saving}
          footer={(
            <>
              <button type="button" className="btn" onClick={() => setEditing(null)} disabled={saving}>{t('Cancel')}</button>
              <button type="button" className="btn btn-primary" onClick={() => void approve()} disabled={saving || !editing.name?.trim()}>{saving ? t('Approving...') : t('Approve as changed')}</button>
            </>
          )}>
          {error && <div className="alert alert-error" role="alert">{error}</div>}
          <div className="form-stack">
            <label className="form-field"><span>{t('Name')}</span><input type="text" value={editing.name ?? ''} onChange={(event) => setEditing({ ...editing, name: event.target.value })} disabled={saving} /></label>
            <label className="form-field"><span>{t('Title')}</span><input type="text" value={editing.title ?? ''} onChange={(event) => setEditing({ ...editing, title: event.target.value })} disabled={saving} /></label>
            <DutyPicker value={editing.duties ?? []} onChange={(duties: Duty[]) => setEditing({ ...editing, duties })} legend={t('Duties')} help={t('The first duty is its default.')} ordered disabled={saving} />
            <label className="form-field"><span>{t('Instructions')}</span><textarea rows={8} value={editing.instructions ?? ''} onChange={(event) => setEditing({ ...editing, instructions: event.target.value })} disabled={saving} /></label>
          </div>
        </DialogShell>
      )}
    </section>
  );
}

/** What a retune request would change in the employee's definition, and the findings it cites. */
function RetuneDetails({ proposal }: { proposal: Proposal }) {
  const { t } = useLocale();
  const request = readToolArguments<RetuneProposalArguments>(proposal.argumentsText);
  const employeeId = request?.employeeId ?? null;
  const employeeName = useEmployeeName(employeeId);
  const [preview, setPreview] = useState<RetunePreview | null>(null);
  const [error, setError] = useState('');
  const body = proposal.argumentsText ?? '';

  useEffect(() => {
    if (!employeeId) return undefined;
    let active = true;
    const change: RetuneProposalArguments = { ...readToolArguments<RetuneProposalArguments>(body) };
    delete change.employeeId;
    previewRetune(employeeId, change)
      .then((result) => { if (active) setPreview(result); })
      .catch((err: unknown) => { if (active) setError(apiErrorMessage(err, t('What the retune would change could not be read.'))); });
    return () => { active = false; };
  }, [employeeId, body, t]);

  if (!employeeId) return null;
  return (
    <section className="org-request" aria-label={t('What the retune would change')}>
      <h4>{t('What the retune of {{name}} would change', { name: employeeName ?? employeeId })}</h4>
      {error && <p className="text-dim">{error}</p>}
      {preview && (
        <>
          {preview.changes.length === 0 ? <p className="text-dim">{t('Nothing in the definition would change.')}</p> : <DefinitionDiff changes={retuneChanges(preview.changes, t)} />}
          {preview.evidence.length > 0 && (
            <>
              <h4>{t('Findings it cites')}</h4>
              <ul>
                {preview.evidence.map((check) => (
                  <li key={check.id}><code>{check.id}</code> {check.recurred ? t('has recurred since') : t('has not recurred since')}{!check.found && ` (${t('not found')})`}{check.detail && <span className="text-dim"> {check.detail}</span>}</li>
                ))}
              </ul>
            </>
          )}
        </>
      )}
    </section>
  );
}

/**
 * The details of a hire or retune request on its approval card: the proposed definition, and for a retune the diff. Any
 * other request shows nothing here.
 */
export default function OrganizationRequestDetails({ proposal, canAnswer, onApproved }: { proposal: Proposal; canAnswer: boolean; onApproved: (proposal: Proposal | null) => void }) {
  if (proposal.toolName === HIRE_TOOL) return <HireDetails proposal={proposal} canAnswer={canAnswer} onApproved={onApproved} />;
  if (proposal.toolName === RETUNE_TOOL) return <RetuneDetails proposal={proposal} />;
  return null;
}
