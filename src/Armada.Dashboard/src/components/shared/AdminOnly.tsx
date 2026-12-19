import type { ReactNode } from 'react';
import { useIsMember } from '../../context/MemberContext';

/** Controls that the server refuses to a person without administrator rights. A member does not see them. */
export default function AdminOnly({ children }: { children: ReactNode }) {
  return useIsMember() ? null : <>{children}</>;
}
