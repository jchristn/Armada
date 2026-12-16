import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { listStaffCases } from '../../api/client';
import type { SupportCase, SupportStatus } from '../../api/types';
import { Alert, Loading } from '../../components/Alert';
import { PageHeader } from '../../components/PageHeader';
import { StatusTag } from '../../components/StatusTag';
import { errorMessage, formatDate, humanize } from '../../lib/format';
import { categoryLabel, STATUSES } from '../../lib/support';

export function StaffSupport() {
  const [params, setParams] = useSearchParams();
  const status = (params.get('status') ?? 'Open') as SupportStatus | '';
  const [cases, setCases] = useState<SupportCase[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    setCases(null);
    listStaffCases(status).then(setCases).catch((err) => setError(errorMessage(err)));
  }, [status]);

  return (
    <div className="stack">
      <PageHeader title="Support queue" />
      <div className="form form-inline">
        <div className="form-group">
          <label htmlFor="queue-status">Status</label>
          <select id="queue-status" value={status} onChange={(e) => setParams({ status: e.target.value })}>
            <option value="">All</option>
            {STATUSES.map((s) => <option key={s} value={s}>{humanize(s)}</option>)}
          </select>
        </div>
      </div>
      {error && <Alert tone="error">{error}</Alert>}
      {!cases ? (!error && <Loading />) : cases.length === 0 ? <p className="dim">No cases.</p> : (
        <div className="card table-wrap">
          <table>
            <thead><tr><th>Subject</th><th>Customer</th><th>Category</th><th>Status</th><th>Assigned</th><th>Updated</th></tr></thead>
            <tbody>
              {cases.map((c) => (
                <tr key={c.Id}>
                  <td><Link to={`/staff/support/${encodeURIComponent(c.Id)}`}>{c.Subject}</Link></td>
                  <td className="break">{c.UserEmail}</td>
                  <td>{categoryLabel(c.Category)}</td>
                  <td><StatusTag value={c.Status} /></td>
                  <td>{c.AssignedTo ?? <span className="dim">Nobody</span>}</td>
                  <td>{formatDate(c.LastUpdateUtc)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
