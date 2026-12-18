import { useState } from 'react';
import type { FreezeScope } from 'armada-ai-client/types/models';
import FreezeTable from '../components/freezes/FreezeTable';
import PlaceFreezeDialog from '../components/freezes/PlaceFreezeDialog';
import PageHeader from '../components/shared/PageHeader';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';

/** Settings > Guards: what is frozen now and what was, with the way to freeze everything. */
export default function Guards() {
  const { t } = useLocale();
  const { isAdmin, isTenantAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const [placing, setPlacing] = useState(false);
  const scopes: FreezeScope[] = [...(isTenantAdmin ? ['Tenant' as const] : []), ...(isAdmin ? ['Server' as const] : [])];
  return (
    <div>
      <PageHeader title={t('Freezes')} subtitle={t('A freeze holds work back until a person releases it. People place one, and so does Armada when work passes a limit. To freeze one employee, its team or one piece of work, open its page.')}
        actions={scopes.length > 0 && <button type="button" className="btn btn-sm btn-danger" onClick={() => setPlacing(true)}>{t('Freeze work')}</button>} />
      <FreezeTable tableKey="freezes" />
      {placing && <PlaceFreezeDialog scopes={scopes} onClose={() => setPlacing(false)} onPlaced={() => { setPlacing(false); pushToast('warning', t('Work is frozen.')); }} />}
    </div>
  );
}
