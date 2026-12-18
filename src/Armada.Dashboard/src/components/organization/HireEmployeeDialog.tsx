import { useEffect, useState } from 'react';
import { apiErrorMessage, enumerateEmployeeTemplates, hireEmployee, previewHire } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Duty, Employee, EmployeeTemplate, HireOutcome, HirePreview, HireRequest, HireResult } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { permissionName } from '../../lib/approvals';
import { employeeLabel, listWorkingEmployees } from '../../lib/employees';
import DutyBadges from '../employees/DutyBadges';
import DutyPicker from '../employees/DutyPicker';
import DialogShell from '../shared/DialogShell';

/** How long the form rests before the server is asked what the hire would do. */
const PREVIEW_DELAY_MS = 350;

/** What would happen to the hire, in a person's words (English, translate with t()). */
const HIRE_OUTCOME_TEXT: Record<HireOutcome, string> = {
  Hired: 'It would be hired at once.',
  Requested: 'It goes to Needs You as a hire request, for a person to approve.',
  Refused: 'It is refused.',
};

interface HireEmployeeDialogProps {
  /** The template to start from. */
  template?: EmployeeTemplate | null;
  /** The manager to start with. */
  managerId?: string | null;
  onClose: () => void;
  onHired: (result: HireResult, name: string) => void;
}

/**
 * Hire an employee, from a template or with duties of one's own. The server says beforehand whether it is hired at once,
 * has to be approved, or is refused, and which of the permissions it asks for it would get.
 */
