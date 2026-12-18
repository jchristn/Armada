import { AskProvider } from '../../../ask/AskContext';
import { TabStack } from '../../../navigation/TabStack';

export const unstable_settings = { initialRouteName: 'executives/index' };

/** The Executives tab: one AskProvider (the executive, captains, quick actions, the live conversation list) for every screen in the stack. */
export default function Layout() {
  return (
    <AskProvider>
      <TabStack />
    </AskProvider>
  );
}
