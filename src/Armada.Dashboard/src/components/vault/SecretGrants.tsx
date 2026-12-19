import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateSecretGrants, revokeSecretGrant } from 'armada-ai-client';
import type { PageParams, SecretGrant } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { dutyName } from '../../lib/duties';
import { GRANT_STATE_BADGE, grantDeliveryText, grantScopeText, type SecretGrantDraft } from '../../lib/secretGrants';
import { secretHref } from '../../lib/secrets';
import { containmentText } from '../../lib/serverWords';
import { useHarbors } from '../../lib/useHarbors';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { usePlaceNames } from '../../lib/usePlaceNames';
import { useServerTable } from '../../lib/useServerTable';
import ConfirmDialog from '../shared/ConfirmDialog';
import DataTable, { type DataTableColumn } from '../shared/DataTable';
import ErrorModal from '../shared/ErrorModal';
import { ErrorState } from '../shared/StateBlocks';
import WordBadge from '../shared/WordBadge';
import GrantSecretDialog from './GrantSecretDialog';
import './Vault.css';

interface SecretGrantsProps {
  /** Only the grants of one secret. */
  secretId?: string;
  /** Only what one employee receives, itself or for its tool servers. */
  employee?: { id: string; name: string };
  /** False for an employee that nothing can be given to, such as a retired one. */
  canGive?: boolean;
  /** Open the form at once with this in it, as a link to this screen asks. */
  start?: Partial<SecretGrantDraft> | null;
  onStartHandled?: () => void;
}

