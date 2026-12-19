import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { apiErrorMessage, dispatchMission } from 'armada-ai-client';
import type { Artifact, Captain, Duty, Employee, WorkspaceKind } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { buildCaptainTarget, emptyTargetDraft, targetDraftError, type CaptainTargetDraft } from '../../lib/captainTarget';
import { parseDispatchPriority } from '../../lib/dispatchRequest';
import { buildFreeDispatch } from '../../lib/workspaceKinds';
import { DutySelect, EmployeeSelect } from '../employees/EmployeeSelect';
import CaptainTargetPicker from '../targets/CaptainTargetPicker';
import SeedArtifacts from './SeedArtifacts';

interface FreeDispatchFormProps {
  kind: Exclude<WorkspaceKind, 'Dock'>;
  employees: readonly Employee[];
  captains: Captain[];
  /** The text is kept when a person changes their mind about where the work runs. */
  prompt: string;
  onPrompt: (text: string) => void;
  title: string;
  onTitle: (text: string) => void;
}

/** Dispatch one piece of work that needs no repository: no vessel, branch, pipeline or landing to ask about. */
export default function FreeDispatchForm({ kind, employees, captains, prompt, onPrompt, title, onTitle }: FreeDispatchFormProps) {
  const { t } = useLocale();
  const navigate = useNavigate();
  const { pushToast } = useNotifications();
  const [employeeName, setEmployeeName] = useState('');
  const [duty, setDuty] = useState<Duty | null>(null);
  const [priority, setPriority] = useState(100);
  const [template, setTemplate] = useState('');
  const [seeds, setSeeds] = useState<Artifact[]>([]);
  const [persistent, setPersistent] = useState(false);
  const [target, setTarget] = useState<CaptainTargetDraft>(emptyTargetDraft());
  const [tried, setTried] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const employee = employees.find((entry) => entry.name === employeeName) ?? null;

  async function submit(event: FormEvent) {
    event.preventDefault();
    setTried(true);
    if (!prompt.trim() || targetDraftError(target)) return;
    try {
      setBusy(true);
      setError('');
      const mission = await dispatchMission(buildFreeDispatch({
        kind, prompt, title, priority, employee: employeeName, duty, template, seedArtifactIds: seeds.map((artifact) => artifact.id), persistent, captainTarget: buildCaptainTarget(target),
      }));
      pushToast('success', t('The work is sent. Its answer appears on this page.'));
      navigate(`/missions/${encodeURIComponent(mission.id)}`);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The work could not be sent.')));
      setBusy(false);
    }
  }

  return (
    <form onSubmit={(event) => void submit(event)}>
      <div className="form-group">
        <label htmlFor="free-prompt">{kind === 'None' ? t('What do you want to know?') : t('What needs doing?')}</label>
        <textarea id="free-prompt" rows={8} value={prompt} onChange={(event) => onPrompt(event.target.value)} disabled={busy} required />
      </div>
      <div className="free-dispatch-fields">
        <label className="form-field"><span>{t('Employee')}</span><EmployeeSelect employees={employees} value={employeeName} onChange={(name) => { setEmployeeName(name); setDuty(null); if (!name) setPersistent(false); }} emptyLabel={t('Let Armada choose')} disabled={busy} /></label>
        {employee && <label className="form-field"><span>{t('Duty')}</span><DutySelect employee={employee} value={duty} onChange={setDuty} disabled={busy} /></label>}
        <label className="form-field"><span>{t('Title (optional)')}</span><input type="text" value={title} onChange={(event) => onTitle(event.target.value)} disabled={busy} /></label>
        <label className="form-field" title={t('Dispatch order from 0 to 1000. Lower numbers are assigned to a captain first; the default is 100.')}><span>{t('Priority')}</span><input type="number" min={0} max={1000} value={priority} onChange={(event) => setPriority(parseDispatchPriority(event.target.value))} disabled={busy} /></label>
      </div>
      {kind === 'Scratch' && (
        <>
          <SeedArtifacts value={seeds} onChange={setSeeds} disabled={busy} />
          <div className="form-group">
            <label className="checkbox-row"><input type="checkbox" checked={persistent} disabled={busy || !employeeName} onChange={(event) => setPersistent(event.target.checked)} aria-describedby="free-persistent-help" /> {t('Use the employee\'s own directory, which is kept between its missions')}</label>
            {!employeeName && <p id="free-persistent-help" className="text-dim">{t('Choose an employee first.')}</p>}
          </div>
          <details className="form-group">
            <summary>{t('Start from a template folder')}</summary>
            <label className="form-field"><span>{t('Template name')}</span><input type="text" value={template} onChange={(event) => setTemplate(event.target.value)} disabled={busy} aria-describedby="free-template-help" /><span id="free-template-help" className="text-dim">{t('A folder that an administrator put in scratch-templates on the Admiral.')}</span></label>
          </details>
        </>
      )}
      <div className="form-group">
        <CaptainTargetPicker idPrefix="free-dispatch" label={t('Who runs it')} value={target} onChange={setTarget} captains={captains} employee={employeeName || undefined} disabled={busy} showValidation={tried} />
      </div>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-actions"><button type="submit" className="btn-primary" disabled={busy || !prompt.trim()} title={!prompt.trim() ? t('Write what you want first.') : undefined}>{busy ? t('Dispatching...') : t('Dispatch')}</button></div>
    </form>
  );
}
