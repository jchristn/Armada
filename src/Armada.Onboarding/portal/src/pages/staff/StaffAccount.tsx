import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getAccount, listPlans, setAccountPlan, setAccountState } from '../../api/client';
import type { Account, AccountState, Plan } from '../../api/types';
import { Alert, Loading } from '../../components/Alert';
import { AuditTable } from '../../components/AuditTable';
import { Meter } from '../../components/Meter';
import { PageHeader } from '../../components/PageHeader';
import { StatusTag } from '../../components/StatusTag';
import { UsageRows } from '../../components/UsageRows';
import { errorMessage, formatDate } from '../../lib/format';

const STATES: AccountState[] = ['Active', 'Suspended'];

export function StaffAccount() {
  const { id = '' } = useParams();
  const [account, setAccount] = useState<Account | null>(null);
  const [plans, setPlans] = useState<Plan[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [state, setState] = useState<AccountState>('Active');
  const [reason, setReason] = useState('');
  const [planName, setPlanName] = useState('');
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    try {
      const a = await getAccount(id);
      setAccount(a);
      setState(a.State === 'Suspended' ? 'Active' : 'Suspended');
      setPlanName(a.PlanName ?? '');
    } catch (err) {
      setError(errorMessage(err));
    }
  }, [id]);

  useEffect(() => {
    load();
    listPlans().then(setPlans).catch(() => {});
  }, [load]);

  /** Resolves true when the action succeeded, so a caller keeps what was typed after a failure. */
  async function run(action: () => Promise<Account>, message: string): Promise<boolean> {
    setBusy(true);
    setError(null);
    setNotice(null);
    try {
      await action();
      await load();
      setNotice(message);
      return true;
    } catch (err) {
      setError(errorMessage(err));
      return false;
    } finally {
      setBusy(false);
    }
  }

  function onState(e: FormEvent) {
    e.preventDefault();
    run(() => setAccountState(id, state, reason.trim()), `State set to ${state}.`).then((ok) => { if (ok) setReason(''); });
  }

  function onPlan(e: FormEvent) {
    e.preventDefault();
    run(() => setAccountPlan(id, planName), `Plan set to ${planName}.`);
  }

  if (!account) return error ? <Alert tone="error">{error}</Alert> : <Loading />;
  const e = account.Subscription?.Entitlements;
  const u = account.Usage;

  return (
    <div className="stack">
      <p><Link to="/staff/accounts">Back to accounts</Link></p>
      <PageHeader title={account.TenantName} subtitle={<span className="mono">{account.Id}</span>} actions={<StatusTag value={account.State} />} />
      {error && <Alert tone="error">{error}</Alert>}
      {notice && <Alert tone="success">{notice}</Alert>}

      <section className="card">
        <h2>Account</h2>
        <dl className="details">
          <dt>Owner</dt><dd>{account.OwnerEmail}</dd>
          <dt>Tenant</dt><dd className="mono">{account.TenantId}</dd>
          <dt>Admiral</dt><dd className="mono">{account.AdmiralId}</dd>
          <dt>Plan</dt><dd>{account.PlanName}</dd>
          <dt>Subscription</dt><dd><StatusTag value={account.SubscriptionStatus} />{account.Subscription?.CancelAtPeriodEnd ? ' (cancels at period end)' : ''}</dd>
          {account.Subscription?.CurrentPeriodEndUtc && <><dt>Period ends</dt><dd>{formatDate(account.Subscription.CurrentPeriodEndUtc)}</dd></>}
          <dt>Created</dt><dd>{formatDate(account.CreatedUtc)}</dd>
        </dl>
        {u && (
          <div className="meters">
            <Meter label="Users" used={u.Users} limit={e?.MaxUsers} />
            <Meter label="Captains" used={u.Captains} limit={e?.MaxCaptains} />
            <Meter label="Harbors" used={u.Harbors} limit={e?.MaxHarbors} />
            <Meter label="Vessels" used={u.Vessels} limit={e?.MaxVessels} />
            <Meter label="Employees" used={u.Employees} limit={e?.MaxEmployees} />
            <Meter label="Executives" used={u.Executives} limit={e?.MaxExecutives} />
            <Meter label="Artifact storage" used={u.ArtifactStorageBytes} limit={e?.MaxArtifactStorageBytes} unit="bytes" />
            <Meter label="Scratch workspace storage" used={u.ScratchStorageBytes} limit={e?.MaxScratchStorageBytes} unit="bytes" />
            <Meter label="Tool servers" used={u.ToolServers} limit={e?.MaxToolServers} />
            <Meter label="Secrets" used={u.Secrets} limit={e?.MaxSecrets} />
            <Meter label="Registries" used={u.Registries} limit={e?.MaxRegistries} />
          </div>
        )}
        {u && <dl className="details"><UsageRows usage={u} entitlements={e} /></dl>}
      </section>

      <div className="two-col">
        <section className="card">
          <h2>Change state</h2>
          {account.State === 'PendingDeletion' || account.State === 'Deleted' ? (
            <p className="dim">The customer controls deletion from the Data page.</p>
          ) : (
            <form onSubmit={onState} className="form">
              <div className="form-group">
                <label htmlFor="acct-state">New state</label>
                <select id="acct-state" value={state} onChange={(ev) => setState(ev.target.value as AccountState)}>
                  {STATES.map((s) => <option key={s} value={s}>{s}</option>)}
                </select>
              </div>
              <div className="form-group">
                <label htmlFor="acct-reason">Reason</label>
                <textarea id="acct-reason" required rows={3} maxLength={1024} value={reason} onChange={(ev) => setReason(ev.target.value)} />
              </div>
              <div className="form-actions">
                <button type="submit" className={state === 'Suspended' ? 'btn btn-danger' : 'btn btn-primary'} disabled={busy || state === account.State || !reason.trim()}>
                  {state === 'Suspended' ? 'Suspend account' : 'Set active'}
                </button>
              </div>
            </form>
          )}
        </section>
        <section className="card">
          <h2>Plan override</h2>
          <form onSubmit={onPlan} className="form">
            <div className="form-group">
              <label htmlFor="acct-plan">Plan</label>
              <select id="acct-plan" value={planName} onChange={(ev) => setPlanName(ev.target.value)}>
                {plans.map((p) => <option key={p.Name} value={p.Name}>{p.DisplayName}{p.Public ? '' : ' (private)'}</option>)}
                {planName && !plans.some((p) => p.Name === planName) && <option value={planName}>{planName}</option>}
              </select>
            </div>
            <div className="form-actions"><button type="submit" className="btn btn-primary" disabled={busy || !planName || planName === account.PlanName}>Set plan</button></div>
          </form>
        </section>
      </div>

      <section className="card">
        <h2>Recent audit entries</h2>
        <AuditTable entries={account.AuditEntries ?? []} />
        <p><Link to={`/staff/audit?accountId=${encodeURIComponent(account.Id)}`}>Full audit log for this account</Link></p>
      </section>
    </div>
  );
}
