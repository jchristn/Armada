import { AskProvider } from '../../../ask/AskContext';
import { useLegacyServer } from '../../../contract/legacy/server';
import { TabStack } from '../../../navigation/TabStack';

export const unstable_settings = { initialRouteName: 'executives/index' };

/** The Executives tab: one AskProvider (the executive, captains, quick actions, the live conversation list) for every screen in the stack. */
export default function Layout() {
  // A 1.x Admiral has no executives to read; the stack then only says so.
  if (useLegacyServer()) return <TabStack />;
  return (
    <AskProvider>
      <TabStack />
    </AskProvider>
  );
}
