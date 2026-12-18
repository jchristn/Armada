import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { createCredential, listCredentials, revokeCredential } from '../api/client';
import type { Credential, CredentialCreateResult } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { OneTimeSecret } from '../components/OneTimeSecret';
import { PageHeader } from '../components/PageHeader';
import { StatusTag } from '../components/StatusTag';
import { useSession } from '../context/SessionContext';
import { errorMessage, formatDate } from '../lib/format';

export function Credentials() {
  const { session } = useSession();
  const [items, setItems] = useState<Credential[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [name, setName] = useState('');
  const [created, setCreated] = useState<CredentialCreateResult | null>(null);
  const [revoking, setRevoking] = useState<Credential | null>(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    try {
      setItems(await listCredentials());
    } catch (err) {
      setError(errorMessage(err));
    }
  }, []);

  useEffect(() => { load(); }, [load]);

  async function onCreate(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      setCreated(await createCredential(name.trim()));
      setName('');
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  async function onRevoke() {
    if (!revoking) return;
    setBusy(true);
    try {
      await revokeCredential(revoking.Id);
      setRevoking(null);
      await load();
    } catch (err) {
      setError(errorMessage(err));
      setRevoking(null);
    } finally {
      setBusy(false);
    }
  }

  const admin = Boolean(session?.IsTenantAdmin);

  return (
    <div className="stack">
      <PageHeader title="Credentials" subtitle={admin
        ? 'Personal tokens for scripts and MCP clients. As a tenant admin you see everyone\'s in the account.'
        : 'Personal tokens for scripts and MCP clients.'} />
      {error && <Alert tone="error">{error}</Alert>}

      <section className="card" aria-labelledby="cred-new">
        <h2 id="cred-new">Create a personal token</h2>
        <p className="dim">It acts as you. Harbor does not take one: pair each Harbor in its own Settings window, as Getting started shows.</p>
        {created ? (
          <OneTimeSecret id="new-token" label={`Bearer token for ${created.Name}`} value={created.BearerToken} onDone={() => setCreated(null)} />
        ) : (
          <form onSubmit={onCreate} className="form form-inline">
            <div className="form-group">
              <label htmlFor="cred-name">Name</label>
              <input id="cred-name" required maxLength={128} placeholder="Nightly report" value={name} onChange={(e) => setName(e.target.value)} />
            </div>
            <button type="submit" className="btn btn-primary" disabled={busy}>Create</button>
          </form>
        )}
      </section>

      <section className="card" aria-labelledby="cred-list">
        <h2 id="cred-list">Your credentials</h2>
        {!items ? <Loading /> : items.length === 0 ? <p className="dim">No credentials yet.</p> : (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Name</th>{admin && <th>User</th>}<th>Created</th><th>Status</th><th><span className="sr-only">Actions</span></th></tr></thead>
              <tbody>
                {items.map((c) => (
                  <tr key={c.Id}>
                    <td>{c.Name}</td>
                    {admin && <td className="break">{c.UserEmail ?? c.UserId}</td>}
                    <td>{formatDate(c.CreatedUtc)}</td>
                    <td><StatusTag value={c.Active ? 'Active' : 'Revoked'} /></td>
                    <td>{c.Active && <button type="button" className="btn btn-sm" onClick={() => setRevoking(c)}>Revoke</button>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {revoking && (
        <ConfirmDialog title={`Revoke "${revoking.Name}"?`} confirmLabel="Revoke" danger busy={busy}
          onConfirm={onRevoke} onCancel={() => setRevoking(null)}>
          <p>Anything using this token, or the Harbor it belongs to, stops connecting at once. This cannot be undone.</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
