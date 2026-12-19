import Budgets from '../components/guards/Budgets';
import Freezes from '../components/guards/Freezes';
import GuardLimits from '../components/guards/GuardLimits';
import GuardTrips from '../components/guards/GuardTrips';
import PageHeader from '../components/shared/PageHeader';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import { useLocale } from '../context/LocaleContext';

const VIEWS: TabDef[] = [
  { key: 'freezes', label: 'Freezes', tooltip: 'What is frozen, who froze it and why, and the way to release it.', render: () => <Freezes /> },
  { key: 'limits', label: 'Limits', tooltip: 'Every limit, the number in force for anybody, and the way to change it.', render: () => <GuardLimits /> },
  { key: 'trips', label: 'What limits stopped', tooltip: 'Each time a limit stopped something, with what led to it.', render: () => <GuardTrips /> },
  { key: 'budgets', label: 'Budgets', tooltip: 'Amounts of tokens, cost or a login that you allow. There are none until you set one.', render: () => <Budgets /> },
];

/** Settings > Guards: what is frozen, the limits that stop work, what they stopped, and budgets. */
export default function Guards() {
  const { t } = useLocale();
  return (
    <div>
      <PageHeader title={t('Guards')} subtitle={t('Guards stop work that runs in circles, grows without end or uses more than you allow.')} />
      <Tabs param="view" tabs={VIEWS} ariaLabel="Guard sections" />
    </div>
  );
}
