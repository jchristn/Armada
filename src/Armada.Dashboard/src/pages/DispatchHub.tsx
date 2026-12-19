import { lazy, Suspense, type ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import Tabs, { type TabDef } from '../components/shared/Tabs';
import MemberNote from '../components/shared/MemberNote';
import { useIsMember } from '../context/MemberContext';
import { planningTarget } from '../components/LegacyNavRedirects';

const Dispatch = lazy(() => import('./Dispatch'));
const Objectives = lazy(() => import('./Objectives'));

function panel(node: ReactNode): ReactNode {
  return <Suspense fallback={<p className="text-dim" style={{ padding: '1rem' }}>Loading...</p>}>{node}</Suspense>;
}

/**
 * Dispatch surface. Backlog is the intake step that feeds Dispatch, so they read as one workflow: Dispatch is the
 * default view and Backlog is a tab. Planning happens in a conversation on the vessel (2.0.0): the retired
 * ?tab=planning address opens the vessel's conversations when it names a vessel and the executives otherwise, and
 * ?tab=planning&session={id} opens the conversation the session became.
 */
export default function DispatchHub() {
  const member = useIsMember();
  const location = useLocation();
  const params = new URLSearchParams(location.search);
  if (params.get('tab') === 'planning') {
    const session = params.get('session');
    params.delete('tab');
    params.delete('session');
    const rest = params.toString();
    return <Navigate to={planningTarget(session, session ? '' : rest ? `?${rest}` : '', '')} state={location.state} replace />;
  }

  const tabs: TabDef[] = [
    { key: 'dispatch', label: 'Dispatch', tooltip: 'Describe work and send it to captains as one or more missions on a vessel.', render: () => member ? <MemberNote start /> : panel(<Dispatch />) },
    { key: 'backlog', label: 'Backlog', tooltip: 'Work you have captured but not dispatched yet, which you can scope, plan in a conversation, and order.', render: () => panel(<Objectives />) },
  ];

  return <Tabs tabs={tabs} defaultTabKey="dispatch" ariaLabel="Dispatch sections" />;
}
