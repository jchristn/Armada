import { HubScreen, type HubTab } from '../../components/resource/Hub';
import { useLocale } from '../../i18n/LocaleContext';
import { EmployeesTab } from './EmployeesTab';
import { OrgChartTab } from './OrgChartTab';

/** The Organization hub (/organization): the Org Chart and the Employees, with the active tab in ?tab=. */
export function OrganizationHub() {
  const { t } = useLocale();
  const tabs: HubTab[] = [
    { key: 'chart', label: 'Org Chart', render: () => <OrgChartTab /> },
    { key: 'employees', label: 'Employees', render: () => <EmployeesTab /> },
  ];
  return <HubScreen title={t('Organization')} tabs={tabs} defaultKey="chart" label={t('Organization sections')} testID="organization" />;
}
