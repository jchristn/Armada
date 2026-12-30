import { useEffect, useId, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateEmployees, enumerateSecrets, grantSecret, listEmployeeToolGrants, listRegistries, listVessels, listWorkflowProfiles, previewSecretGrant } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, EmployeeToolGrant, PackageRegistry, Secret, SecretGrant, SecretGrantPreview, Vessel, WorkflowProfile } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { DUTIES, dutyName } from '../../lib/duties';
import { REGISTRY_KEY_VARIABLE } from '../../lib/registries';
import {
  DELIVERY_MODES, DELIVERY_TEXT, grantEffectText, grantWarnings, isGrantable, secretGrantDraft, secretGrantDraftError, secretGrantRequest, suggestedVariable, WITHHELD_TEXT, type SecretGrantDraft,
} from '../../lib/secretGrants';
import { VAULT_PATH } from '../../lib/secrets';
import { containmentText } from '../../lib/serverWords';
import { useHarbors } from '../../lib/useHarbors';
import ChoiceList from '../executives/ChoiceList';
import DialogShell from '../shared/DialogShell';
import './Vault.css';

interface GrantSecretDialogProps {
  start?: Partial<SecretGrantDraft>;
  /** The employee it is for, when the form is opened on its page. */
  employee?: { id: string; name: string };
  onClose: () => void;
  onGranted: (grant: SecretGrant) => void;
}

const RUNS_SHOWN = 8;

