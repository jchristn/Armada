import { Redirect, useLocalSearchParams, type Href } from 'expo-router';
import { useEffect, useState } from 'react';
import { getEmployeeByName } from 'armada-ai-client';
import { LoadingState } from '../components/ui/States';
import { useLocale } from '../i18n/LocaleContext';
import { conversationHref, EMPLOYEES_PATH, employeePath, EXECUTIVES_PATH } from './hubLinks';

/**
 * Addresses that 2.0.0 retires keep opening their successor through 2.x (docs/DASHBOARD_NAVIGATION.md), so a bookmark or
 * a link in an old push still works. The redirects 1.x left behind are gone.
 */

type Params = Record<string, string | string[] | null | undefined>;

function first(value: string | string[] | null | undefined): string | null {
  return (Array.isArray(value) ? value[0] : value) || null;
}

/**
 * Pure: /planning opens the executives, and /planning/:id (or ?session=) the conversation the planning session became
 * (2.0.0 carried every session over as an archived conversation with the same id), keeping the other query parameters.
 */
export function planningRedirectTarget(params: Params): string {
  const session = first(params.id) ?? first(params.session);
  const rest = Object.fromEntries(Object.entries(params).filter(([key]) => key !== 'id' && key !== 'session'));
  return session ? conversationHref(session, rest) : EXECUTIVES_PATH;
}

export function PlanningRedirect() {
  const params = useLocalSearchParams<Record<string, string>>();
  return <Redirect href={planningRedirectTarget(params) as Href} />;
}

/** /signals/:id: signals became events in 2.0.0, and a message keeps no address of its own. */
export function SignalRedirect() {
  return <Redirect href={'/activity?source=events' as Href} />;
}

/** /personas/:name: a persona became the employee of the same name. A name nobody has opens the list. */
export function PersonaRedirect() {
  const { t } = useLocale();
  const name = first(useLocalSearchParams<{ name?: string }>().name) ?? '';
  const [found, setFound] = useState<{ name: string; target: string } | null>(null);
  useEffect(() => {
    let cancelled = false;
    const done = (target: string) => { if (!cancelled) setFound({ name, target }); };
    Promise.resolve()
      .then(() => (name ? getEmployeeByName(name) : null))
      .then((employee) => done(employee?.id ? employeePath(employee.id) : EMPLOYEES_PATH))
      .catch(() => done(EMPLOYEES_PATH));
    return () => { cancelled = true; };
  }, [name]);
  if (found?.name === name) return <Redirect href={found.target as Href} />;
  return <LoadingState label={t('Loading...')} />;
}

/**
 * Pure: the phone has no Insights page (docs/MOBILE.md), but a report, the weekly digest and a pasted dashboard link name it.
 * They open the screen that shows those numbers.
 */
export function insightsRedirectTarget(params: Params): string {
  const tab = first(params.tab);
  if (tab === 'usage') return '/activity?source=tokens';
  if (tab === 'capacity') return '/activity?source=usage-limits';
  return '/organization?tab=chart';
}

/** /insights. */
export function InsightsRedirect() {
  return <Redirect href={insightsRedirectTarget(useLocalSearchParams<Record<string, string>>()) as Href} />;
}
