import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { listAccounts } from '../../api/client';
import type { Account, PagedResult } from '../../api/types';
import { Alert, Loading } from '../../components/Alert';
import { PageHeader } from '../../components/PageHeader';
import { Pager } from '../../components/Pager';
import { StatusTag } from '../../components/StatusTag';
import { errorMessage, formatDate } from '../../lib/format';

const PAGE_SIZE = 25;

export function StaffAccounts() {
  const [search, setSearch] = useState('');
  const [applied, setApplied] = useState('');
  const [page, setPage] = useState(1);
  const [result, setResult] = useState<PagedResult<Account> | null>(null);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    try {
      setResult(await listAccounts(applied, page, PAGE_SIZE));
      setError(null);
    } catch (err) {
      setError(errorMessage(err));
    }
  }, [applied, page]);

  useEffect(() => { load(); }, [load]);

  function onSearch(e: FormEvent) {
    e.preventDefault();
    setPage(1);
    setApplied(search.trim());
  }

  return (
    <div className="stack">
      <PageHeader title="Accounts" />
      <form onSubmit={onSearch} className="form form-inline" role="search">
        <div className="form-group">
          <label htmlFor="acct-search">Search by name, email or ID</label>
          <input id="acct-search" type="search" value={search} onChange={(e) => setSearch(e.target.value)} />
        </div>
        <button type="submit" className="btn btn-primary">Search</button>
      </form>
      {error && <Alert tone="error">{error}</Alert>}
      {!result ? (!error && <Loading />) : (
        <div className="card">
          {result.Objects.length === 0 ? <p className="dim">No accounts found.</p> : (
            <div className="table-wrap">
              <table>
                <thead><tr><th>Account</th><th>Owner</th><th>Plan</th><th>State</th><th>Subscription</th><th>Created</th></tr></thead>
                <tbody>
                  {result.Objects.map((a) => (
                    <tr key={a.Id}>
                      <td><Link to={`/staff/accounts/${encodeURIComponent(a.Id)}`}>{a.TenantName}</Link><div className="dim small mono">{a.Id}</div></td>
                      <td className="break">{a.OwnerEmail}</td>
                      <td>{a.PlanName}</td>
                      <td><StatusTag value={a.State} /></td>
                      <td><StatusTag value={a.SubscriptionStatus} /></td>
                      <td>{formatDate(a.CreatedUtc)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
          <Pager pageNumber={result.PageNumber || page} totalPages={result.TotalPages} totalRecords={result.TotalRecords} onPage={setPage} />
        </div>
      )}
    </div>
  );
}
