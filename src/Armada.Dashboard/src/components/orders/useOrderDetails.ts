import { useEffect, useRef, useState } from 'react';
import { getStandingOrder } from 'armada-ai-client';
import type { StandingOrder, StandingOrderDetail } from 'armada-ai-client/types/models';

/** The latest wakes of the orders on screen, by id. An order is read again only after it woke or changed. */
export function useOrderDetails(orders: readonly StandingOrder[]): Record<string, StandingOrderDetail> {
  const [details, setDetails] = useState<Record<string, StandingOrderDetail>>({});
  const read = useRef(new Map<string, string>());
  const key = orders.map((order) => `${order.id}=${order.lastWakeId ?? ''}/${order.lastUpdateUtc}`).join('|');
  useEffect(() => {
    for (const entry of key.split('|').filter(Boolean)) {
      const [id, version] = entry.split('=');
      if (read.current.get(id) === version) continue;
      read.current.set(id, version);
      getStandingOrder(id).then((detail) => { if (read.current.get(id) === version) setDetails((current) => ({ ...current, [id]: detail })); }).catch(() => read.current.delete(id));
    }
  }, [key]);
  return details;
}
