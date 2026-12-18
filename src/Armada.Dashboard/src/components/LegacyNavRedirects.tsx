import { useCallback, useEffect, useState } from 'react';
import { Link, Navigate, useLocation, useParams } from 'react-router-dom';
import { ApiError, getEmployeeByName } from 'armada-ai-client';
import { EmptyState, ErrorState, LoadingState } from './shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { conversationPath } from '../lib/askNavigation';

/**
 * Redirects for the addresses that 2.x still keeps after a page moved: Ask Armada (now executives),
 * personas (now employees), planning and signals.
 * The addresses that 1.2.0 folded into tabs open Not Found since 2.0.0. Plain `<Navigate>` drops the query string and
 * router state, so these keep both: a Planning handoff that carries its draft in `location.state` arrives intact.
 */

/** `/planning` and `/planning/:id` -> Dispatch > Planning, keeping the session id, the query, and the router state. */
export function PlanningRedirect() {
  const location = useLocation();
  const { id } = useParams();
  const params = new URLSearchParams(location.search);
  params.delete('tab');
  const next = new URLSearchParams({ tab: 'planning' });
  if (id) next.set('session', id);
  params.forEach((value, key) => next.set(key, value));
  return <Navigate to={`/dispatch?${next.toString()}`} state={location.state} replace />;
}

/** `/ask/:conversationId` -> the conversation that the thread became; it kept its id. */
export function ConversationRedirect() {
  const location = useLocation();
  const { conversationId = '' } = useParams();
  return <Navigate to={`${conversationPath(conversationId)}${location.search}${location.hash}`} state={location.state} replace />;
}

/** Retired list URLs retain filters, hashes and navigation state while opening their canonical hub. */
export function LegacyPageRedirect({ to }: { to: string }) {
  const location = useLocation();
  const target = new URL(to, 'https://dashboard.invalid');
  const params = new URLSearchParams(location.search);
  target.searchParams.forEach((value, key) => params.set(key, value));
  const query = params.toString();
  return <Navigate to={`${target.pathname}${query ? `?${query}` : ''}${target.hash || location.hash}`} state={location.state} replace />;
}

/** `/personas/:name` -> the employee that the persona became, found by its name. */
export function PersonaRedirect() {
  const { t } = useLocale();
  const { name = '' } = useParams();
  const [employeeId, setEmployeeId] = useState<string | null>(null);
  const [problem, setProblem] = useState<'missing' | 'failed' | null>(null);

  const resolve = useCallback(async () => {
    setProblem(null);
    try {
      setEmployeeId((await getEmployeeByName(name)).id);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : 'failed');
    }
  }, [name]);
  useEffect(() => { void resolve(); }, [resolve]);

  if (employeeId) return <Navigate to={`/employees/${encodeURIComponent(employeeId)}`} replace />;
  if (problem === 'failed') return <ErrorState message={t('Failed to load employee.')} onRetry={() => void resolve()} />;
  if (problem === 'missing') {
    return (
      <EmptyState title={t('Employee not found.')} actions={<Link className="btn btn-primary" to="/organization?tab=employees">{t('Open Employees')}</Link>}>
        {t('Personas became employees in Armada 2.0.0, and no employee is called {{name}}.', { name })}
      </EmptyState>
    );
  }
  return <LoadingState />;
}
