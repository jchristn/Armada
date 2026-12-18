import { useEffect, useState } from 'react';
import { readPeople } from '../approvals/decisions';

/** Names of the people of the organization by user id; empty until read, and for a person who may not list them. */
export function usePeople(): ReadonlyMap<string, string> {
  const [people, setPeople] = useState<ReadonlyMap<string, string>>(new Map());
  useEffect(() => {
    let mounted = true;
    void readPeople().then((found) => { if (mounted) setPeople(found); });
    return () => { mounted = false; };
  }, []);
  return people;
}
