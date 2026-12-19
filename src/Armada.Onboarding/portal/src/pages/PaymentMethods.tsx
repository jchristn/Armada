import { lazy, Suspense, useCallback, useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { listPaymentMethods, removePaymentMethod, setDefaultPaymentMethod, setupPaymentMethod } from '../api/client';
import type { PaymentMethod, PaymentSetup } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { BillingDisabled } from '../components/BillingDisabled';
import { ConfirmDialog } from '../components/ConfirmDialog';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { errorMessage } from '../lib/format';
import { safeNext } from '../lib/nav';

const StripeCardForm = lazy(() => import('../components/StripeCardForm'));

export function PaymentMethods() {
  const { config } = useSession();
  const [params] = useSearchParams();
  const returnTo = params.get('return') ? safeNext(params.get('return'), '/subscription') : null;
  const [methods, setMethods] = useState<PaymentMethod[] | null>(null);
  const [setup, setSetup] = useState<PaymentSetup | null>(null);
  const [removing, setRemoving] = useState<PaymentMethod | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [done, setDone] = useState<'saved' | 'removed' | null>(null);
  const [busy, setBusy] = useState(false);
  const billing = Boolean(config?.BillingEnabled);

  const load = useCallback(async () => {
    try {
      setMethods(await listPaymentMethods());
    } catch (err) {
      setError(errorMessage(err));
    }
  }, []);

  useEffect(() => { if (billing) load(); }, [billing, load]);

  if (!billing) {
    return <div className="stack"><PageHeader title="Payment methods" /><BillingDisabled /></div>;
  }

  async function onAdd() {
    setBusy(true);
    setError(null);
    setDone(null);
    try {
      setSetup(await setupPaymentMethod());
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  async function act(action: () => Promise<void>, after: 'removed' | null = null) {
    setBusy(true);
    setError(null);
    setDone(null);
    try {
      await action();
      setDone(after);
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
      setRemoving(null);
    }
  }

  const publishableKey = setup?.PublishableKey || config?.PaymentPublishableKey || '';

  return (
    <div className="stack">
      <PageHeader title="Payment methods" />
      {error && <Alert tone="error">{error}</Alert>}
      {done === 'removed' && <Alert tone="success">Card removed.</Alert>}
      {done === 'saved' && (
        <Alert tone="success">
          Card saved.{returnTo && <> <Link to={returnTo}>Go back to the subscription</Link>.</>}
        </Alert>
      )}

      <section className="card" aria-labelledby="pm-list">
        <h2 id="pm-list">Cards</h2>
        {!methods ? <Loading /> : methods.length === 0 ? <p className="dim">No cards yet.</p> : (
          <ul className="pm-list">
            {methods.map((m) => (
              <li key={m.Id} className="pm-item">
                <span>
                  <strong>{m.Brand}</strong> ending in {m.Last4}, expires {String(m.ExpMonth).padStart(2, '0')}/{m.ExpYear}
                  {m.IsDefault && <span className="tag tag-info">Default</span>}
                </span>
                <span className="row-actions">
                  {!m.IsDefault && <button type="button" className="btn btn-sm" disabled={busy} onClick={() => act(() => setDefaultPaymentMethod(m.Id))}>Make default</button>}
                  <button type="button" className="btn btn-sm" disabled={busy} onClick={() => setRemoving(m)}>Remove</button>
                </span>
              </li>
            ))}
          </ul>
        )}
      </section>

      <section className="card" aria-labelledby="pm-add">
        <h2 id="pm-add">Add a card</h2>
        {setup && publishableKey ? (
          <Suspense fallback={<Loading label="Loading the card form" />}>
            <StripeCardForm
              publishableKey={publishableKey}
              clientSecret={setup.ClientSecret}
              onSaved={async () => { setSetup(null); setDone('saved'); await load(); }}
              onCancel={() => setSetup(null)}
            />
          </Suspense>
        ) : setup ? (
          <Alert tone="error">The payment provider is not configured. Contact support.</Alert>
        ) : (
          <button type="button" className="btn btn-primary" disabled={busy} onClick={onAdd}>Add a card</button>
        )}
      </section>

      {removing && (
        <ConfirmDialog title="Remove this card?" confirmLabel="Remove" danger busy={busy}
          onConfirm={() => act(() => removePaymentMethod(removing.Id), 'removed')} onCancel={() => setRemoving(null)}>
          <p>{removing.Brand} ending in {removing.Last4} will no longer be charged.{removing.IsDefault ? ' Add or choose another default card so the subscription keeps renewing.' : ''}</p>
        </ConfirmDialog>
      )}
    </div>
  );
}
