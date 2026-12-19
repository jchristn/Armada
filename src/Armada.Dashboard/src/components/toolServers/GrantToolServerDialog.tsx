import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateToolServers, grantToolServer } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { ToolServer } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { grantNotes, TOOL_SERVER_EFFECT_HELP_TEXT, TOOL_SERVERS_PATH } from '../../lib/toolServers';
import DialogShell from '../shared/DialogShell';
import './ToolServers.css';

interface GrantToolServerDialogProps {
  employee: { id: string; name: string };
  /** Ids of the servers it already has. */
  granted: readonly string[];
  onClose: () => void;
  onGranted: (server: ToolServer) => void;
}

/** Give an employee a tool server. Before it is given, the dialog says in which runs it is refused and what else can go wrong. */
export default function GrantToolServerDialog({ employee, granted, onClose, onGranted }: GrantToolServerDialogProps) {
  const { t } = useLocale();
  const [servers, setServers] = useState<ToolServer[] | null>(null);
  const [chosenId, setChosenId] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => { listAll(enumerateToolServers).then((page) => setServers(page.objects.filter((server) => !granted.includes(server.id)))).catch((err: unknown) => setError(apiErrorMessage(err, t('The tool servers could not be read.')))); }, [granted, t]);
  const chosen = servers?.find((server) => server.id === chosenId) ?? null;
  const notes = chosen ? grantNotes(chosen) : [];

  async function give() {
    if (!chosen) return;
    try {
      setBusy(true);
      setError('');
      await grantToolServer(employee.id, chosen.id);
      onGranted(chosen);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The tool server could not be given.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={t('Give {{name}} a tool server', { name: employee.name })} onClose={onClose} dismissible={!busy}
      subtitle={t('Its next run starts with it. A run under way does not change.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void give()} disabled={!chosen || busy}>{busy ? t('Saving...') : notes.length > 0 ? t('I understand, give it') : t('Give it')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {servers?.length === 0 && <p>{granted.length > 0 ? t('It has every tool server there is.') : t('There are no tool servers yet.')} <Link to={TOOL_SERVERS_PATH}>{t('Open Tool Servers')}</Link></p>}
      {(servers === null || servers.length > 0) && !(servers === null && error) && (
        <label className="form-field">
          <span>{t('Tool server')}</span>
          <select value={chosenId} onChange={(event) => setChosenId(event.target.value)} disabled={busy || !servers}>
            <option value="">{servers ? t('Choose a tool server') : t('Loading...')}</option>
            {servers?.map((server) => <option key={server.id} value={server.id}>{server.name}</option>)}
          </select>
        </label>
      )}
      <div role="status">
        {chosen?.description && <p className="text-dim">{chosen.description}</p>}
        {chosen && <p>{t(TOOL_SERVER_EFFECT_HELP_TEXT[chosen.effectClass] ?? '')}</p>}
        {notes.length > 0 && <div className="alert alert-warning"><ul className="tool-server-notes">{notes.map((note) => <li key={note}>{t(note)}</li>)}</ul></div>}
      </div>
    </DialogShell>
  );
}
