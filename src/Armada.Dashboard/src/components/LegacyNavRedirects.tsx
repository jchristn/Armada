import { useCallback, useEffect, useState } from 'react';
import { Link, Navigate, useLocation, useParams } from 'react-router-dom';
import { ApiError, getEmployeeByName } from 'armada-ai-client';
import { EmptyState, ErrorState, LoadingState } from './shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { conversationPath, EXECUTIVES_PATH } from '../lib/askNavigation';

/**
 * Redirects for the addresses that 2.x still keeps after a page moved: Ask Armada (now executives),
 * personas (now employees), planning and signals.
 * The addresses that 1.2.0 folded into tabs open Not Found since 2.0.0. Plain `<Navigate>` drops the query string and
 * router state, so these keep both.
 */

/**
 * Where a retired planning address goes: a session to the conversation it became (2.0.0 carried every session over as
 * an archived conversation with the same id), a vessel's planning to the conversations on that vessel, and anything
 * else to the executives. `vesselId` (or `vessel`) names the vessel; the other query parameters are kept.
 */
export function planningTarget(id: string | null | undefined, search: string, hash: string): string {
  if (id) return `${conversationPath(id)}${search}${hash}`;
  const params = new URLSearchParams(search);
  const vesselId = params.get('vesselId') ?? params.get('vessel');
  if (!vesselId) return `${EXECUTIVES_PATH}${search}${hash}`;
  params.delete('vesselId');
  params.delete('vessel');
  params.delete('tab');
  const query = params.toString();
  return `/vessels/${encodeURIComponent(vesselId)}${query ? `?${query}` : ''}#conversations`;
}

/** `/planning`, `/planning?vesselId=` and `/planning/:id`, by planningTarget. The router state is kept. */
export function PlanningRedirect() {
  const location = useLocation();
  const { id } = useParams();
  return <Navigate to={planningTarget(id, location.search, location.hash)} state={location.state} replace />;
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
