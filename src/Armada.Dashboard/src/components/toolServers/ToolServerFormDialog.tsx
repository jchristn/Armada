import { useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateSecrets, listHarbors, registerToolServer, updateToolServer } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Harbor, Secret, ToolServer, ToolServerEffectClass, ToolServerTransport } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import {
  ADMIRAL_HOST, TOOL_SERVER_EFFECT_HELP_TEXT, TOOL_SERVER_EFFECT_TEXT, TOOL_SERVER_EFFECTS, TOOL_SERVER_TRANSPORT_TEXT, TOOL_SERVER_TRANSPORTS,
  toolServerDraft, toolServerDraftError, toolServerNameError, toolServerRequest, type ToolServerDraft,
} from '../../lib/toolServers';
import DialogShell from '../shared/DialogShell';
import './ToolServers.css';

interface ToolServerFormDialogProps {
  /** The stored server, when one is changed. */
  server?: ToolServer;
  onClose: () => void;
  onSaved: (server: ToolServer) => void;
}

/** Register a tool server or change one. A secret is chosen from the vault, never typed here. */
export default function ToolServerFormDialog({ server, onClose, onSaved }: ToolServerFormDialogProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<ToolServerDraft>(() => toolServerDraft(server));
  const [secrets, setSecrets] = useState<Secret[] | null>(null);
  const [harbors, setHarbors] = useState<Harbor[]>([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const change = (part: Partial<ToolServerDraft>) => setDraft((current) => ({ ...current, ...part }));
  const nameProblem = draft.name ? toolServerNameError(draft.name) : null;
  const problem = toolServerDraftError(draft);
  const stdio = draft.transport === 'Stdio';
  const machines = [{ id: ADMIRAL_HOST, name: t('The Admiral\'s machine') }, ...harbors.map((harbor) => ({ id: harbor.id, name: harbor.name }))];

  useEffect(() => {
    listAll(enumerateSecrets).then((page) => setSecrets(page.objects)).catch(() => setSecrets([]));
    listHarbors().then(setHarbors).catch(() => undefined);
  }, []);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (problem) return;
    try {
      setBusy(true);
      setError('');
      const request = toolServerRequest(draft);
      onSaved(server ? await updateToolServer(server.id, request) : await registerToolServer(request));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The tool server could not be saved.')));
      setBusy(false);
    }
  }

  function setSecret(index: number, part: Partial<ToolServerDraft['secrets'][number]>) {
    change({ secrets: draft.secrets.map((entry, at) => (at === index ? { ...entry, ...part } : entry)) });
  }

  return (
    <DialogShell open size="lg" title={server ? t('Edit {{name}}', { name: server.name }) : t('Add a tool server')} onClose={onClose} dismissible={!busy}
      subtitle={t('A program that gives employees more tools, over MCP. Nobody has it until you give it to an employee.')}
      footer={(
        <>
          {problem && <span className="text-dim">{t(problem)}</span>}
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="tool-server-form" className="btn btn-primary" disabled={!!problem || busy}>{busy ? t('Saving...') : t('Save')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="tool-server-form" className="form-stack" onSubmit={(event) => void submit(event)} autoComplete="off">
        <label className="form-field">
          <span>{t('Name')}</span>
          <input type="text" value={draft.name} onChange={(event) => change({ name: event.target.value })} disabled={busy} required aria-invalid={!!nameProblem} aria-describedby="tool-server-name-help" />
          <span id="tool-server-name-help" className={nameProblem ? 'form-error' : 'text-dim'}>{nameProblem ? t(nameProblem) : t('Agents see its tools under this name.')}</span>
        </label>
        <label className="form-field"><span>{t('Description (optional)')}</span><input type="text" value={draft.description} onChange={(event) => change({ description: event.target.value })} disabled={busy} /></label>
        <label className="form-field">
          <span>{t('What it is')}</span>
          <select value={draft.transport} onChange={(event) => change({ transport: event.target.value as ToolServerTransport })} disabled={busy}>{TOOL_SERVER_TRANSPORTS.map((option) => <option key={option} value={option}>{t(TOOL_SERVER_TRANSPORT_TEXT[option])}</option>)}</select>
        </label>
        {stdio ? (
          <>
            <label className="form-field">
              <span>{t('Command')}</span>
              <input type="text" className="mono" value={draft.command} onChange={(event) => change({ command: event.target.value })} disabled={busy} required aria-describedby="tool-server-command-help" />
              <span id="tool-server-command-help" className="text-dim">{t('It runs with the same rights as the agent. Add only a program you would run yourself on that machine.')}</span>
            </label>
            <label className="form-field"><span>{t('Arguments, one in each line (optional)')}</span><textarea rows={3} className="mono" value={draft.argumentsText} onChange={(event) => change({ argumentsText: event.target.value })} disabled={busy} spellCheck={false} /></label>
          </>
        ) : (
          <label className="form-field"><span>{t('Address')}</span><input type="url" className="mono" placeholder="https://" value={draft.url} onChange={(event) => change({ url: event.target.value })} disabled={busy} required /></label>
        )}
        <fieldset className="form-fieldset tool-server-effects" disabled={busy}>
          <legend>{t('What its tools do')}</legend>
          {TOOL_SERVER_EFFECTS.map((effect: ToolServerEffectClass) => (
            <label key={effect} className="checkbox-row"><input type="radio" name="tool-server-effect" checked={draft.effectClass === effect} onChange={() => change({ effectClass: effect })} /> <span><strong>{t(TOOL_SERVER_EFFECT_TEXT[effect])}</strong> <span className="text-dim">{t(TOOL_SERVER_EFFECT_HELP_TEXT[effect])}</span></span></label>
          ))}
          <span className="text-dim">{t('Armada believes what you choose and does not check it. When unsure, choose the stronger one.')}</span>
        </fieldset>
        <fieldset className="form-fieldset" disabled={busy}>
          <legend>{t('Where it may run')}</legend>
          {machines.map((machine) => (
            <label key={machine.id} className="checkbox-row"><input type="checkbox" checked={draft.hosts.includes(machine.id)} onChange={(event) => change({ hosts: event.target.checked ? [...draft.hosts, machine.id] : draft.hosts.filter((host) => host !== machine.id) })} /> {machine.name}</label>
          ))}
        </fieldset>
        <label className="form-field">
          <span>{t('Tools runs may use, one in each line (optional)')}</span>
          <textarea rows={3} className="mono" value={draft.allowedToolsText} onChange={(event) => change({ allowedToolsText: event.target.value })} disabled={busy} spellCheck={false} aria-describedby="tool-server-tools-help" />
          <span id="tool-server-tools-help" className="text-dim">{t('Empty allows every tool it has.')}</span>
        </label>
        <div className="form-field" role="group" aria-label={stdio ? t('Environment variables from the vault') : t('Headers from the vault')}>
          <span>{stdio ? t('Environment variables from the vault') : t('Headers from the vault')}</span>
          {draft.secrets.length > 0 && <p className="alert alert-warning" role="note">{t('This release uses a secret only to test the server. A run does not get it, so a server that needs one is left out of every run.')}</p>}
          {draft.secrets.map((entry, index) => (
            <div key={index} className="tool-server-secret">
              <label className="form-field"><span>{t('Name')}</span><input type="text" className="mono" value={entry.name} onChange={(event) => setSecret(index, { name: event.target.value })} disabled={busy} /></label>
              <label className="form-field"><span>{t('Secret')}</span>
                <select value={entry.secret} onChange={(event) => setSecret(index, { secret: event.target.value })} disabled={busy}>
                  <option value="">{secrets === null ? t('Loading...') : t('Choose a secret')}</option>
                  {entry.secret && secrets && !secrets.some((secret) => secret.id === entry.secret) && <option value={entry.secret}>{entry.secret}</option>}
                  {secrets?.map((secret) => <option key={secret.id} value={secret.id}>{secret.name}</option>)}
                </select>
              </label>
              <button type="button" className="btn btn-sm" onClick={() => change({ secrets: draft.secrets.filter((_, at) => at !== index) })} disabled={busy} aria-label={t('Remove {{name}}', { name: entry.name || String(index + 1) })}>{t('Remove')}</button>
            </div>
          ))}
          <div><button type="button" className="btn btn-sm" onClick={() => change({ secrets: [...draft.secrets, { name: '', secret: '' }] })} disabled={busy}>{t('Add one')}</button>{secrets?.length === 0 && <span className="text-dim"> {t('The vault is empty.')} <Link to="/server?tab=vault">{t('Open the vault')}</Link></span>}</div>
        </div>
      </form>
    </DialogShell>
  );
}
