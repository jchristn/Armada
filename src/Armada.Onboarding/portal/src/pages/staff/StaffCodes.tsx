import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { createCode, deactivateCode, listCodes, listPlans } from '../../api/client';
import type { Plan, SignupCode } from '../../api/types';
import { Alert, Loading } from '../../components/Alert';
import { ConfirmDialog } from '../../components/ConfirmDialog';
import { OneTimeSecret } from '../../components/OneTimeSecret';
import { PageHeader } from '../../components/PageHeader';
import { StatusTag } from '../../components/StatusTag';
import { errorMessage, formatDate } from '../../lib/format';

export function StaffCodes() {
  const [codes, setCodes] = useState<SignupCode[] | null>(null);
  const [plans, setPlans] = useState<Plan[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [created, setCreated] = useState<SignupCode | null>(null);
  const [deactivating, setDeactivating] = useState<SignupCode | null>(null);
  const [busy, setBusy] = useState(false);

  const [label, setLabel] = useState('');
  const [planName, setPlanName] = useState('');
  const [maxUses, setMaxUses] = useState('1');
  const [expires, setExpires] = useState('');

  const load = useCallback(async () => {
    try {
      setCodes(await listCodes());
    } catch (err) {
      setError(errorMessage(err));
    }
  }, []);

  useEffect(() => {
    load();
    listPlans().then(setPlans).catch(() => {});
  }, [load]);

  async function onCreate(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const uses = maxUses.trim() ? Number.parseInt(maxUses, 10) : null;
      const result = await createCode({
        Label: label.trim(),
        PlanName: planName || null,
        MaxUses: uses !== null && Number.isFinite(uses) ? uses : null,
        ExpiresUtc: expires ? new Date(`${expires}T23:59:59Z`).toISOString() : null,
      });
      setCreated(result);
      setLabel('');
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  async function onDeactivate() {
    if (!deactivating) return;
    setBusy(true);
    try {
      await deactivateCode(deactivating.Id);
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
      setDeactivating(null);
    }
  }

  return (
    <div className="stack">
      <PageHeader title="Sign-up codes" />
      {error && <Alert tone="error">{error}</Alert>}

      <section className="card" aria-labelledby="code-new">
        <h2 id="code-new">Create a code</h2>
        {created?.Code && (
          <OneTimeSecret id="new-code" label={`Sign-up code ${created.Label}`} value={created.Code} onDone={() => setCreated(null)} />
        )}
        {!created && (
          <form onSubmit={onCreate} className="form">
            <div className="form-group">
              <label htmlFor="code-label">Label</label>
              <input id="code-label" required value={label} onChange={(e) => setLabel(e.target.value)} placeholder="Beta testers, December" />
            </div>
            <div className="form-row">
              <div className="form-group">
                <label htmlFor="code-plan">Plan</label>
                <select id="code-plan" value={planName} onChange={(e) => setPlanName(e.target.value)}>
                  <option value="">Default plan</option>
                  {plans.map((p) => <option key={p.Name} value={p.Name}>{p.DisplayName}</option>)}
                </select>
              </div>
              <div className="form-group">
                <label htmlFor="code-uses">Maximum uses</label>
                <input id="code-uses" type="number" min={1} value={maxUses} onChange={(e) => setMaxUses(e.target.value)} aria-describedby="code-uses-hint" />
                <p id="code-uses-hint" className="field-hint">Leave empty for no limit.</p>
              </div>
              <div className="form-group">
                <label htmlFor="code-expires">Expires</label>
                <input id="code-expires" type="date" value={expires} onChange={(e) => setExpires(e.target.value)} aria-describedby="code-exp-hint" />
                <p id="code-exp-hint" className="field-hint">End of that day, UTC. Empty for never.</p>
              </div>
            </div>
            <div className="form-actions"><button type="submit" className="btn btn-primary" disabled={busy}>Create code</button></div>
          </form>
        )}
      </section>

      <section className="card" aria-labelledby="code-list">
        <h2 id="code-list">Codes</h2>
        {!codes ? <Loading /> : codes.length === 0 ? <p className="dim">No codes yet.</p> : (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Label</th><th>Plan</th><th>Uses</th><th>Expires</th><th>Created</th><th>Status</th><th><span className="sr-only">Actions</span></th></tr></thead>
              <tbody>
                {codes.map((c) => (
                  <tr key={c.Id}>
                    <td>{c.Label}</td>
                    <td>{c.PlanName ?? 'Default'}</td>
                    <td>{c.Uses} of {c.MaxUses ?? 'unlimited'}</td>
                    <td>{c.ExpiresUtc ? formatDate(c.ExpiresUtc) : 'Never'}</td>
                    <td>{formatDate(c.CreatedUtc)}{c.CreatedBy ? ` by ${c.CreatedBy}` : ''}</td>
                    <td><StatusTag value={c.Active ? 'Active' : 'Inactive'} /></td>
                    <td>{c.Active && <button type="button" className="btn btn-sm" onClick={() => setDeactivating(c)}>Deactivate</button>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {deactivating && (
        <ConfirmDialog title={`Deactivate "${deactivating.Label}"?`} confirmLabel="Deactivate" danger busy={busy}
          onConfirm={onDeactivate} onCancel={() => setDeactivating(null)}>
          <p>Nobody can sign up with this code after this. Sign-ups already waiting for email verification may still finish.</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
