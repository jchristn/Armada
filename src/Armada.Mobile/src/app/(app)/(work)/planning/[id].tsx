import { PlanningRedirect } from '@/navigation/retiredRedirects';

/** /planning/:id, an address 2.0.0 retires: the Planning tab of Dispatch with that session open. */
export default function Screen() {
  return <PlanningRedirect />;
}
