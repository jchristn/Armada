import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { cancelDeletion, exportDownloadUrl, getDeletion, listExports, requestDeletion, requestExport } from '../api/client';
import type { DeletionStatus, TenantExport } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { PageHeader } from '../components/PageHeader';
import { StatusTag } from '../components/StatusTag';
import { useSession } from '../context/SessionContext';
import { errorMessage, formatBytes, formatDate, formatDateTime } from '../lib/format';

function deletionActive(d: DeletionStatus | null): boolean {
  return Boolean(d?.Requested && !d.Cancelled && !d.Completed);
}

export function Data() {
  const { session, config, refresh } = useSession();
  const tenantName = session?.TenantName ?? '';
  const graceDays = config?.DeletionGraceDays ?? 0;

  const [exports, setExports] = useState<TenantExport[] | null>(null);
  const [deletion, setDeletion] = useState<DeletionStatus | null>(null);
  const [loaded, setLoaded] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [confirmName, setConfirmName] = useState('');
  const [password, setPassword] = useState('');
  const [deleteError, setDeleteError] = useState<string | null>(null);

  const loadExports = useCallback(async () => {
    try {
      setExports(await listExports());
    } catch (err) {
      setError(errorMessage(err));
    }
  }, []);

  useEffect(() => {
    Promise.allSettled([loadExports(), getDeletion().then(setDeletion)]).then(() => setLoaded(true));
  }, [loadExports]);

  const inProgress = exports?.some((x) => x.Status === 'Pending' || x.Status === 'Running') ?? false;
  useEffect(() => {
    if (!inProgress) return;
    const timer = window.setInterval(loadExports, 5000);
    return () => window.clearInterval(timer);
  }, [inProgress, loadExports]);

  async function onExport() {
    setBusy('export');
    setError(null);
    try {
      const created = await requestExport();
      setExports((prev) => [created, ...(prev ?? []).filter((x) => x.Id !== created.Id)]);
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(null);
    }
  }

  const nameMatches = confirmName === tenantName && tenantName.length > 0;
  const canDelete = nameMatches && password.length > 0 && busy === null;

  async function onDelete(e: FormEvent) {
    e.preventDefault();
    if (!canDelete) return;
    setBusy('delete');
    setDeleteError(null);
    try {
      setDeletion(await requestDeletion(confirmName, password));
      setPassword('');
      setConfirmName('');
      await refresh();
    } catch (err) {
      setDeleteError(errorMessage(err));
    } finally {
      setBusy(null);
    }
  }

  async function onCancelDeletion() {
    setBusy('cancel');
    setDeleteError(null);
    try {
      await cancelDeletion();
      setDeletion(await getDeletion().catch(() => null));
      await refresh();
    } catch (err) {
      setDeleteError(errorMessage(err));
    } finally {
      setBusy(null);
    }
  }

  if (!loaded) return <Loading />;

  return (
    <div className="stack">
      <PageHeader title="Data" />
      {error && <Alert tone="error">{error}</Alert>}

      <section className="card" aria-labelledby="data-export">
        <h2 id="data-export">Export your data</h2>
        <p>
          Get a zip file with your account's users (without passwords), credentials (without tokens), fleets,
          vessels, captains, missions, voyages, signals, events, employees and pipelines. A download link lasts 7 days.
        </p>
        <div className="form-actions">
          <button type="button" className="btn btn-primary" onClick={onExport} disabled={busy !== null || inProgress}>
            {inProgress ? 'Export in progress...' : 'Request an export'}
          </button>
        </div>
        {exports && exports.length > 0 && (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Requested</th><th>Status</th><th>Size</th><th>Available until</th><th><span className="sr-only">Download</span></th></tr></thead>
              <tbody>
                {exports.map((x) => (
                  <tr key={x.Id}>
                    <td>{formatDateTime(x.CreatedUtc)}</td>
                    <td><StatusTag value={x.Status} />{x.Error && <span className="dim small"> {x.Error}</span>}</td>
                    <td>{formatBytes(x.SizeBytes)}</td>
                    <td>{formatDate(x.ExpiresUtc)}</td>
                    <td>{x.Status === 'Completed' && <a className="btn btn-sm" href={exportDownloadUrl(x.Id)} download>Download</a>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <section className="card danger-zone" aria-labelledby="data-delete">
        <h2 id="data-delete">Delete the account</h2>
        {deletionActive(deletion) ? (
          <>
            <Alert tone="warning">
              Deletion was requested{deletion?.RequestedUtc ? ` on ${formatDate(deletion.RequestedUtc)}` : ''}. Everything in{' '}
              <strong>{tenantName}</strong> will be purged after <strong data-testid="purge-date">{formatDateTime(deletion?.PurgeAfterUtc)}</strong>.
              Until then you can cancel it.
            </Alert>
            {deleteError && <Alert tone="error">{deleteError}</Alert>}
            <div className="form-actions">
              <button type="button" className="btn btn-primary" onClick={onCancelDeletion} disabled={busy !== null}>Cancel deletion</button>
            </div>
          </>
        ) : deletion?.Completed ? (
          <Alert tone="info">This account was deleted.</Alert>
        ) : (
          <form onSubmit={onDelete} className="form">
            <p>
              This deletes <strong>{tenantName}</strong>: every user, credential, Harbor link, fleet, vessel, captain and
              mission. Sign-in stops at once. {graceDays > 0
                ? <>For {graceDays} {graceDays === 1 ? 'day' : 'days'} you can cancel and get everything back; after that the data is purged and cannot be recovered.</>
                : <>The data is then purged and cannot be recovered.</>}
              {' '}Export your data first if you want a copy.
            </p>
            <div className="form-group">
              <label htmlFor="confirm-name">Type <strong>{tenantName}</strong> to confirm</label>
              <input id="confirm-name" autoComplete="off" value={confirmName} onChange={(e) => setConfirmName(e.target.value)} />
            </div>
            <div className="form-group">
              <label htmlFor="delete-password">Your password</label>
              <input id="delete-password" type="password" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} />
            </div>
            {deleteError && <Alert tone="error">{deleteError}</Alert>}
            <div className="form-actions">
              <button type="submit" className="btn btn-danger" disabled={!canDelete}>Delete account</button>
            </div>
          </form>
        )}
      </section>
    </div>
  );
}
