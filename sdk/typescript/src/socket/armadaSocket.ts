import { CONTRACT_HEADER, CONTRACT_VERSION } from '../contract.ts';

/**
 * The client's WebSocket connection, kept free of React so it can be unit-tested with a fake socket.
 *
 * - The server requires authentication at upgrade; browsers cannot set `Authorization` on a WebSocket, so the
 *   current session token travels as the `token` query parameter.
 * - Dropped connections reconnect after growing pauses (up to 2s, 4s, 8s, ... 30s). Each pause is drawn from its
 *   upper half, so the clients of an Admiral that dropped all of them do not return at the same moment. The pauses
 *   start over only after a connection stayed open for 30s: one that is closed at once keeps growing them.
 * - Every open after the first is reported through `onReconnected` so pages can refetch what they missed.
 */

export interface SocketLike {
  readyState: number;
  send: (data: string) => void;
  close: () => void;
  onopen: ((ev: unknown) => void) | null;
  onmessage: ((ev: { data: unknown }) => void) | null;
  onclose: ((ev: unknown) => void) | null;
  onerror: ((ev: unknown) => void) | null;
}

/**
 * Opens a socket. `headers` holds the client's contract version for a host whose WebSocket can send headers on the
 * upgrade (Node, React Native). A browser's cannot, and ignores it: there the REST client makes the contract check.
 */
export type SocketFactory = (url: string, headers?: Record<string, string>) => SocketLike;

export interface ArmadaSocketOptions {
  /** Builds the URL for each connection attempt, so a refreshed token is picked up on reconnect. */
  url: () => string;
  onMessage: (data: unknown) => void;
  onStatus?: (connected: boolean) => void;
  onReconnected?: () => void;
  factory?: SocketFactory;
  schedule?: (fn: () => void, ms: number) => unknown;
  cancel?: (handle: unknown) => void;
  random?: () => number;
  /** The clock, in milliseconds (default `Date.now`). */
  now?: () => number;
  /** The longest first pause (default `RECONNECT_BASE_MS`). */
  reconnectBaseMs?: number;
  /** The longest pause of all (default `RECONNECT_MAX_MS`). */
  reconnectMaxMs?: number;
}

/** WebSocket readyState for an open socket (the constant is not available in every test environment). */
const OPEN = 1;

export const RECONNECT_BASE_MS = 2000;
export const RECONNECT_MAX_MS = 30000;
/** How long a connection stays open before the pauses start over. */
export const RECONNECT_STABLE_MS = 30000;

/** `ws(s)://host/ws?token=...`, matching the page protocol; the token is omitted when there is none. */
export function buildSocketUrl(location: { protocol: string; host: string }, token: string | null | undefined): string {
  const protocol = location.protocol === 'https:' ? 'wss:' : 'ws:';
  const base = `${protocol}//${location.host}/ws`;
  return token ? `${base}?token=${encodeURIComponent(token)}` : base;
}

/**
 * The socket URL for a server given by its base URL (`https://host:port/prefix`), for hosts that are not served
 * by the Admiral (the mobile app). Any path prefix is kept, so a relayed server keeps its relay path.
 */
export function buildSocketUrlForServer(baseUrl: string, token: string | null | undefined): string {
  const match = /^(https?):\/\/([^/?#]+)([^?#]*)/i.exec(baseUrl.trim());
  if (!match) throw new Error('Server URL must start with http:// or https://');
  const protocol = match[1].toLowerCase() === 'https' ? 'wss:' : 'ws:';
  const prefix = match[3].replace(/\/+$/, '');
  const base = `${protocol}//${match[2]}${prefix}/ws`;
  return token ? `${base}?token=${encodeURIComponent(token)}` : base;
}

/** Delay before reconnect attempt `attempt` (0-based): drawn from the upper half of a pause that doubles up to the cap. */
export function reconnectDelay(attempt: number, random: () => number = Math.random, baseMs = RECONNECT_BASE_MS, maxMs = RECONNECT_MAX_MS): number {
  const safeAttempt = Math.max(0, Math.min(attempt, 10));
  const longest = Math.min(maxMs, baseMs * 2 ** safeAttempt);
  return Math.round(longest * (0.5 + random() * 0.5));
}

export class ArmadaSocket {
  private readonly options: ArmadaSocketOptions;
  private socket: SocketLike | null = null;
  private timer: unknown = null;
  private attempt = 0;
  private opened = false;
  private openedAt: number | null = null;
  private stopped = true;

  constructor(options: ArmadaSocketOptions) {
    this.options = options;
  }

  /** Open the connection (no-op when already started). */
  start(): void {
    if (!this.stopped) return;
    this.stopped = false;
    this.connect();
  }

  /** Close the connection and stop reconnecting. */
  stop(): void {
    this.stopped = true;
    this.clearTimer();
    const socket = this.socket;
    this.socket = null;
    if (socket) {
      socket.onclose = null;
      socket.onerror = null;
      socket.onmessage = null;
      socket.onopen = null;
      try { socket.close(); } catch { /* already closed */ }
    }
    this.opened = false;
    this.openedAt = null;
    this.attempt = 0;
    this.options.onStatus?.(false);
  }

  /** Send a JSON command when connected; dropped silently otherwise. */
  send(data: unknown): void {
    if (this.socket && this.socket.readyState === OPEN) this.socket.send(JSON.stringify(data));
  }

  get connected(): boolean {
    return !!this.socket && this.socket.readyState === OPEN;
  }

  private connect(): void {
    if (this.stopped) return;
    const factory: SocketFactory = this.options.factory ?? ((url) => new WebSocket(url) as unknown as SocketLike);
    let socket: SocketLike;
    try {
      socket = factory(this.options.url(), { [CONTRACT_HEADER]: CONTRACT_VERSION });
    } catch {
      this.scheduleReconnect();
      return;
    }
    this.socket = socket;

    socket.onopen = () => {
      if (this.stopped || this.socket !== socket) { try { socket.close(); } catch { /* ignore */ } return; }
      const isReconnect = this.opened;
      this.opened = true;
      this.openedAt = this.now();
      this.options.onStatus?.(true);
      socket.send(JSON.stringify({ Route: 'subscribe' }));
      if (isReconnect) this.options.onReconnected?.();
    };

    socket.onmessage = (event) => {
      if (typeof event.data !== 'string') return;
      let parsed: unknown;
      try { parsed = JSON.parse(event.data); } catch { return; }
      this.options.onMessage(parsed);
    };

    socket.onclose = () => {
      if (this.socket !== socket) return;
      this.socket = null;
      this.options.onStatus?.(false);
      this.scheduleReconnect();
    };

    socket.onerror = () => {
      this.options.onStatus?.(false);
    };
  }

  private scheduleReconnect(): void {
    if (this.stopped) return;
    this.clearTimer();
    if (this.openedAt !== null && this.now() - this.openedAt >= RECONNECT_STABLE_MS) this.attempt = 0;
    this.openedAt = null;
    const delay = reconnectDelay(this.attempt, this.options.random, this.options.reconnectBaseMs, this.options.reconnectMaxMs);
    this.attempt += 1;
    const schedule = this.options.schedule ?? ((fn: () => void, ms: number) => setTimeout(fn, ms));
    this.timer = schedule(() => { this.timer = null; this.connect(); }, delay);
  }

  private now(): number {
    return (this.options.now ?? Date.now)();
  }

  private clearTimer(): void {
    if (this.timer === null) return;
    const cancel = this.options.cancel ?? ((handle: unknown) => clearTimeout(handle as ReturnType<typeof setTimeout>));
    cancel(this.timer);
    this.timer = null;
  }
}
