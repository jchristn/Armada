import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { listSupportCases } from '../api/client';
import type { SupportCase } from '../api/types';
import { Alert, Loading } from '../components/Alert';
import { PageHeader } from '../components/PageHeader';
import { StatusTag } from '../components/StatusTag';
import { useSession } from '../context/SessionContext';
import { errorMessage, formatDate } from '../lib/format';
import { categoryLabel } from '../lib/support';

export function SupportList() {
  const { session, config } = useSession();
  const [cases, setCases] = useState<SupportCase[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    listSupportCases().then(setCases).catch((err) => setError(errorMessage(err)));
  }, []);

  return (
    <div className="stack">
      <PageHeader title="Support" actions={<Link to="/support/new" className="btn btn-primary">Open a case</Link>}
        subtitle={config?.SupportEmail ? <>You can also write to <a href={`mailto:${config.SupportEmail}`}>{config.SupportEmail}</a>.</> : undefined} />
      {error && <Alert tone="error">{error}</Alert>}
      {!cases ? (!error && <Loading />) : cases.length === 0 ? <p className="dim">No cases yet.</p> : (
        <div className="card table-wrap">
          <table>
            <thead><tr><th>Subject</th><th>Category</th>{session?.IsTenantAdmin && <th>Opened by</th>}<th>Status</th><th>Updated</th></tr></thead>
            <tbody>
              {cases.map((c) => (
                <tr key={c.Id}>
                  <td><Link to={`/support/${encodeURIComponent(c.Id)}`}>{c.Subject}</Link></td>
                  <td>{categoryLabel(c.Category)}</td>
                  {session?.IsTenantAdmin && <td className="break">{c.UserEmail}</td>}
                  <td><StatusTag value={c.Status} /></td>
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
