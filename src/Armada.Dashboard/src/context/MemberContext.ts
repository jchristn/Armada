import { createContext, useContext } from 'react';

/** Whether the signed-in person is a member: somebody who administers neither the tenant nor the server. */
export const MemberContext = createContext(false);

/** True for a person whom the server refuses what only an administrator may do, so that the page does not offer it. */
export function useIsMember(): boolean {
  return useContext(MemberContext);
}
