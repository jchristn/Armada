import { useEffect, useState } from 'react';
import { listInvoices } from '../api/client';
import type { Invoice } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { BillingDisabled } from '../components/BillingDisabled';
import { PageHeader } from '../components/PageHeader';
import { StatusTag } from '../components/StatusTag';
import { useSession } from '../context/SessionContext';
import { errorMessage, formatDate, formatMoney } from '../lib/format';

export function BillingHistory() {
  const { config } = useSession();
  const billing = Boolean(config?.BillingEnabled);
  const [invoices, setInvoices] = useState<Invoice[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (billing) listInvoices().then(setInvoices).catch((err) => setError(errorMessage(err)));
  }, [billing]);

  if (!billing) return <div className="stack"><PageHeader title="Billing history" /><BillingDisabled /></div>;

  return (
    <div className="stack">
      <PageHeader title="Billing history" />
      {error && <Alert tone="error">{error}</Alert>}
      {!invoices ? (!error && <Loading />) : invoices.length === 0 ? <p className="dim">No invoices yet.</p> : (
        <div className="card table-wrap">
          <table>
            <thead><tr><th>Date</th><th>Number</th><th>Period</th><th>Amount</th><th>Status</th><th>Documents</th></tr></thead>
            <tbody>
              {invoices.map((inv) => (
                <tr key={inv.Id}>
                  <td>{formatDate(inv.CreatedUtc)}</td>
                  <td className="mono">{inv.Number ?? inv.Id}</td>
                  <td>{inv.PeriodStartUtc ? `${formatDate(inv.PeriodStartUtc)} to ${formatDate(inv.PeriodEndUtc)}` : ''}</td>
                  <td>{formatMoney(inv.AmountDueCents, inv.Currency)}{inv.AmountPaidCents > 0 && inv.AmountPaidCents !== inv.AmountDueCents ? ` (${formatMoney(inv.AmountPaidCents, inv.Currency)} paid)` : ''}</td>
                  <td><StatusTag value={inv.Status} /></td>
                  <td className="row-actions">
                    {inv.PdfUrl && <a href={inv.PdfUrl} target="_blank" rel="noreferrer">PDF</a>}
                    {inv.HostedUrl && <a href={inv.HostedUrl} target="_blank" rel="noreferrer">View</a>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
