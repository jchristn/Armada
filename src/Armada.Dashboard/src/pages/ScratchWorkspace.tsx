import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, getScratchFile, getScratchWorkspace, listScratchDirectory, saveScratchFile, searchScratchWorkspace } from 'armada-ai-client';
import type { ScratchWorkspace as Scratch, WorkspaceFileResponse, WorkspaceSearchResult, WorkspaceTreeEntry } from 'armada-ai-client/types/models';
import EmployeeRef from '../components/employees/EmployeeRef';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import JsonViewer from '../components/shared/JsonViewer';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import WorkspaceTree from '../components/workspace/WorkspaceTree';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { formatBytes } from '../lib/format';
import { useEmployeeNames } from '../lib/useEmployeeNames';
import { SCRATCH_KIND_TEXT } from '../lib/workspaceKinds';

import '../components/artifacts/Artifacts.css';

const WORKSPACE_PATH = '/vessels?tab=workspace';

/** The files of a scratch directory, in the same browser as a vessel's. Its owner and administrators can edit a text file. */
export default function ScratchWorkspace() {
  const { t, formatDateTime } = useLocale();
  const { id = '' } = useParams();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const [scratch, setScratch] = useState<Scratch | null>(null);
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [entries, setEntries] = useState<Record<string, WorkspaceTreeEntry[]>>({});
  const [expanded, setExpanded] = useState<Record<string, boolean>>({});
  const [loadingPaths, setLoadingPaths] = useState<string[]>([]);
  const [file, setFile] = useState<WorkspaceFileResponse | null>(null);
  const [draft, setDraft] = useState('');
  const [opening, setOpening] = useState<string | null>(null);
  const [leaving, setLeaving] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [query, setQuery] = useState('');
  const [found, setFound] = useState<WorkspaceSearchResult | null>(null);
  const [metadata, setMetadata] = useState<WorkspaceTreeEntry | null>(null);
  const [error, setError] = useState('');
  const latest = useRef(0);

  const readDirectory = useCallback(async (path: string) => {
    setLoadingPaths((current) => [...current, path]);
    try {
      const tree = await listScratchDirectory(id, path || undefined);
      setEntries((current) => ({ ...current, [path]: tree.entries }));
      setError('');
      return true;
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The folder could not be read.')));
      return false;
    } finally {
      setLoadingPaths((current) => current.filter((entry) => entry !== path));
    }
  }, [id, t]);

  const load = useCallback(async () => {
    try {
      const read = await getScratchWorkspace(id);
      setScratch(read);
      setProblem(null);
      if (read.status === 'Ready') await readDirectory('');
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The scratch directory could not be read.')));
    }
  }, [id, readDirectory, t]);
  useEffect(() => { setScratch(null); setEntries({}); setExpanded({}); setFile(null); setFound(null); void load(); }, [load]);
  const employeeName = useEmployeeNames(scratch ? [scratch.employeeId] : []);

  const dirty = !!file && draft !== file.content;
  const canEdit = isAdmin || isTenantAdmin || (!!scratch?.userId && scratch.userId === user?.user?.id);

  async function open(path: string) {
    const request = ++latest.current;
    setLeaving(null);
    setOpening(path);
    try {
      const read = await getScratchFile(id, path);
      if (request !== latest.current) return;
      setFile(read);
      setDraft(read.content);
      setError('');
    } catch (err: unknown) {
      if (request === latest.current) setError(apiErrorMessage(err, t('The file could not be read.')));
    } finally {
      if (request === latest.current) setOpening(null);
    }
  }
  const choose = (path: string) => { if (dirty && path !== file?.path) setLeaving(path); else void open(path); };

  async function toggle(path: string) {
    if (expanded[path]) { setExpanded((current) => ({ ...current, [path]: false })); return; }
    if (entries[path] || await readDirectory(path)) setExpanded((current) => ({ ...current, [path]: true }));
  }

  async function save() {
    if (!file) return;
    try {
      setSaving(true);
      const result = await saveScratchFile(id, { path: file.path, content: draft, expectedHash: file.contentHash });
      setFile({ ...file, content: draft, contentHash: result.contentHash, sizeBytes: result.sizeBytes, lastWriteUtc: result.lastWriteUtc });
      setError('');
      pushToast('success', t('{{name}} is saved.', { name: file.name }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The file could not be saved.')));
    } finally {
      setSaving(false);
    }
  }

  async function search(event: FormEvent) {
    event.preventDefault();
    if (!query.trim()) { setFound(null); return; }
    try {
      setFound(await searchScratchWorkspace(id, query.trim(), 100));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The files could not be searched.')));
    }
  }

  const breadcrumb = [{ label: t('Workspace'), to: WORKSPACE_PATH }, { label: t('Scratch directory') }];
  if (!scratch) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Scratch directory')} />
        {problem === 'missing' ? <EmptyState title={t('Scratch directory not found.')} actions={<Link className="btn btn-primary" to={WORKSPACE_PATH}>{t('Open Workspace')}</Link>}>{t('It does not exist, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  const root = entries[''];
  return (
    <div className="workspace-page">
      <PageHeader breadcrumb={breadcrumb} title={t('Scratch directory')} subtitle={t('Files of work that has no repository.')}
        actions={scratch.status === 'Ready' && <button type="button" className="btn btn-sm" onClick={() => { setEntries({}); setExpanded({}); void load(); }}>{t('Refresh')}</button>} />
      <div className="card artifact-card">
        <dl className="approval-facts">
          {scratch.missionId && <div><dt>{t('Mission')}</dt><dd><Link to={`/missions/${encodeURIComponent(scratch.missionId)}`}>{scratch.missionId}</Link></dd></div>}
          {scratch.employeeId && <div><dt>{t('Employee')}</dt><dd><EmployeeRef name={employeeName(scratch.employeeId) ?? scratch.employeeId} id={scratch.employeeId} /></dd></div>}
          <div><dt>{t('Whose')}</dt><dd>{t(SCRATCH_KIND_TEXT[scratch.kind] ?? scratch.kind)}</dd></div>
          {scratch.measuredUtc && <div><dt>{t('Size')}</dt><dd>{t('{{used}} of {{limit}}', { used: formatBytes(scratch.bytesUsed), limit: formatBytes(scratch.maxBytes) })}</dd></div>}
          {scratch.expiresUtc && <div><dt>{t('Kept until')}</dt><dd>{formatDateTime(scratch.expiresUtc)}</dd></div>}
        </dl>
        {scratch.note && <p className="text-dim">{scratch.note}</p>}
      </div>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      {scratch.status !== 'Ready' ? <EmptyState title={scratch.status === 'Cleaned' ? t('The files are removed.') : scratch.status === 'Failed' ? t('The directory could not be made.') : t('The directory is not made yet.')}>{scratch.status === 'Cleaned' ? t('What was stored as an artifact is on the mission\'s page.') : scratch.status === 'Pending' ? t('Armada makes it when the mission starts.') : undefined}</EmptyState> : (
        <div className="workspace-shell">
          <aside className="workspace-pane workspace-pane-left">
            <div className="workspace-pane-header"><h3>{t('Files')}</h3></div>
            <form role="search" onSubmit={(event) => void search(event)} className="scratch-search"><input type="search" value={query} onChange={(event) => { setQuery(event.target.value); if (!event.target.value) setFound(null); }} placeholder={t('Find text in the files')} aria-label={t('Find text in the files')} /></form>
            {found ? (
              <ul className="artifact-list" aria-label={t('Matches')}>
                {found.matches.length === 0 && <li className="text-dim">{t('Nothing found.')}</li>}
                {found.matches.map((match) => <li key={`${match.path}-${match.lineNumber}`}><button type="button" className="workspace-tree-entry" onClick={() => choose(match.path)}><span data-i18n-skip="true">{match.path}:{match.lineNumber}</span></button></li>)}
              </ul>
            ) : !root ? (error ? <button type="button" className="btn btn-sm" onClick={() => void load()}>{t('Retry')}</button> : <LoadingState />) : root.length === 0 ? <p className="text-dim">{t('The directory is empty.')}</p>
              : <WorkspaceTree entriesByDirectory={entries} expandedPaths={expanded} activePath={file?.path ?? null} selectedPaths={[]} loadingDirectories={loadingPaths} onToggleDirectory={(path) => void toggle(path)} onOpenFile={choose} onViewMetadata={setMetadata} />}
          </aside>
          <section className="workspace-pane workspace-pane-center" aria-busy={opening !== null}>
            <div className="workspace-editor-shell">
              {opening && !file ? <LoadingState /> : !file ? <div className="workspace-empty-state"><h3>{t('Open a file to begin')}</h3><p className="text-muted">{t('Choose a file on the left to read it.')}</p></div> : (
                <>
                  <div className="workspace-editor-header">
                    <div className="workspace-editor-path" title={file.path}>{file.path}</div>
                    {canEdit && file.isEditable && <div className="workspace-mini-actions workspace-editor-actions"><button type="button" className="btn btn-sm btn-primary" onClick={() => void save()} disabled={!dirty || saving}>{saving ? t('Saving...') : t('Save')}</button></div>}
                  </div>
                  {file.isBinary ? <p className="text-dim">{t('This file is not text, so it cannot be shown here.')}</p> : (
                    <>
                      {(file.isLarge || file.previewTruncated) && <p className="alert alert-warning">{t('This file is large. Only its beginning is shown.')}</p>}
                      <textarea className="workspace-editor-input scratch-editor" data-i18n-skip="true" aria-label={file.path} value={draft} readOnly={!canEdit || !file.isEditable} onChange={(event) => setDraft(event.target.value)} spellCheck={false} wrap="off" />
                    </>
                  )}
                </>
              )}
            </div>
          </section>
        </div>
      )}
      <JsonViewer open={metadata !== null} title={metadata?.name ?? ''} data={metadata} onClose={() => setMetadata(null)} />
      <ConfirmDialog open={leaving !== null} title={t('Leave without saving?')} message={t('Your changes to {{name}} are lost.', { name: file?.name ?? '' })} confirmLabel={t('Leave')} danger onConfirm={() => { if (leaving) void open(leaving); }} onCancel={() => setLeaving(null)} />
    </div>
  );
}
