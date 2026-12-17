import { lazy, Suspense, type ReactNode } from 'react';
import LoadingIndicator from '../components/shared/LoadingIndicator';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import { useLocale } from '../context/LocaleContext';

const OrgChart = lazy(() => import('./OrgChart'));
const Employees = lazy(() => import('./Employees'));

/** Organization hub: who works here and who reports to whom. An employee opens at /employees/:id. */
export default function OrganizationHub() {
  const { t } = useLocale();
  const panel = (node: ReactNode) => <Suspense fallback={<LoadingIndicator label={t('Loading...')} />}>{node}</Suspense>;
  const tabs: TabDef[] = [
    { key: 'chart', label: 'Org Chart', tooltip: 'Who reports to whom, as a tree you can open and close.', render: () => panel(<OrgChart />) },
    { key: 'employees', label: 'Employees', tooltip: 'Everyone who can be given work, with duties, manager and status. Create and edit them here.', render: () => panel(<Employees />) },
  ];
  return <Tabs tabs={tabs} defaultTabKey="chart" ariaLabel="Organization sections" />;
}
