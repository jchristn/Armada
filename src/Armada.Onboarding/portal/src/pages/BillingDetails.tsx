import { useEffect, useState, type FormEvent } from 'react';
import { getBillingDetails, updateBillingDetails } from '../api/client';
import type { BillingDetails as BillingDetailsData } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { BillingDisabled } from '../components/BillingDisabled';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { errorMessage } from '../lib/format';

const FIELDS: Array<{ key: keyof BillingDetailsData; label: string; autoComplete: string; type?: string }> = [
  { key: 'Name', label: 'Name on invoices', autoComplete: 'organization' },
  { key: 'Email', label: 'Billing email', autoComplete: 'email', type: 'email' },
  { key: 'Line1', label: 'Address line 1', autoComplete: 'address-line1' },
  { key: 'Line2', label: 'Address line 2', autoComplete: 'address-line2' },
  { key: 'City', label: 'City', autoComplete: 'address-level2' },
  { key: 'State', label: 'State or region', autoComplete: 'address-level1' },
  { key: 'PostalCode', label: 'Postal code', autoComplete: 'postal-code' },
  { key: 'Country', label: 'Country (two-letter code)', autoComplete: 'country' },
  { key: 'TaxId', label: 'Tax ID (VAT, GST or similar)', autoComplete: 'off' },
];

export function BillingDetails() {
  const { config } = useSession();
  const billing = Boolean(config?.BillingEnabled);
  const [details, setDetails] = useState<BillingDetailsData | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (billing) getBillingDetails().then(setDetails).catch((err) => setError(errorMessage(err)));
  }, [billing]);

  if (!billing) return <div className="stack"><PageHeader title="Billing details" /><BillingDisabled /></div>;

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (!details) return;
    setBusy(true);
    setError(null);
    setSaved(false);
    try {
      setDetails(await updateBillingDetails(details));
      setSaved(true);
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="stack">
      <PageHeader title="Billing details" subtitle="Shown on invoices." />
      {!details ? (error ? <Alert tone="error">{error}</Alert> : <Loading />) : (
        <form onSubmit={onSubmit} className="card form">
          {FIELDS.map((f) => (
            <div className="form-group" key={f.key}>
              <label htmlFor={`bd-${f.key}`}>{f.label}</label>
              <input id={`bd-${f.key}`} type={f.type ?? 'text'} autoComplete={f.autoComplete}
                maxLength={f.key === 'Country' ? 2 : undefined}
                value={details[f.key] ?? ''}
                onChange={(e) => setDetails({ ...details, [f.key]: e.target.value })} />
            </div>
          ))}
          {error && <Alert tone="error">{error}</Alert>}
          {saved && <Alert tone="success">Saved.</Alert>}
          <div className="form-actions"><button type="submit" className="btn btn-primary" disabled={busy}>Save</button></div>
        </form>
      )}
    </div>
  );
}
