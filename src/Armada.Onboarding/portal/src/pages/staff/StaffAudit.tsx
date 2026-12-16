import { useEffect, useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { listAudit } from '../../api/client';
import type { AuditEntry, PagedResult } from '../../api/types';
import { Alert, Loading } from '../../components/Alert';
import { AuditTable } from '../../components/AuditTable';
import { PageHeader } from '../../components/PageHeader';
import { Pager } from '../../components/Pager';
import { errorMessage } from '../../lib/format';

const PAGE_SIZE = 50;

export function StaffAudit() {
  const [params, setParams] = useSearchParams();
  const accountId = params.get('accountId') ?? '';
  const page = Number.parseInt(params.get('page') ?? '1', 10) || 1;
  const [filter, setFilter] = useState(accountId);
  const [result, setResult] = useState<PagedResult<AuditEntry> | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    listAudit(accountId, page, PAGE_SIZE).then((r) => { setResult(r); setError(null); }).catch((err) => setError(errorMessage(err)));
  }, [accountId, page]);

  function onFilter(e: FormEvent) {
    e.preventDefault();
    setParams(filter.trim() ? { accountId: filter.trim() } : {});
  }

  function goTo(p: number) {
    const next: Record<string, string> = { page: String(p) };
    if (accountId) next.accountId = accountId;
    setParams(next);
  }

  return (
    <div className="stack">
      <PageHeader title="Audit log" />
      <form onSubmit={onFilter} className="form form-inline">
        <div className="form-group">
          <label htmlFor="audit-account">Account ID</label>
          <input id="audit-account" value={filter} onChange={(e) => setFilter(e.target.value)} placeholder="acc_..." />
        </div>
        <button type="submit" className="btn btn-primary">Filter</button>
      </form>
      {error && <Alert tone="error">{error}</Alert>}
      {!result ? (!error && <Loading />) : (
        <div className="card">
          <AuditTable entries={result.Objects} showAccount />
          <Pager pageNumber={result.PageNumber || page} totalPages={result.TotalPages} totalRecords={result.TotalRecords} onPage={goTo} />
        </div>
      )}
    </div>
  );
}
