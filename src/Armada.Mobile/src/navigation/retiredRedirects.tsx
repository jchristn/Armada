import { Redirect, useLocalSearchParams, type Href } from 'expo-router';
import { useEffect, useState } from 'react';
import { getEmployeeByName } from 'armada-ai-client';
import { LoadingState } from '../components/ui/States';
import { useLocale } from '../i18n/LocaleContext';
import { EMPLOYEES_PATH, employeePath, planningHref } from './hubLinks';

/**
 * Addresses that 2.0.0 retires keep opening their successor through 2.x (docs/DASHBOARD_NAVIGATION.md), so a bookmark or
 * a link in an old push still works. The redirects 1.x left behind are gone.
 */

type Params = Record<string, string | string[] | null | undefined>;

function first(value: string | string[] | null | undefined): string | null {
  return (Array.isArray(value) ? value[0] : value) || null;
}

/** Pure: /planning[/:id][?...] as the Planning tab, keeping the session id and every other query parameter. */
export function planningRedirectTarget(params: Params): string {
  const rest = Object.fromEntries(Object.entries(params).filter(([key]) => key !== 'id'));
  return planningHref(first(params.id) ?? first(params.session), rest);
}

export function PlanningRedirect() {
  const params = useLocalSearchParams<Record<string, string>>();
  return <Redirect href={planningRedirectTarget(params) as Href} />;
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
