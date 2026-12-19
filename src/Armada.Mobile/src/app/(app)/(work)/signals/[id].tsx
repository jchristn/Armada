import { SignalRedirect } from '@/navigation/retiredRedirects';

/** /signals/:id: signals became events in 2.0.0, so an old link opens the event log. */
export default function Screen() {
  return <SignalRedirect />;
}
