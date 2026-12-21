import { lazy, Suspense, useState, type ReactNode } from 'react';
import CompanyStructureNotice from '../components/organization/CompanyStructureNotice';
import LoadingIndicator from '../components/shared/LoadingIndicator';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import { useLocale } from '../context/LocaleContext';

const OrgChart = lazy(() => import('./OrgChart'));
const Employees = lazy(() => import('./Employees'));
const Directory = lazy(() => import('./Directory'));
const EmployeeTemplates = lazy(() => import('./EmployeeTemplates'));
const Peers = lazy(() => import('./Peers'));
const StandingOrdersPanel = lazy(() => import('../components/orders/StandingOrdersPanel'));

/** Organization hub: who works here, who reports to whom, how to find them and what to hire from. An employee opens at /employees/:id. */
export default function OrganizationHub() {
  const { t } = useLocale();
  const [reorganized, setReorganized] = useState(0);
  const panel = (node: ReactNode) => <Suspense fallback={<LoadingIndicator label={t('Loading...')} />}>{node}</Suspense>;
  const tabs: TabDef[] = [
    { key: 'chart', label: 'Org Chart', tooltip: 'Who reports to whom, how each employee is doing, and Move To.', render: () => panel(<OrgChart />) },
    { key: 'employees', label: 'Employees', tooltip: 'Everyone who can be given work, with duties, manager and status. Create and edit them here.', render: () => panel(<Employees />) },
    { key: 'directory', label: 'Directory', tooltip: 'Find who can do a kind of work, by duty, skill, tag or words.', render: () => panel(<Directory />) },
    { key: 'templates', label: 'Templates', tooltip: 'Job descriptions to hire from, with the library of roles that ships with Armada.', render: () => panel(<EmployeeTemplates />) },
    { key: 'orders', label: 'Standing Orders', tooltip: 'Duties that employees keep without being asked.', render: () => panel(<StandingOrdersPanel />) },
    { key: 'peers', label: 'Peers', tooltip: 'Agents outside Armada: those that send tasks here, and those that take work from here.', render: () => panel(<Peers />) },
  ];
  return (
    <>
      <CompanyStructureNotice onApplied={() => setReorganized((count) => count + 1)} />
      {/* A reorganization changes what every tab shows, so they are read again. */}
      <Tabs key={reorganized} tabs={tabs} defaultTabKey="chart" ariaLabel="Organization sections" />
    </>
  );
}
