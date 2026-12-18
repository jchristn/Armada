import { useCallback, useEffect, useState } from 'react';
import { listUsers } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { UserMaster } from 'armada-ai-client/types/models';

/** How a person is shown: the name, or the email address. */
export function userLabel(user: Pick<UserMaster, 'firstName' | 'lastName' | 'email'>): string {
  return [user.firstName, user.lastName].filter(Boolean).join(' ') || user.email;
}

/** The people this account may see, once loaded. */
export function useUsers(): UserMaster[] {
  const [users, setUsers] = useState<UserMaster[]>([]);
  useEffect(() => {
    let active = true;
    listAll(listUsers).then((page) => { if (active) setUsers(page.objects); }).catch(() => undefined);
    return () => { active = false; };
  }, []);
  return users;
}

/** A person's name by id; null when it is not known. */
export function useUserNames(): (id: string | null | undefined) => string | null {
  const users = useUsers();
  return useCallback((id) => { const user = id ? users.find((candidate) => candidate.id === id) : undefined; return user ? userLabel(user) : null; }, [users]);
}
