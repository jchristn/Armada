import { useAuth } from '../../auth/AuthContext';
import { contractMode, isLegacyServer } from '../serverContract';
import { legacyPathWorks } from './routes';

/**
 * THE BRIDGE TO A 1.x ADMIRAL, and where it ends.
 *
 * Phones update themselves, so the 2.0.0 app also meets Admirals still on 1.x. For those this folder keeps the essentials
 * working on the old surface (docs/api-surface-1.0.json): sign-in, Needs You with approve and deny, the status of
 * missions and voyages, and pushes. It goes whole in the first 2.x minor after 2.0.0. To remove it:
 *   1. delete this folder;
 *   2. take its imports and the branches on them out of the files below, which are all that use it;
 *   3. in serverContract.ts drop `isLegacyServer`, send an older Admiral to UpdateAppScreen.tsx with a text that says to
 *      update the server, and drop `mapRequest` and `mapResponse` from sdk/typescript (nothing else sets them).
 * contract.test.tsx fails when another file starts to use this folder without being listed here:
 *   app/(app)/(ask)/_layout.tsx
 *   app/(app)/_layout.tsx
 *   app/_layout.tsx
 *   app/index.tsx
 *   approvals/actions.ts
 *   approvals/decisions.ts
 *   components/app/AccountLanguagePicker.tsx
 *   components/app/DefaultCredentialsBanner.tsx
 *   components/approvals/ApprovalCard.tsx
 *   components/approvals/ProposalCard.tsx
 *   components/cliPermissions/CliPermissionCard.tsx
 *   contract/serverContract.ts
 *   navigation/TabStack.tsx
 *   navigation/useOpenWhatChanged.ts
 *   push/NotificationSettingsSection.tsx
 *   push/PushResponseHandler.tsx
 *   push/payload.ts
 *   push/pushApi.ts
 *   push/types.ts
 *   screens/NeedsYouScreen.tsx
 *   screens/PasswordChangeScreen.tsx
 *   screens/PreferencesScreen.tsx
 *   screens/SignInScreen.tsx
 *   screens/operations/MissionDetail.tsx
 *   screens/operations/MissionsHubScreen.tsx
 *   screens/operations/VoyageDetail.tsx
 *   screens/operations/VoyagesList.tsx
 */

/** Whether the active server is a 1.x Admiral, for components. Code outside React asks `isLegacyServer`. */
export function useLegacyServer(): boolean {
  const { contract } = useAuth();
  return contractMode(contract) === 'legacy';
}

/** Whether a link opens something on the active server. On a 1.x Admiral most screens only say that they need 2.0. */
export function opensHere(path: string): boolean {
  return !isLegacyServer() || legacyPathWorks(path);
}

export { isLegacyServer };
