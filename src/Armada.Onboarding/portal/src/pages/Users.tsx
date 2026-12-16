import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { createInvitation, listInvitations, listUsers, revokeInvitation, updateUser } from '../api/client';
import type { Invitation, PortalUser } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { PageHeader } from '../components/PageHeader';
import { StatusTag } from '../components/StatusTag';
import { useSession } from '../context/SessionContext';
import { errorMessage, formatDate } from '../lib/format';

export function Users() {
  const { session } = useSession();
  const [users, setUsers] = useState<PortalUser[] | null>(null);
  const [invitations, setInvitations] = useState<Invitation[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [revoking, setRevoking] = useState<Invitation | null>(null);

  const [email, setEmail] = useState('');
  const [firstName, setFirstName] = useState('');
  const [lastName, setLastName] = useState('');
  const [inviteAdmin, setInviteAdmin] = useState(false);

  const load = useCallback(async () => {
    try {
      const [u, i] = await Promise.all([listUsers(), listInvitations()]);
      setUsers(u);
      setInvitations(i);
    } catch (err) {
      setError(errorMessage(err));
    }
  }, []);

  useEffect(() => { load(); }, [load]);

  async function change(user: PortalUser, active: boolean, admin: boolean) {
    setBusy(user.Id);
    setError(null);
    try {
      const updated = await updateUser(user.Id, active, admin);
      setUsers((prev) => prev?.map((u) => (u.Id === user.Id ? { ...u, ...updated } : u)) ?? null);
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(null);
    }
  }

  async function onInvite(e: FormEvent) {
    e.preventDefault();
    setBusy('invite');
    setError(null);
    setNotice(null);
    try {
      await createInvitation({ Email: email.trim(), FirstName: firstName.trim(), LastName: lastName.trim(), IsTenantAdmin: inviteAdmin });
      setNotice(`Invitation sent to ${email.trim()}.`);
      setEmail('');
      setFirstName('');
      setLastName('');
      setInviteAdmin(false);
      setInvitations(await listInvitations());
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(null);
    }
  }

  async function onRevoke() {
    if (!revoking) return;
    setBusy('revoke');
    try {
      await revokeInvitation(revoking.Id);
      setInvitations((prev) => prev?.filter((i) => i.Id !== revoking.Id) ?? null);
      setRevoking(null);
    } catch (err) {
      setError(errorMessage(err));
      setRevoking(null);
    } finally {
      setBusy(null);
    }
  }

  if (!users || !invitations) return error ? <Alert tone="error">{error}</Alert> : <Loading />;

  const pending = invitations.filter((i) => !i.AcceptedUtc);

  return (
    <div className="stack">
      <PageHeader title="Users" subtitle={`People in ${session?.TenantName ?? 'your account'}.`} />
      {error && <Alert tone="error">{error}</Alert>}

      <section className="card" aria-labelledby="users-list">
        <h2 id="users-list">Users</h2>
        <div className="table-wrap">
          <table>
            <thead><tr><th>Name</th><th>Email</th><th>Role</th><th>Status</th><th><span className="sr-only">Actions</span></th></tr></thead>
            <tbody>
              {users.map((u) => {
                const self = u.Id === session?.UserId;
                return (
                  <tr key={u.Id}>
                    <td>{[u.FirstName, u.LastName].filter(Boolean).join(' ') || '-'}{self && <span className="dim"> (you)</span>}</td>
                    <td className="break">{u.Email}</td>
                    <td>{u.IsTenantAdmin ? 'Tenant admin' : 'User'}</td>
                    <td><StatusTag value={u.Active ? 'Active' : 'Inactive'} /></td>
                    <td className="row-actions">
                      <button type="button" className="btn btn-sm" disabled={self || busy !== null}
                        onClick={() => change(u, u.Active, !u.IsTenantAdmin)}>
                        {u.IsTenantAdmin ? 'Remove admin' : 'Make admin'}
                      </button>
                      <button type="button" className="btn btn-sm" disabled={self || busy !== null}
                        onClick={() => change(u, !u.Active, u.IsTenantAdmin)}>
                        {u.Active ? 'Deactivate' : 'Activate'}
                      </button>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      </section>

      <section className="card" aria-labelledby="users-invite">
        <h2 id="users-invite">Invite someone</h2>
        <form onSubmit={onInvite} className="form">
          <div className="form-row">
            <div className="form-group">
              <label htmlFor="inv-first">First name</label>
              <input id="inv-first" value={firstName} onChange={(e) => setFirstName(e.target.value)} />
            </div>
            <div className="form-group">
              <label htmlFor="inv-last">Last name</label>
              <input id="inv-last" value={lastName} onChange={(e) => setLastName(e.target.value)} />
            </div>
          </div>
          <div className="form-group">
            <label htmlFor="inv-email">Email</label>
            <input id="inv-email" type="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
          <label className="checkbox">
            <input type="checkbox" checked={inviteAdmin} onChange={(e) => setInviteAdmin(e.target.checked)} />
            Make them a tenant admin
          </label>
          {notice && <Alert tone="success">{notice}</Alert>}
          <div className="form-actions"><button type="submit" className="btn btn-primary" disabled={busy !== null}>Send invitation</button></div>
        </form>
      </section>

      <section className="card" aria-labelledby="users-invitations">
        <h2 id="users-invitations">Pending invitations</h2>
        {pending.length === 0 ? <p className="dim">No pending invitations.</p> : (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Email</th><th>Role</th><th>Sent</th><th>Expires</th><th><span className="sr-only">Actions</span></th></tr></thead>
              <tbody>
                {pending.map((i) => (
                  <tr key={i.Id}>
                    <td className="break">{i.Email}</td>
                    <td>{i.IsTenantAdmin ? 'Tenant admin' : 'User'}</td>
                    <td>{formatDate(i.CreatedUtc)}</td>
                    <td>{formatDate(i.ExpiresUtc)}</td>
                    <td><button type="button" className="btn btn-sm" onClick={() => setRevoking(i)}>Revoke</button></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {revoking && (
        <ConfirmDialog title="Revoke this invitation?" confirmLabel="Revoke" danger busy={busy === 'revoke'}
          onConfirm={onRevoke} onCancel={() => setRevoking(null)}>
          <p>The link sent to {revoking.Email} stops working.</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
