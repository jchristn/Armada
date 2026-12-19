import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, listEmployeeToolGrants, revokeToolServerGrant } from 'armada-ai-client';
import type { EmployeeToolGrant, EmployeeToolGrants } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { refusedInShadowRuns, toolServerHref } from '../../lib/toolServers';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import ConfirmDialog from '../shared/ConfirmDialog';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import GrantToolServerDialog from './GrantToolServerDialog';
import { EffectBadge } from './ToolServerBadges';
import '../artifacts/Artifacts.css';

/** The tool servers an employee may use besides Armada's own tools. */
export default function EmployeeToolServers({ employee, canChange }: { employee: { id: string; name: string }; canChange: boolean }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const [grants, setGrants] = useState<EmployeeToolGrants | null>(null);
  const [error, setError] = useState('');
  const [giving, setGiving] = useState(false);
  const [taking, setTaking] = useState<EmployeeToolGrant | null>(null);

  const load = useCallback(async () => {
    try {
      setGrants(await listEmployeeToolGrants(employee.id));
      setError('');
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The tool servers could not be read.')));
    }
  }, [employee.id, t]);
  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['employee.', 'authority.'], () => void load());

  async function take(grant: EmployeeToolGrant) {
    setTaking(null);
    try {
      await revokeToolServerGrant(employee.id, grant.toolServerId);
      pushToast('warning', t('{{employee}} no longer has {{server}}.', { employee: employee.name, server: grant.toolServerName }));
      void load();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The tool server could not be taken away.')));
    }
  }

  return (
    <section className="card employee-skills" aria-labelledby={`tool-servers-${employee.id}`}>
      <div className="authority-sections-head">
        <h3 id={`tool-servers-${employee.id}`}>{t('Tool servers')}</h3>
        {canChange && grants && <button type="button" className="btn btn-sm" onClick={() => setGiving(true)}>{t('Give a tool server')}</button>}
      </div>
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {!grants && !error && <LoadingState />}
      {grants?.grants.length === 0 && <p className="text-dim">{t('It uses Armada\'s own tools only.')}</p>}
      {grants && grants.grants.length > 0 && (
        <ul className="artifact-list">
          {grants.grants.map((grant) => (
            <li key={grant.toolServerId}>
              <Link to={toolServerHref(grant.toolServerId)} data-i18n-skip="true">{grant.toolServerName}</Link>
              <EffectBadge effectClass={grant.effectClass} />
              {refusedInShadowRuns(grant.effectClass) && <span className="text-dim">{t('Left out of shadow runs.')}</span>}
              {canChange && <button type="button" className="btn btn-sm" onClick={() => setTaking(grant)} aria-label={t('Take {{name}} away', { name: grant.toolServerName })}>{t('Take away')}</button>}
            </li>
          ))}
        </ul>
      )}
      {giving && <GrantToolServerDialog employee={employee} granted={grants?.grants.map((grant) => grant.toolServerId) ?? []} onClose={() => setGiving(false)}
        onGranted={(server) => { setGiving(false); void load(); pushToast('success', t('{{employee}} has {{server}} from its next run.', { employee: employee.name, server: server.name })); }} />}
      <ConfirmDialog open={taking !== null} title={t('Take {{name}} away?', { name: taking?.toolServerName ?? '' })} message={t('Runs that start from now on do not have it. A run under way keeps it.')} confirmLabel={t('Take away')} danger
        onConfirm={() => { if (taking) void take(taking); }} onCancel={() => setTaking(null)} />
    </section>
  );
}
