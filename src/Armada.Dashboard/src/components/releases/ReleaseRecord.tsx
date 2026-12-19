import { useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, getReleaseAudit } from 'armada-ai-client';
import type { ReleaseAudit, ReleaseAuditActKind } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import EmployeeRef from '../employees/EmployeeRef';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import { saveBlob } from '../shared/saveBlob';

const ACT_TEXT: Record<ReleaseAuditActKind, string> = {
  Approval: 'Approval', Build: 'Built', Verify: 'Checked', Publish: 'Published', OtherStage: 'Another step', SecretDelivery: 'Key handed over', RegistryPush: 'Push to a registry', OutwardPost: 'Post outside', DependentUpdates: 'Dependents updated',
};

/** Who approved, built, checked and published a release, under which grant and on which host. Read when it is opened. */
export default function ReleaseRecord({ releaseId }: { releaseId: string }) {
  const { t, formatDateTime } = useLocale();
  const [record, setRecord] = useState<ReleaseAudit | null>(null);
  const [error, setError] = useState('');
  async function load() {
    try {
      setRecord(await getReleaseAudit(releaseId));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The record could not be read.')));
    }
  }

  return (
    <details className="card artifact-card" onToggle={(event) => { if (event.currentTarget.open && !record) void load(); }}>
      <summary>{t('Who did what')}</summary>
      {error ? <ErrorState message={error} onRetry={() => void load()} /> : !record ? <LoadingState /> : (
        <>
          {record.missing.length > 0 && <ul className="plain-list alert alert-info">{record.missing.map((sentence) => <li key={sentence}>{sentence}</li>)}</ul>}
          <div className="table-wrap"><table>
            <thead><tr><th scope="col">{t('When')}</th><th scope="col">{t('What')}</th><th scope="col">{t('Who')}</th><th scope="col">{t('With')}</th></tr></thead>
            <tbody>{record.acts.map((act, index) => (
              <tr key={index}>
                <td className="cell-nowrap">{formatDateTime(act.occurredUtc)}</td>
                <td><strong>{t(ACT_TEXT[act.kind] ?? act.kind)}</strong><div className="text-dim">{act.summary}</div>{act.url && <a href={act.url} target="_blank" rel="noreferrer">{t('See it there')}</a>}</td>
                <td>{act.employeeId ? <EmployeeRef name={act.employeeName ?? act.employeeId} id={act.employeeId} /> : act.personName ?? act.personId ?? '-'}</td>
                <td>{act.secretName && <div>{t('Secret')}: {act.secretName}</div>}{act.missionId && <div><Link to={`/missions/${encodeURIComponent(act.missionId)}`}>{t('Mission')}</Link></div>}{act.hash && <code className="release-hash text-dim">{act.hash}</code>}</td>
              </tr>
            ))}</tbody>
          </table></div>
          {record.acts.length === 0 && <p className="text-dim">{t('Nothing was done yet.')}</p>}
          <button type="button" className="btn btn-sm" onClick={() => saveBlob(new Blob([JSON.stringify(record, null, 2)], { type: 'application/json' }), `release-${record.version ?? releaseId}.json`)}>{t('Save as a file')}</button>
        </>
      )}
    </details>
  );
}