/** Who receives a secret, where, how, and what protects the value there. */
export default function SecretGrants({ secretId, employee, canGive = true, start, onStartHandled }: SecretGrantsProps) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const admin = isAdmin || isTenantAdmin;
  const { pushToast } = useNotifications();
  const { harborName } = useHarbors();
  const [ended, setEnded] = useState(false);
  const [giving, setGiving] = useState<Partial<SecretGrantDraft> | null>(null);
  const [taking, setTaking] = useState<SecretGrant | null>(null);
  const [error, setError] = useState('');
  const employeeId = employee?.id;
  const read = useCallback((page: PageParams) => enumerateSecretGrants({ ...page, secretId, employeeId, includeRevoked: ended }), [secretId, employeeId, ended]);
  const table = useServerTable(read, 'secret-grants', t('The grants could not be read.'));
  useLiveRefresh(['secret.', 'employee.'], () => void table.reload());
  const nameOf = usePlaceNames(table.rows.flatMap((row) => row.scopes));
  useEffect(() => { if (start && admin) { setGiving(start); onStartHandled?.(); } }, [start, admin, onStartHandled]);

  async function take(grant: SecretGrant) {
    setTaking(null);
    try {
      await revokeSecretGrant(grant.id);
      pushToast('warning', t('{{who}} no longer receives {{secret}}.', { who: grant.granteeName ?? '', secret: grant.secretName ?? '' }));
      void table.reload();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The grant could not be taken back.')));
    }
  }

  const columns: DataTableColumn<SecretGrant>[] = [
    ...(secretId ? [] : [{ key: 'secret', label: t('Secret'), required: true, interactive: true, render: (row: SecretGrant) => <Link to={secretHref(row.secretId)}><strong>{row.secretName ?? row.secretId}</strong></Link> }]),
    {
      key: 'who', label: t('Who receives it'), required: true, interactive: true, defaultHidden: !!employee,
      render: (row) => (row.employeeId ? <Link to={`/employees/${encodeURIComponent(row.employeeId)}?tab=authority`}>{row.granteeName ?? row.employeeId}</Link>
        : row.workflowProfileId ? <><Link to={`/workflow-profiles/${encodeURIComponent(row.workflowProfileId)}`}>{row.granteeName ?? row.workflowProfileId}</Link><div className="text-dim">{t('Checks of a workflow profile')}</div></> : row.granteeName ?? '-'),
    },
    { key: 'where', label: t('Where'), render: (row) => <>{grantScopeText(t, row.scopes, nameOf, (duty) => dutyName(duty, t))}{row.harborId && <div className="text-dim">{t('also sent to {{harbor}}', { harbor: harborName(row.harborId) })}</div>}</> },
    { key: 'how', label: t('How'), render: (row) => <>{grantDeliveryText(t, row)}{row.keyReach && <div className="text-dim">{t('The key reaches: {{reach}}', { reach: row.keyReach })}</div>}{row.delegable && <div className="text-dim">{t('may be passed on')}</div>}</> },
    { key: 'protection', label: t('What protects it'), className: 'grant-protection', render: (row) => (row.containment ? <span className="text-dim">{containmentText(t, row.containment)}</span> : '-') },
    { key: 'used', label: t('Last used'), cellClassName: 'text-dim cell-nowrap', cellTitle: (row) => formatDateTime(row.lastUsedUtc), render: (row) => (row.lastUsedUtc ? formatRelativeTime(row.lastUsedUtc) : t('Never')) },
    { key: 'ends', label: t('Ends'), cellClassName: 'text-dim cell-nowrap', render: (row) => (row.expiresUtc ? formatDateTime(row.expiresUtc) : t('Until you take it back')) },
    { key: 'state', label: t('Status'), render: (row) => <WordBadge badge={GRANT_STATE_BADGE[row.state]} /> },
    ...(admin ? [{
      key: 'actions', label: t('Actions'), fixed: true, interactive: true, className: 'text-right',
      render: (row: SecretGrant) => row.state === 'Active' && <button type="button" className="btn btn-sm" onClick={() => setTaking(row)} aria-label={t('Take {{secret}} back from {{who}}', { secret: row.secretName ?? '', who: row.granteeName ?? '' })}>{t('Take back')}</button>,
    }] : []),
  ];

  const headingId = `secret-grants-${employeeId ?? secretId ?? 'all'}`;
  return (
    <section className={employee ? undefined : 'vault-section'} aria-labelledby={headingId}>
      <div className="authority-sections-head">
        <h3 id={headingId}>{employee ? t('Secrets its runs receive') : t('Who receives a secret')}</h3>
        {admin && canGive && <button type="button" className={`btn btn-sm${employee ? '' : ' btn-primary'}`} onClick={() => setGiving({ ...(secretId ? { secretId } : {}), ...(employeeId ? { employeeId } : {}) })}>{t('Give a secret')}</button>}
      </div>
      {table.error && <ErrorState message={table.error} onRetry={() => void table.reload()} />}
      <DataTable tableKey={employee ? 'employee-secret-grants' : 'secret-grants'} columns={columns} rows={table.rows} rowKey={(row) => row.id} pagination={table.pagination} loading={table.loading} onRefresh={table.reload} ariaLabel={employee ? t('Secrets its runs receive') : t('Who receives a secret')}
        toolbarExtra={<label className="table-toolbar-check"><input type="checkbox" checked={ended} onChange={(event) => setEnded(event.target.checked)} /> {t('Also ended ones')}</label>}
        emptyMessage={employee ? t('Its runs receive no secret.') : t('Nobody receives one. A run gets a secret only when you give it to its employee.')} />
      {table.rows.some((row) => row.containment) && (
        <div className="grant-protection-narrow">
          <h4>{t('What protects it')}</h4>
          <ul className="plain-list">{table.rows.filter((row) => row.containment).map((row) => <li key={row.id}><strong>{secretId ? row.granteeName : row.secretName}:</strong> {containmentText(t, row.containment!)}</li>)}</ul>
        </div>
      )}
      {giving && <GrantSecretDialog start={giving} employee={employee} onClose={() => setGiving(null)} onGranted={(grant) => { setGiving(null); pushToast('success', t('{{who}} receives {{secret}} from its next run.', { who: grant.granteeName ?? '', secret: grant.secretName ?? '' })); void table.reload(); }} />}
      <ConfirmDialog open={taking !== null} title={t('Take {{secret}} back from {{who}}?', { secret: taking?.secretName ?? '', who: taking?.granteeName ?? '' })} danger confirmLabel={t('Take back')}
        message={t('Later runs do not receive it. A run that has the value keeps it until it ends, and whoever it was passed on to loses it too. If somebody misused the key, replace it as well.')}
        onConfirm={() => { if (taking) void take(taking); }} onCancel={() => setTaking(null)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </section>
  );
}
