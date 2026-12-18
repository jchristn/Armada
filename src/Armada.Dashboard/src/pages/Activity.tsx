import { lazy, Suspense, useEffect, type ReactNode } from 'react';
import { useSearchParams } from 'react-router-dom';
import Tabs, { type TabDef } from '../components/shared/Tabs';

const History = lazy(() => import('./History'));
const RequestHistory = lazy(() => import('./RequestHistory'));
const Events = lazy(() => import('./Events'));
const Signals = lazy(() => import('./Signals'));
const TokenUsage = lazy(() => import('./TokenUsage'));
const Concurrency = lazy(() => import('../components/activity/ConcurrencyPanel'));
const AgentActs = lazy(() => import('../components/activity/AgentActs'));
const AgentTaskList = lazy(() => import('../components/activity/AgentTaskList'));
const LineageList = lazy(() => import('../components/activity/LineageList'));
const CaptainUsage = lazy(() => import('../components/usage/UsageActivityTabs').then((module) => ({ default: module.CaptainUsageTab })));

function panel(node: ReactNode): ReactNode {
  return <Suspense fallback={<p className="text-dim" style={{ padding: '1rem' }}>Loading...</p>}>{node}</Suspense>;
}

/**
 * Activity log. Unifies the four "what happened" surfaces behind one source
 * selector so an operator stops guessing which of History, Requests, Events, or
 * Signals to open. "All activity" is the cross-entity History superset; the
 * Requests source keeps its KPIs, activity chart, and request inspector modal;
 * Events and Signals keep their audit/message detail routes. The active source
 * lives in the URL (?source=), so Needs You and Dashboard links land here
 * pre-filtered. Background task outcomes are recorded in Events; the old Jobs destination redirects there.
 */
export default function Activity() {
  const [params, setParams] = useSearchParams();
  // Keep old account-limit and nested usage bookmarks on the consolidated page.
  const source = params.get('source');
  const legacyTab = params.get('tab');
  useEffect(() => {
    if (source === 'jobs') {
      const next = new URLSearchParams(params);
      next.set('source', 'events');
      setParams(next, { replace: true });
      return;
    }
    const nested = (!source || source === 'tokens') && (legacyTab === 'overview' || legacyTab === 'limits');
    if (source === 'usage-limits' || nested) {
      const next = new URLSearchParams(params);
      next.set('source', 'usage-overview');
      if (source === 'usage-limits' || legacyTab === 'limits') next.set('section', 'account-limits');
      next.delete('tab');
      setParams(next, { replace: true });
    }
  }, [source, legacyTab, params, setParams]);
  const tabs: TabDef[] = [
    { key: 'history', label: 'All Activity', tooltip: 'One timeline of everything that happened: missions, voyages, merges, deployments, and more.', render: () => panel(<History />) },
    { key: 'requests', label: 'API Requests', tooltip: 'REST API requests the server received, with method, path, status, and timing.', render: () => panel(<RequestHistory />) },
    { key: 'events', label: 'Events', tooltip: 'The server\'s event log: state changes such as missions starting, finishing, or failing.', render: () => panel(<Events />) },
    { key: 'signals', label: 'Signals', tooltip: 'Messages sent between the Admiral and captains.', render: () => panel(<Signals />) },
    { key: 'tokens', label: 'Token Usage', tooltip: 'Model tokens and cost used by captains, by day, captain, vessel, and model.', render: () => panel(<TokenUsage />) },
    { key: 'usage-overview', label: 'Captain Usage', render: () => panel(<CaptainUsage />) },
    { key: 'concurrency', label: 'Concurrency', tooltip: 'How long missions waited for a free slot and on what: captain, voyage, vessel and global limits, and dependencies.', render: () => panel(<Concurrency />) },
    { key: 'agent-acts', label: 'Agent Acts', tooltip: 'What employees did on their own, with the permission that allowed it.', render: () => panel(<AgentActs />) },
    { key: 'tasks', label: 'Tasks', tooltip: 'What people, employees and agents outside Armada asked your employees for.', render: () => panel(<AgentTaskList />) },
    { key: 'lineages', label: 'Lineages', tooltip: 'Each piece of work with everything it caused, from the first request to the last mission.', render: () => panel(<LineageList />) },
  ];

  return <Tabs tabs={tabs} param="source" defaultTabKey="history" ariaLabel="Activity sources" />;
}
