import { PlanningRedirect } from '@/navigation/retiredRedirects';

/** /planning, an address 2.0.0 retires: the Planning tab of Dispatch, keeping the query. */
export default function Screen() {
  return <PlanningRedirect />;
}