/** Give a secret to an employee or a workflow profile. It says who would receive it and what protects it before the button works. */
export default function GrantSecretDialog({ start, employee, onClose, onGranted }: GrantSecretDialogProps) {
  const { t } = useLocale();
  const id = useId();
  const [draft, setDraft] = useState<SecretGrantDraft>(() => secretGrantDraft(start));
  const [secrets, setSecrets] = useState<Secret[] | null>(null);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [registries, setRegistries] = useState<PackageRegistry[]>([]);
  const [profiles, setProfiles] = useState<WorkflowProfile[]>([]);
  const [tools, setTools] = useState<EmployeeToolGrant[]>([]);
  const [touched, setTouched] = useState(!!start?.variableName);
  const [preview, setPreview] = useState<{ draft: SecretGrantDraft; result: SecretGrantPreview } | null>(null);
  const [previewError, setPreviewError] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const { harbors, harborName } = useHarbors();
  const fixedEmployee = !!employee;
  const change = (part: Partial<SecretGrantDraft>) => setDraft((current) => ({ ...current, ...part }));

  useEffect(() => {
    listAll(enumerateSecrets).then((page) => setSecrets(page.objects.filter(isGrantable))).catch((err: unknown) => { setSecrets([]); setError(apiErrorMessage(err, t('The secrets could not be read.'))); });
    if (!fixedEmployee) listAll(enumerateEmployees).then((page) => setEmployees(page.objects.filter((row) => row.runtimeKind === 'Local' && row.status !== 'Retired'))).catch(() => undefined);
    listAll(listVessels).then((page) => setVessels(page.objects)).catch(() => undefined);
    listAll(listRegistries).then((page) => setRegistries(page.objects)).catch(() => undefined);
    if (!fixedEmployee) listAll(listWorkflowProfiles).then((page) => setProfiles(page.objects)).catch(() => undefined);
  }, [fixedEmployee, t]);
  useEffect(() => {
    let active = true;
    setTools([]);
    if (draft.employeeId) listEmployeeToolGrants(draft.employeeId).then((found) => { if (active) setTools(found.grants); }).catch(() => undefined);
    return () => { active = false; };
  }, [draft.employeeId]);

  const secret = secrets?.find((row) => row.id === draft.secretId) ?? null;
  const forEmployee = draft.grantee === 'Employee';
  // The registries that name this key are the ones it is for, and the command of their kind reads its own variable.
  const registryIds = registries.filter((registry) => registry.secretId && registry.secretId === secret?.id).map((registry) => registry.id).join(' ');
  useEffect(() => { if (registryIds) setDraft((current) => (current.registryIds.length > 0 ? current : { ...current, registryIds: registryIds.split(' ') })); }, [registryIds]);
  const firstRegistry = registries.find((registry) => registry.id === draft.registryIds[0]);
  const suggestion = firstRegistry ? REGISTRY_KEY_VARIABLE[firstRegistry.kind] : suggestedVariable(secret?.name ?? '');
  useEffect(() => { if (!touched) setDraft((current) => (current.variableName === suggestion ? current : { ...current, variableName: suggestion })); }, [suggestion, touched]);

  const problem = secrets ? secretGrantDraftError(draft, secret) : 'Choose a secret.';
  useEffect(() => {
    setPreviewError('');
    if (problem) { setPreview(null); return undefined; }
    let active = true;
    const timer = window.setTimeout(() => {
      previewSecretGrant(secretGrantRequest(draft)).then((result) => { if (active) setPreview({ draft, result }); })
        .catch((err: unknown) => { if (active) { setPreview(null); setPreviewError(apiErrorMessage(err, t('Armada could not say what this would do.'))); } });
    }, 300);
    return () => { active = false; window.clearTimeout(timer); };
  }, [draft, problem, t]);
  // What is on the screen is what would be given: an older preview does not open the button.
  const current = preview && preview.draft === draft ? preview.result : null;
  const warnings = useMemo(() => (current ? grantWarnings(t, current) : []), [current, t]);
  const ready = !problem && !!current && !current.refusal;

  async function give() {
    if (!ready) return;
    try {
      setBusy(true);
      setError('');
      onGranted(await grantSecret(secretGrantRequest(draft)));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The secret was not given.')));
      setBusy(false);
    }
  }

  const name = employee?.name ?? employees.find((row) => row.id === draft.employeeId)?.name;
  const runs = current?.runs ?? [];
  const receiving = runs.filter((run) => !run.withheld);
  return (
    <DialogShell open size="lg" title={employee ? t('Give {{name}} a secret', { name: employee.name }) : t('Give a secret')} onClose={onClose} dismissible={!busy}
      subtitle={t('Its runs receive the value without asking you again. You may be asked for your password, and you can take it back at any time.')}
      footer={(
        <>
          {problem && <span className="text-dim">{t(problem)}</span>}
          {!problem && !current && !previewError && <span className="text-dim" role="status">{t('Working out what this would do...')}</span>}
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void give()} disabled={!ready || busy}>{busy ? t('Working...') : warnings.length > 0 ? t('I understand, give it') : t('Give it')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-stack">
        <label className="form-field">
          <span>{t('Secret')}</span>
          <select value={draft.secretId} onChange={(event) => change({ secretId: event.target.value, registryIds: [], harborId: '' })} disabled={busy || !secrets}>
            <option value="">{secrets ? t('Choose a secret') : t('Loading...')}</option>
            {secrets?.map((row) => <option key={row.id} value={row.id}>{row.name}</option>)}
          </select>
          {secrets?.length === 0 && <span className="text-dim">{t('The vault has nothing to give yet.')} <Link to={VAULT_PATH} onClick={onClose}>{t('Open the vault')}</Link></span>}
        </label>
        {!employee && (
          <fieldset className="form-fieldset" disabled={busy}>
            <legend>{t('Who receives it')}</legend>
            <label className="checkbox-row"><input type="radio" name={`${id}-who`} checked={forEmployee} onChange={() => change({ grantee: 'Employee' })} /> <span>{t('An employee, in its missions and conversations')}</span></label>
            <label className="checkbox-row"><input type="radio" name={`${id}-who`} checked={!forEmployee} onChange={() => change({ grantee: 'WorkflowProfile', deliveryMode: draft.deliveryMode === 'Brokered' ? 'EnvironmentVariable' : draft.deliveryMode })} /> <span>{t('Checks that a person starts with a workflow profile')}</span></label>
            {forEmployee ? (
              <select aria-label={t('Employee')} value={draft.employeeId} onChange={(event) => change({ employeeId: event.target.value, toolServerId: '' })}>
                <option value="">{t('Choose an employee')}</option>
                {employees.map((row) => <option key={row.id} value={row.id}>{row.name}</option>)}
              </select>
            ) : (
              <select aria-label={t('Workflow profile')} value={draft.workflowProfileId} onChange={(event) => change({ workflowProfileId: event.target.value })}>
                <option value="">{t('Choose a workflow profile')}</option>
                {profiles.map((row) => <option key={row.id} value={row.id}>{row.name}</option>)}
              </select>
            )}
          </fieldset>
        )}
        <fieldset className="form-fieldset" disabled={busy}>
          <legend>{t('Where')}</legend>
          <label className="checkbox-row"><input type="radio" name={`${id}-where`} checked={!draft.anyVessel} onChange={() => change({ anyVessel: false })} /> <span>{t('Only for the vessels I choose')}</span></label>
          <label className="checkbox-row"><input type="radio" name={`${id}-where`} checked={draft.anyVessel} onChange={() => change({ anyVessel: true })} /> <span>{t('For every vessel, also ones added later')}</span></label>
          {!draft.anyVessel && <ChoiceList legend={t('Vessels')} choices={vessels} selected={draft.vesselIds} onChange={(vesselIds) => change({ vesselIds })} empty={t('There are no vessels.')} />}
          {forEmployee && (secret?.kind === 'RegistryKey' || draft.registryIds.length > 0) && (
            <ChoiceList legend={t('Only to publish to')} choices={registries} selected={draft.registryIds} onChange={(next) => change({ registryIds: next })} empty={t('There are no registries yet. Add one under Delivery, Registries.')} />
          )}
        </fieldset>
        {!draft.toolServerId && (
          <fieldset className="form-fieldset" disabled={busy}>
            <legend>{t('How the run gets it')}</legend>
            {DELIVERY_MODES.filter((mode) => mode !== 'Brokered' || (forEmployee && secret?.kind === 'RegistryKey' && !secret.harborId)).map((mode) => (
              <label key={mode} className="checkbox-row"><input type="radio" name={`${id}-how`} checked={draft.deliveryMode === mode} onChange={() => change({ deliveryMode: mode, harborId: mode === 'Brokered' ? '' : draft.harborId })} /> <span><strong>{t(DELIVERY_TEXT[mode].name)}</strong> <span className="text-dim">{t(DELIVERY_TEXT[mode].detail)}</span></span></label>
            ))}
            {draft.deliveryMode !== 'Brokered' && <label className="form-field"><span>{t('Name of the variable')}</span><input type="text" className="mono" value={draft.variableName} onChange={(event) => { setTouched(true); change({ variableName: event.target.value }); }} spellCheck={false} /></label>}
          </fieldset>
        )}
        <details>
          <summary>{t('More choices')}</summary>
          <div className="form-stack">
            {forEmployee && tools.length > 0 && (
              <label className="form-field">
                <span>{t('Give it to a tool server instead')}</span>
                <select value={draft.toolServerId} onChange={(event) => change({ toolServerId: event.target.value })} disabled={busy}>
                  <option value="">{t('No, to the runs of the employee')}</option>
                  {tools.map((tool) => <option key={tool.toolServerId} value={tool.toolServerId}>{tool.toolServerName}</option>)}
                </select>
              </label>
            )}
            {secret?.location === 'Admiral' && draft.deliveryMode !== 'Brokered' && harbors.length > 0 && (
              <label className="form-field">
                <span>{t('Also for runs on another computer')}</span>
                <select value={draft.harborId} onChange={(event) => change({ harborId: event.target.value })} disabled={busy}>
                  <option value="">{t('No, only on the Admiral\'s computer')}</option>
                  {harbors.map((harbor) => <option key={harbor.id} value={harbor.id}>{harbor.name}</option>)}
                </select>
              </label>
            )}
            {secret?.harborId && <p className="text-dim">{t('Only runs on {{harbor}} receive it.', { harbor: harborName(secret.harborId) })}</p>}
            {forEmployee && <ChoiceList legend={t('Only for these duties (none chosen: every duty)')} choices={DUTIES.map((duty) => ({ id: duty, name: dutyName(duty, t) }))} selected={draft.duties} onChange={(duties) => change({ duties })} empty="" />}
            <label className="form-field">
              <span>{t('What the key itself can reach (optional)')}</span>
              <input type="text" value={draft.keyReach} onChange={(event) => change({ keyReach: event.target.value })} disabled={busy} maxLength={500} placeholder={t('For example: push to Acme.Widgets only')} aria-describedby={`${id}-reach`} />
              <span id={`${id}-reach`} className="text-dim">{t('Armada cannot read this from the key. Whoever has the key can do all of it.')}</span>
            </label>
            <label className="form-field"><span>{t('Ends (optional)')}</span><input type="date" value={draft.expires} onChange={(event) => change({ expires: event.target.value })} disabled={busy} /></label>
            {forEmployee && <label className="checkbox-row"><input type="checkbox" checked={draft.delegable} onChange={(event) => change({ delegable: event.target.checked })} disabled={busy} /> <span>{t('It may pass this on to employees of its team')}</span></label>}
          </div>
        </details>
      </div>
      <div className="grant-dialog-effect" role="status">
        {previewError && <div className="alert alert-error">{previewError}</div>}
        {current?.refusal && <div className="alert alert-error"><strong>{t('This would be refused.')}</strong> {current.refusal}</div>}
        {current && !current.refusal && (
          <>
            {warnings.length > 0 && <div className="alert alert-warning"><strong>{t('Know this first')}</strong><ul>{warnings.map((warning) => <li key={warning}>{warning}</li>)}</ul></div>}
            <p><strong>{name ?? t('Who receives it')}:</strong> {grantEffectText(t, current)}</p>
            {receiving.length > 0 && (
              <ul>{receiving.slice(0, RUNS_SHOWN).map((run) => <li key={run.missionId}><Link to={`/missions/${encodeURIComponent(run.missionId)}`} target="_blank" rel="noreferrer">{run.title}</Link> <span className="text-dim">{run.vesselName}</span></li>)}
                {receiving.length > RUNS_SHOWN && <li className="text-dim">{t('and {{count}} more', { count: receiving.length - RUNS_SHOWN })}</li>}</ul>
            )}
            {runs.length > receiving.length && (
              <details><summary>{t('{count, plural, one {# open mission of this employee does not receive it} other {# open missions of this employee do not receive it}}', { count: runs.length - receiving.length })}</summary>
                <ul>{runs.filter((run) => run.withheld).map((run) => <li key={run.missionId}>{run.title}: <span className="text-dim">{run.withheld ? t(WITHHELD_TEXT[run.withheld] ?? run.message ?? '') : ''}</span></li>)}</ul>
              </details>
            )}
            {current.containment && <div className="alert alert-info" role="note"><strong>{t('What protects the value')}</strong> {containmentText(t, current.containment)}</div>}
          </>
        )}
      </div>
    </DialogShell>
  );
}
