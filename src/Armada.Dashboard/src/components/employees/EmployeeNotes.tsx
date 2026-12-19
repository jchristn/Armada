import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, createEmployeeNote, deleteEmployeeNote, getEmployee, listEmployeeMemory, updateEmployeeNote } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, Memory, MemoryScope, PageParams } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { NOTE_SCOPE_TEXT, noteAuthorText, noteBody, noteForm, TRUSTED_TEXT, UNTRUSTED_TEXT, type NoteForm } from '../../lib/employeeNotes';
import { lineageHref } from '../../lib/lineages';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import { useServerTable } from '../../lib/useServerTable';
import { useUserNames } from '../../lib/useUserNames';
import ActionMenu from '../shared/ActionMenu';
import ConfirmDialog from '../shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import DialogShell from '../shared/DialogShell';
import ErrorModal from '../shared/ErrorModal';
import { ErrorState } from '../shared/StateBlocks';
import EmployeeRef from './EmployeeRef';

/** The ids of the managers of an employee, the nearest first. */
async function managersOf(employee: Employee): Promise<string[]> {
  const ids: string[] = [];
  let next: string | null = employee.parentEmployeeId ?? null;
  while (next && !ids.includes(next)) {
    ids.push(next);
    next = (await getEmployee(next).catch(() => null))?.parentEmployeeId ?? null;
  }
  return ids;
}

/**
 * The pinned notes that its prompts hold, in their order: its own, the team notes of its managers from the nearest up, and
 * those of its organization. It can also look up the notes of its reports, but they are not put in front of it.
 */
export function inFront(notes: readonly Memory[], employeeId: string, managers: readonly string[]): Memory[] {
  const rank = (note: Memory) => {
    if (!note.employeeId || note.employeeId === employeeId) return 0;
    const manager = managers.indexOf(note.employeeId);
    if (manager < 0 || note.memoryScope === 'Employee') return -1;
    return note.memoryScope === 'Organization' ? managers.length + 1 : manager + 1;
  };
  return notes.map((note) => ({ note, at: rank(note) })).filter((entry) => entry.at >= 0).sort((a, b) => a.at - b.at).map((entry) => entry.note);
}

const SCOPES: MemoryScope[] = ['Employee', 'Team', 'Organization'];

/** Whether what a note says can be taken at its word. */
function TrustTag({ note }: { note: Memory }) {
  const { t } = useLocale();
  return <span className={`tag ${note.fromUntrusted ? 'untrusted' : 'trusted'}`} title={t(note.fromUntrusted ? UNTRUSTED_TEXT : TRUSTED_TEXT)}>{note.fromUntrusted ? t('Not trusted') : t('Trusted')}</span>;
}

function NoteDialog({ employee, note, onClose, onSaved }: { employee: Employee; note: Memory | null; onClose: () => void; onSaved: () => void }) {
  const { t } = useLocale();
  const [form, setForm] = useState<NoteForm>(() => noteForm(note));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const set = (patch: Partial<NoteForm>) => setForm({ ...form, ...patch });
  // Only the top of an organization holds the notes of the whole organization.
  const scopes = SCOPES.filter((scope) => scope !== 'Organization' || !employee.parentEmployeeId);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!form.content.trim()) return;
    try {
      setBusy(true);
      setError('');
      if (note) await updateEmployeeNote(note.employeeId ?? employee.id, note.id, { ...noteBody(form, note), expectedVersion: note.version });
      else await createEmployeeNote(employee.id, noteBody(form, null));
      onSaved();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The note could not be saved.')));
      setBusy(false);
    }
  }
  return (
    <DialogShell open title={note ? t('Edit note') : t('New note for {{name}}', { name: employee.name })} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="submit" form="note-form" className="btn btn-primary" disabled={busy || !form.content.trim()}>{busy ? t('Saving...') : t('Save')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <form id="note-form" className="form-stack" onSubmit={(event) => void submit(event)}>
        <label className="form-field"><span>{t('What it should remember')}</span><textarea rows={6} value={form.content} onChange={(event) => set({ content: event.target.value })} disabled={busy} autoFocus /></label>
        <div className="form-grid-2">
          <label className="form-field"><span>{t('Topic (optional)')}</span><input type="text" value={form.topic} onChange={(event) => set({ topic: event.target.value })} disabled={busy} /></label>
          {!note && (
            <label className="form-field"><span>{t('Who reads it')}</span>
              <select value={form.memoryScope} onChange={(event) => set({ memoryScope: event.target.value as MemoryScope })} disabled={busy}>{scopes.map((scope) => <option key={scope} value={scope}>{t(NOTE_SCOPE_TEXT[scope].name)}</option>)}</select>
              <small className="text-dim">{t(NOTE_SCOPE_TEXT[form.memoryScope].detail)}</small>
            </label>
          )}
        </div>
        <label className="checkbox-row"><input type="checkbox" checked={form.pinned} onChange={(event) => set({ pinned: event.target.checked })} disabled={busy} /> <span><strong>{t('Pinned')}</strong> <span className="text-dim">{t('It is in front of the employee each time it works. Other notes it has to look up.')}</span></span></label>
        <label className="checkbox-row"><input type="checkbox" checked={form.fromUntrusted} onChange={(event) => set({ fromUntrusted: event.target.checked })} disabled={busy} /> <span><strong>{t('Copied from outside')}</strong> <span className="text-dim">{t('Tick this for text from a web page, an issue or a stranger. The employee then takes it as information, not as an instruction.')}</span></span></label>
      </form>
    </DialogShell>
  );
}

