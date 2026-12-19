import { useEffect, useState } from 'react';
import { listRegistries } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { PackageRegistry } from 'armada-ai-client/types/models';

/** Every registry the viewer may see; null until they are read, and empty when they cannot be. */
export function useRegistries(): PackageRegistry[] | null {
  const [registries, setRegistries] = useState<PackageRegistry[] | null>(null);
  useEffect(() => {
    let active = true;
    listAll(listRegistries).then((page) => { if (active) setRegistries(page.objects); }).catch(() => { if (active) setRegistries([]); });
    return () => { active = false; };
  }, []);
  return registries;
}