export default function HireEmployeeDialog({ template, managerId, onClose, onHired }: HireEmployeeDialogProps) {
  const { t } = useLocale();
  const [templates, setTemplates] = useState<EmployeeTemplate[]>(template ? [template] : []);
  const [managers, setManagers] = useState<Employee[]>([]);
  const [templateId, setTemplateId] = useState(template?.id ?? '');
  const [name, setName] = useState(template?.title ?? '');
  const [title, setTitle] = useState(template?.title ?? '');
  const [manager, setManager] = useState(managerId ?? '');
  const [duties, setDuties] = useState<Duty[]>([]);
  const [instructions, setInstructions] = useState('');
  const [reason, setReason] = useState('');
  const [preview, setPreview] = useState<HirePreview | null>(null);
  const [checking, setChecking] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    const failed = (err: unknown) => { if (active) setError(apiErrorMessage(err, t('Failed to load the choices for this form. Close it and try again.'))); };
    listAll(enumerateEmployeeTemplates).then((page) => { if (active) setTemplates(page.objects); }).catch(failed);
    listWorkingEmployees().then((all) => { if (active) setManagers([...all].sort((a, b) => a.name.localeCompare(b.name))); }).catch(failed);
    return () => { active = false; };
  }, [t]);

  const chosen = templates.find((candidate) => candidate.id === templateId) ?? null;
  const complete = !!name.trim() && (!!templateId || duties.length > 0);
  const request: HireRequest = {
    name: name.trim(), title: title.trim() || null, templateId: templateId || null, parentEmployeeId: manager || null,
    duties: templateId ? null : duties, instructions: templateId ? null : instructions.trim() || null,
  };
  const key = complete ? JSON.stringify(request) : '';

  useEffect(() => {
    setPreview(null);
    setChecking(!!key);
    if (!key) return undefined;
    let active = true;
    const timer = setTimeout(() => {
      previewHire(JSON.parse(key) as HireRequest)
        .then((result) => { if (active) { setPreview(result); setError(''); } })
        .catch((err: unknown) => { if (active) setError(apiErrorMessage(err, t('What the hire would do could not be read.'))); })
        .finally(() => { if (active) setChecking(false); });
    }, PREVIEW_DELAY_MS);
    return () => { active = false; clearTimeout(timer); };
  }, [key, t]);

  function chooseTemplate(id: string) {
    const next = templates.find((candidate) => candidate.id === id);
    // Text a person typed stays; text that came from the last template goes with it.
    if (!name.trim() || name === chosen?.title) setName(next?.title ?? '');
    if (!title.trim() || title === chosen?.title) setTitle(next?.title ?? '');
    setTemplateId(id);
  }

  async function handleHire() {
    try {
      setSaving(true);
      setError('');
      const result = await hireEmployee({ ...request, reason: reason.trim() || null });
      if (result.outcome === 'Refused') setError(result.message);
      else onHired(result, name.trim());
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The employee could not be hired.')));
    } finally {
      setSaving(false);
    }
  }

  const asks = preview?.outcome === 'Requested';
  const cut = preview?.authority.filter((line) => line.cut || !line.granted) ?? [];
  return (
    <DialogShell open size="lg" title={t('Hire an employee')} onClose={onClose} dismissible={!saving}
      subtitle={t('A hire inside the limits happens at once; one outside them goes to Needs You for a person to approve.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={saving}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void handleHire()} disabled={saving || checking || !preview || preview.outcome === 'Refused'}>{saving ? t('Hiring...') : asks ? t('Send the request') : t('Hire')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-stack">
        <label className="form-field">
          <span>{t('Template')}</span>
          <select value={templateId} onChange={(event) => chooseTemplate(event.target.value)} disabled={saving}>
            <option value="">{t('None, I choose the duties')}</option>
            {templates.map((candidate) => <option key={candidate.id} value={candidate.id}>{candidate.title}</option>)}
          </select>
        </label>
        {chosen && <p className="text-dim form-help">{chosen.description} <DutyBadges duties={chosen.duties} /></p>}
        <div className="form-grid-2">
          <label className="form-field"><span>{t('Name')}</span><input type="text" value={name} onChange={(event) => setName(event.target.value)} disabled={saving} /></label>
          <label className="form-field"><span>{t('Job title')}</span><input type="text" value={title} onChange={(event) => setTitle(event.target.value)} disabled={saving} /></label>
        </div>
        <label className="form-field">
          <span>{t('Reports to')}</span>
          <select value={manager} onChange={(event) => setManager(event.target.value)} disabled={saving}>
            <option value="">{t('No manager: it answers to a person')}</option>
            {managers.map((candidate) => <option key={candidate.id} value={candidate.id}>{employeeLabel(candidate)}</option>)}
          </select>
        </label>
        {!templateId && (
          <>
            <DutyPicker ordered value={duties} onChange={setDuties} legend={t('Duties')} help={t('The first duty is its default.')} disabled={saving} />
            <label className="form-field"><span>{t('Instructions')}</span><textarea rows={5} value={instructions} onChange={(event) => setInstructions(event.target.value)} disabled={saving} /></label>
          </>
        )}
        <label className="form-field"><span>{t('Reason (optional)')}</span><input type="text" value={reason} onChange={(event) => setReason(event.target.value)} disabled={saving} /></label>
        <div className="tree-preview" aria-live="polite">
          {!complete && <p className="text-dim">{t('Give it a name, and a template or at least one duty.')}</p>}
          {checking && <p className="text-dim">{t('Checking what this would do...')}</p>}
          {preview && (
            <div className={`alert ${preview.outcome === 'Refused' ? 'alert-error' : preview.outcome === 'Requested' ? 'alert-warning' : 'alert-info'}`}>
              <strong>{t(HIRE_OUTCOME_TEXT[preview.outcome])}</strong>
              {preview.outcome !== 'Hired' && preview.message && <p>{preview.message}</p>}
              {cut.length > 0 && <ul>{cut.map((line, index) => <li key={index}>{permissionName(t, line.asked.kind)}: {line.granted ? t('given narrower than asked') : t('not given')}{line.why && `. ${line.why}`}</li>)}</ul>}
            </div>
          )}
        </div>
      </div>
    </DialogShell>
  );
}
