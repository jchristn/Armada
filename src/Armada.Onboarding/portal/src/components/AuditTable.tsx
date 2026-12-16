import type { AuditEntry } from '../api/types';
import { formatDateTime } from '../lib/format';

export function AuditTable({ entries, showAccount }: { entries: AuditEntry[]; showAccount?: boolean }) {
  if (entries.length === 0) return <p className="dim">No audit entries.</p>;
  return (
    <div className="table-wrap">
      <table>
        <thead><tr><th>When</th>{showAccount && <th>Account</th>}<th>Who</th><th>Action</th><th>Detail</th></tr></thead>
        <tbody>
          {entries.map((e) => (
            <tr key={e.Id}>
              <td>{formatDateTime(e.CreatedUtc)}</td>
              {showAccount && <td className="mono small">{e.AccountId}</td>}
              <td className="break">{e.Actor}</td>
              <td>{e.Action}</td>
              <td className="break">{e.Detail}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