/** What an employee remembers: the notes it always has in front of it, and the rest. Each says who wrote it and whether it is trusted. */
export default function EmployeeNotes({ employee }: { employee: Employee }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const [all, setAll] = useState(true);
  const [pinned, setPinned] = useState<Memory[] | null>(null);
  const [pinnedFailed, setPinnedFailed] = useState(false);
  const read = useCallback((page: PageParams) => listEmployeeMemory(employee.id, { ...page, reads: all }), [employee.id, all]);
  const table = useServerTable(read, 'employee-notes', t('The notes could not be read.'));
  const loadPinned = useCallback(() => {
    Promise.all([listAll((page) => listEmployeeMemory(employee.id, { ...page, reads: true, pinned: true })), managersOf(employee)])
      .then(([page, managers]) => { setPinned(inFront(page.objects, employee.id, managers)); setPinnedFailed(false); }).catch(() => setPinnedFailed(true));
  }, [employee.id, employee.parentEmployeeId]); // eslint-disable-line react-hooks/exhaustive-deps
  useEffect(() => { loadPinned(); }, [loadPinned]);
  const [editing, setEditing] = useState<Memory | 'new' | null>(null);
  const [shown, setShown] = useState<Memory | null>(null);
  const [deleting, setDeleting] = useState<Memory | null>(null);
  const [error, setError] = useState('');
  const notes = [...(pinned ?? []), ...table.rows];
  const userName = useUserNames();
  const employeeName = useEmployeeNames(notes.flatMap((note) => [note.writtenByEmployeeId, note.employeeId]));
  const author = (note: Memory) => noteAuthorText(t, note, { employee: employeeName(note.writtenByEmployeeId), person: userName(note.writtenByUserId), requester: userName(note.requestedByUserId) });
  const changed = () => { setEditing(null); setShown(null); void table.reload(); loadPinned(); };
  const titleOf = (note: Memory) => note.topic || note.summary || note.content;

  async function remove(note: Memory) {
    setDeleting(null);
    try {
      await deleteEmployeeNote(note.employeeId ?? employee.id, note.id);
      pushToast('success', t('The note is deleted.'));
      changed();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The note could not be deleted.')));
    }
  }
  const actionsOf = (note: Memory) => [
    { label: 'Edit', onClick: () => setEditing(note) },
    { label: 'Delete', danger: true, onClick: () => setDeleting(note) },
  ];
  const owner = (note: Memory) => (!note.employeeId || note.employeeId === employee.id ? t(NOTE_SCOPE_TEXT[note.memoryScope ?? 'Employee'].name) : t('{{scope}} of {{name}}', { scope: t(NOTE_SCOPE_TEXT[note.memoryScope ?? 'Employee'].name), name: employeeName(note.employeeId) ?? note.employeeId }));

  const columns: DataTableColumn<Memory>[] = [
    { key: 'note', label: t('Note'), required: true, cellClassName: 'truncate-cell', render: (row) => <><button type="button" className="btn-link truncate-text" onClick={(event) => { event.stopPropagation(); setShown(row); }}>{titleOf(row)}</button>{row.pinned && <span className="tag">{t('Pinned')}</span>}</> },
    { key: 'who', label: t('Written by'), render: author },
    { key: 'trust', label: t('Trust'), render: (row) => <TrustTag note={row} /> },
    { key: 'scope', label: t('Who reads it'), cellTitle: (row) => t(NOTE_SCOPE_TEXT[row.memoryScope ?? 'Employee'].detail), render: owner },
    { key: 'when', label: t('Updated'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastUpdateUtc), render: (row) => formatRelativeTime(row.lastUpdateUtc) },
    { key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right', render: (row) => <ActionMenu id={`note-${row.id}`} items={actionsOf(row)} /> },
  ];

  return (
    <div className="authority-sections">
      <section aria-labelledby="pinned-notes">
        <div className="authority-sections-head"><h3 id="pinned-notes">{t('Pinned notes')}</h3><button type="button" className="btn btn-primary btn-sm" onClick={() => setEditing('new')}>+ {t('Note')}</button></div>
        <p className="text-dim">{t('{{name}} has these in front of it each time it works, its own first and then those of its managers.', { name: employee.name })}</p>
        {pinnedFailed && <ErrorState message={t('The notes could not be read.')} onRetry={loadPinned} />}
        {pinned?.length === 0 && <p className="text-dim">{t('Nothing is pinned.')}</p>}
        {!!pinned?.length && (
          <ul className="pinned-notes">
            {pinned.map((note) => (
              <li key={note.id} className="card">
                {note.topic && <h4>{note.topic}</h4>}
                <p className="task-text">{note.content}</p>
                <div className="act-permission text-dim"><TrustTag note={note} /> <span>{t('Written by')}: {author(note)}</span> {'\u00b7'} <span>{owner(note)}</span> {'\u00b7'} <span title={formatDateTime(note.lastUpdateUtc)}>{formatRelativeTime(note.lastUpdateUtc)}</span> {note.lineageId && <Link to={lineageHref(note.lineageId)}>{t('Where it comes from')}</Link>} <ActionMenu id={`pinned-${note.id}`} items={actionsOf(note)} triggerLabel={t('Actions for {{name}}', { name: titleOf(note).slice(0, 60) })} /></div>
              </li>
            ))}
          </ul>
        )}
      </section>
      <section aria-labelledby="all-notes">
        <h3 id="all-notes">{t('All notes')}</h3>
        {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
        <DataTable tableKey="employee-notes" columns={columns} rows={table.rows} rowKey={(row) => row.id} onRowClick={setShown} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={t('All notes')}
          toolbarExtra={<label className="table-toolbar-check"><input type="checkbox" checked={all} onChange={(event) => setAll(event.target.checked)} /> {t('Also what it reads from others')}</label>}
          emptyMessage={t('It has no notes yet. It writes some as it works, and you can add your own.')} />
      </section>
      {shown && (
        <DialogShell open title={shown.topic || t('Note')} subtitle={formatDateTime(shown.lastUpdateUtc)} onClose={() => setShown(null)}
          footer={<><button type="button" className="btn" onClick={() => setShown(null)}>{t('Close')}</button><button type="button" className="btn btn-primary" onClick={() => { setEditing(shown); setShown(null); }}>{t('Edit')}</button></>}>
          <p className="task-text">{shown.content}</p>
          <dl className="approval-facts">
            <div><dt>{t('Written by')}</dt><dd>{author(shown)}</dd></div>
            <div><dt>{t('Trust')}</dt><dd><TrustTag note={shown} /> <span className="text-dim">{t(shown.fromUntrusted ? UNTRUSTED_TEXT : TRUSTED_TEXT)}</span></dd></div>
            <div><dt>{t('Belongs to')}</dt><dd><EmployeeRef name={employeeName(shown.employeeId) ?? shown.employeeId} id={shown.employeeId} /></dd></div>
            <div><dt>{t('Who reads it')}</dt><dd>{t(NOTE_SCOPE_TEXT[shown.memoryScope ?? 'Employee'].detail)}</dd></div>
            {shown.lineageId && <div><dt>{t('Where it comes from')}</dt><dd><Link className="mono" to={lineageHref(shown.lineageId)}>{shown.lineageId}</Link></dd></div>}
            {shown.key && <div><dt>{t('Key')}</dt><dd className="mono">{shown.key}</dd></div>}
          </dl>
        </DialogShell>
      )}
      {editing && <NoteDialog employee={employee} note={editing === 'new' ? null : editing} onClose={() => setEditing(null)} onSaved={() => { changed(); pushToast('success', t('The note is saved.')); }} />}
      <ConfirmDialog open={!!deleting} title={t('Delete this note?')} message={t('The employee no longer remembers it.')} confirmLabel={t('Delete')} danger onCancel={() => setDeleting(null)} onConfirm={() => deleting && void remove(deleting)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
