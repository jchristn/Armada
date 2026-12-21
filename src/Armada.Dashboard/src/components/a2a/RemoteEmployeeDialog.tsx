import { useEffect, useState, type FormEvent } from 'react';
import { addRemoteEmployee, apiErrorMessage, enumerateSecrets } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Duty, Employee, RemoteEmployee, RemoteProtocol, Secret } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { dutyDescription, dutyName, toggleDuty } from '../../lib/duties';
import { employeeLabel, listWorkingEmployees } from '../../lib/employees';
import { REMOTE_DUTIES } from '../../lib/remoteAgents';
import DialogShell from '../shared/DialogShell';
import OutsideCardView from './OutsideCardView';

/** Hire an agent outside Armada. After it is added, the card that was fetched is shown, with what its signature proves. */
export default function RemoteEmployeeDialog({ onClose, onAdded, onOpen }: { onClose: () => void; onAdded: (remote: RemoteEmployee) => void; onOpen: (employee: Employee) => void }) {
  const { t } = useLocale();
  const [protocol, setProtocol] = useState<RemoteProtocol>('A2A');
  const [endpoint, setEndpoint] = useState('');
  const [mcpTool, setMcpTool] = useState('');
  const [name, setName] = useState('');
  const [duties, setDuties] = useState<Duty[]>([]);
  const [managerId, setManagerId] = useState('');
  const [secretId, setSecretId] = useState('');
  const [managers, setManagers] = useState<Employee[]>([]);
  const [secrets, setSecrets] = useState<Secret[]>([]);
  const [added, setAdded] = useState<RemoteEmployee | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  useEffect(() => {
    let active = true;
    listWorkingEmployees().then((all) => { if (active) setManagers(all.filter((employee) => employee.duties.includes('Manage') || employee.hasOffice)); }).catch(() => undefined);
    listAll(enumerateSecrets).then((page) => { if (active) setSecrets(page.objects); }).catch(() => undefined);
    return () => { active = false; };
  }, []);

  const ready = /^https?:\/\/\S+$/i.test(endpoint.trim()) && duties.length > 0 && (protocol === 'A2A' || (!!mcpTool.trim() && !!name.trim()));
  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!ready) return;
    try {
      setBusy(true);
      setError('');
      const remote = await addRemoteEmployee({
        protocol, endpoint: endpoint.trim(), duties, name: name.trim() || null, mcpTool: protocol === 'Mcp' ? mcpTool.trim() : null,
        credentialSecretId: secretId || null, parentEmployeeId: managerId || null,
      });
      setAdded(remote);
      onAdded(remote);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The remote employee could not be added.')));
    } finally {
      setBusy(false);
    }
  }

  if (added) {
    return (
      <DialogShell open title={t('{{name}} is added', { name: added.employee.name })} subtitle={t('Check that this is the agent you meant. If it is not, retire the employee on its page.')} onClose={onClose}
        footer={(
          <>
            <button type="button" className="btn" onClick={onClose}>{t('Done')}</button>
            <button type="button" className="btn btn-primary" onClick={() => onOpen(added.employee)}>{t('Open the employee')}</button>
          </>
        )}>
        <OutsideCardView agent={added.agent} />
      </DialogShell>
    );
  }

  return (
    <DialogShell open title={t('Add a remote employee')} onClose={onClose} dismissible={!busy}
      subtitle={t('An agent that runs outside Armada and takes work like any other employee.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="remote-employee-form" className="btn btn-primary" disabled={!ready || busy}>{busy ? t('Reading its card...') : t('Add')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="remote-employee-form" className="form-stack" onSubmit={(event) => void submit(event)}>
        <label className="form-field">
          <span>{t('Address of the agent')}</span>
          <input type="url" value={endpoint} onChange={(event) => setEndpoint(event.target.value)} placeholder="https://agent.example.com" required disabled={busy} />
          <span className="text-dim">{t('Whoever runs the agent gives you this address. Armada reads its Agent Card from there.')}</span>
        </label>
        <label className="form-field">
          <span>{t('How it is reached')}</span>
          <select value={protocol} onChange={(event) => setProtocol(event.target.value as RemoteProtocol)} disabled={busy}>
            <option value="A2A">{t('A2A, with an Agent Card')}</option>
            <option value="Mcp">{t('MCP, with one tool')}</option>
          </select>
        </label>
        {protocol === 'Mcp' && <label className="form-field"><span>{t('Tool to call')}</span><input type="text" value={mcpTool} onChange={(event) => setMcpTool(event.target.value)} required disabled={busy} /></label>}
        <label className="form-field"><span>{protocol === 'A2A' ? t('Name (empty: the name on its card)') : t('Name')}</span><input type="text" value={name} onChange={(event) => setName(event.target.value)} disabled={busy} /></label>
        <fieldset className="form-fieldset duty-picker" disabled={busy}>
          <legend>{t('Duties')}</legend>
          <p className="text-dim form-help">{t('The work Armada may give it. It cannot build, test, manage or talk with people, because it runs outside Armada.')}</p>
          <ul className="duty-picker-list">
            {REMOTE_DUTIES.map((duty) => (
              <li key={duty} className="duty-picker-row">
                <input id={`remote-duty-${duty}`} type="checkbox" checked={duties.includes(duty)} onChange={() => setDuties(toggleDuty(duties, duty))} aria-describedby={`remote-duty-${duty}-text`} />
                <div className="duty-picker-text">
                  <label htmlFor={`remote-duty-${duty}`}>{dutyName(duty, t)}</label>
                  <span id={`remote-duty-${duty}-text`} className="text-dim">{t(dutyDescription(duty))}</span>
                </div>
              </li>
            ))}
          </ul>
        </fieldset>
        <label className="form-field">
          <span>{t('Manager')}</span>
          <select value={managerId} onChange={(event) => setManagerId(event.target.value)} disabled={busy}>
            <option value="">{t('No manager: it answers to a person')}</option>
            {managers.map((manager) => <option key={manager.id} value={manager.id}>{employeeLabel(manager)}</option>)}
          </select>
        </label>
        <label className="form-field">
          <span>{t('Credential for the agent')}</span>
          <select value={secretId} onChange={(event) => setSecretId(event.target.value)} disabled={busy}>
            <option value="">{t('None, it asks for none')}</option>
            {secrets.filter((secret) => secret.kind !== 'SigningKey' && secret.kind !== 'PeerCredential').map((secret) => <option key={secret.id} value={secret.id}>{secret.name}</option>)}
          </select>
          <span className="text-dim">{t('A secret in the vault that Armada sends only to this agent. An administrator adds secrets in Settings > Security > Vault.')}</span>
        </label>
      </form>
    </DialogShell>
  );
}
