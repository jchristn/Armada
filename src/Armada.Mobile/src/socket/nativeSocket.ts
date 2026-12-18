import { CONTRACT_HEADER, CONTRACT_VERSION } from 'armada-ai-client/contract';
import type { SocketFactory, SocketLike } from 'armada-ai-client/socket';

/** The constructor React Native provides: `new WebSocket(url, protocols, { headers })`. */
export type NativeWebSocketCtor = new (
  url: string,
  protocols?: string | string[] | null,
  options?: { headers: Record<string, string> } | null,
) => SocketLike;

/** The header every connection of this app carries on its upgrade, as its requests do. */
export const CONTRACT_HEADERS: Readonly<Record<string, string>> = { [CONTRACT_HEADER]: CONTRACT_VERSION };

/** The platform's WebSocket, looked up at each connection. */
export function nativeWebSocket(): NativeWebSocketCtor {
  return (globalThis as unknown as { WebSocket: NativeWebSocketCtor }).WebSocket;
}

/** A direct connection to the Admiral. */
export const contractSocketFactory: SocketFactory = (url) => {
  const Ctor = nativeWebSocket();
  return new Ctor(url, null, { headers: { ...CONTRACT_HEADERS } });
};
