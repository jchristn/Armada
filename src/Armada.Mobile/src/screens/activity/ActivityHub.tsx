import { useEffect } from 'react';
import { useRouter, useLocalSearchParams } from 'expo-router';
import { lineageHref } from '@dashboard/lib/lineages';
import { HubScreen, type HubTab } from '../../components/resource/Hub';
import { useLocale } from '../../i18n/LocaleContext';
import { param } from '../../resource/links';
import type { OperationsListProps } from '../operations/listTypes';
import { EventDetail } from '../operations/EventDetail';
import { EventsList } from '../operations/EventsList';
import { LineageDetail } from '../operations/LineageDetail';
import { LineagesList } from '../operations/LineagesList';
import { SignalDetail } from '../operations/SignalDetail';
import { SignalsList } from '../operations/SignalsList';
import { AgentActsList } from './AgentActsList';
import { ConcurrencyTab } from './ConcurrencyTab';
import { HistoryTab } from './HistoryTab';
import { JobsScreen } from './JobsScreen';
import { OperationsTab } from './OperationsTab';
import { RequestsTab } from './RequestsTab';
import { UsageView } from '../usage/UsageView';
import { TokenUsageTab } from './TokenUsageTab';

const eventRoute = (id: string) => `/events/${id}`;
const signalRoute = (id: string) => `/signals/${id}`;
const LineagesSource = ({ onSelect, selectedId }: OperationsListProps) => <LineagesList onOpen={onSelect} selectedId={selectedId} />;

/**
 * The Activity hub (/activity): All Activity (history), API Requests, Events, Signals, Agent Acts (what employees did without asking), Lineages, Token Usage, Concurrency (slot and gate waits), and Jobs (background
 * jobs; /jobs redirects to ?source=jobs), the active source in ?source= as on the dashboard (Needs You and the dashboard link here pre-filtered). All Activity also
 * takes the History page's query filters (?objectiveId=, ?vesselId=, ?sourceType=, ?postmortemOnly=, ?text=, ?actor=).
 */
export function ActivityHub() {
  const { t } = useLocale();
  const params = useLocalSearchParams<Record<string, string>>();
  const router = useRouter();
  useEffect(() => {
    if (params.source === 'limits' || params.source === 'usage-overview') router.setParams({ source: 'usage-limits' });
  }, [params.source, router]);
  const initial = {
    objectiveId: param(params.objectiveId) || undefined,
    vesselId: param(params.vesselId) || undefined,
    sourceType: param(params.sourceType) || undefined,
    text: param(params.text) || undefined,
    actor: param(params.actor) || undefined,
    postmortemOnly: param(params.postmortemOnly) === 'true' || undefined,
    showReadRequests: param(params.showReadRequests) === 'true' || undefined,
  };
  const defined = Object.fromEntries(Object.entries(initial).filter(([, v]) => v !== undefined));
  const tabs: HubTab[] = [
    { key: 'history', label: 'All Activity', render: () => <HistoryTab initial={defined} /> },
    { key: 'requests', label: 'API Requests', render: () => <RequestsTab /> },
    { key: 'events', label: 'Events', render: () => <OperationsTab List={EventsList} Detail={EventDetail} route={eventRoute} /> },
    { key: 'signals', label: 'Signals', render: () => <OperationsTab List={SignalsList} Detail={SignalDetail} route={signalRoute} /> },
    { key: 'agent-acts', label: 'Agent Acts', render: () => <AgentActsList /> },
    { key: 'lineages', label: 'Lineages', render: () => <OperationsTab List={LineagesSource} Detail={LineageDetail} route={lineageHref} /> },
    { key: 'usage-limits', label: 'Account Limits', render: () => <UsageView /> },
    { key: 'tokens', label: 'Token Usage', render: () => <TokenUsageTab /> },
    { key: 'concurrency', label: 'Concurrency', render: () => <ConcurrencyTab /> },
    { key: 'jobs', label: 'Jobs', render: () => <JobsScreen embedded /> },
  ];
  return <HubScreen title={t('Activity')} tabs={tabs} defaultKey="history" param="source" label={t('Activity sources')} testID="activity" />;
}
