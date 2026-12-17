// The dashboard redirects /personas, an address 2.0.0 retired, to /organization?tab=employees.
import { RouteRedirect } from '@/navigation/RouteRedirect';

export default function Screen() {
  return <RouteRedirect pattern="/personas" />;
}
