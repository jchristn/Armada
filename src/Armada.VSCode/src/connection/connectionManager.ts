/*
 * The connection to one Admiral (VSCODE_EXTENSION_PLAN.md 4.4, modeled on Mux's src/server/lifecycle.ts):
 *
 * 1. Endpoints come from what the machine already has (endpoints.ts): a running Harbor's Admiral
 *    (~/.armada-harbor/settings.json) and the TUI's server profiles (~/.armada/tui.json) with the sign-in the TUI
 *    stored for each. Nothing is configured in VS Code settings.
 * 2. Startup connects with no prompt: to the endpoint last picked with "Armada: Connect", else to the first
 *    discovered endpoint that answers and accepts one of its credentials.
 * 3. "Armada: Connect" is the one connect command: a picker of the discovered endpoints plus "Enter an Admiral
 *    URL...". The person signs in (password, one-time code or personal token) only when nothing stored works, and the
 *    session or token is then kept in SecretStorage for that URL.
 * 4. Each attempt probes GET /api/v1/status/health, checks the contract major, then proves a credential with
 *    GET /api/v1/whoami and sets the role context keys. Concurrent callers share one in-flight attempt.
 *
 * Starting an Admiral is not done here yet; it needs the bundled binaries (plan 4.7).
 */

import * as vscode from 'vscode';
import { ApiError, authenticate, changePassword, lookupTenants, whoami } from 'armada-ai-client';
import type { AuthenticateRequest, WhoAmIResult } from 'armada-ai-client/types/models';
import { ArmadaSettings, readSettings } from '../config';
import { describeError, NotConnectedError } from '../transport/errors';
import { CONTRACT_HEADERS, HostCredential, normalizeBaseUrl, readHealth, useAdmiral, useSignedInUser } from '../transport/hostClient';
import { checkContract } from './contract';
import { AdmiralEndpoint, canonicalBaseUrl, discoverEndpoints, EndpointCredential } from './endpoints';
import { isLoopbackUrl } from './localDiscovery';
import { t, tf } from '../i18n';

/** The administrator every installation starts with (Armada.Core Constants.DefaultUserEmail). */
const DEFAULT_ADMIN_EMAIL = 'admin@armada';

/** Context key: connected to an Admiral. */
export const CONNECTED_CONTEXT_KEY = 'armada.connected';

/** Context key: the connection phase (disconnected, connecting, connected, failed). */
export const STATE_CONTEXT_KEY = 'armada.connectionState';

/** Context key: the credential is a global administrator. */
export const GLOBAL_ADMIN_CONTEXT_KEY = 'armada.role.globalAdmin';

/** Context key: the credential is a tenant administrator (or a global administrator, as on the server). */
export const TENANT_ADMIN_CONTEXT_KEY = 'armada.role.tenantAdmin';

/** globalState key set by "Disconnect", so a restart does not reconnect until "Connect". */
export const MANUAL_DISCONNECT_KEY = 'armada.connection.manualDisconnect';

/** globalState key: the base URL last picked with "Armada: Connect"; startup reconnects to it. */
export const ENDPOINT_KEY = 'armada.connection.endpoint';

/** SecretStorage key of the session or token for an Admiral (JSON { secret, header }). */
export function credentialSecretKey(baseUrl: string): string {
  return `armada.credential:${canonicalBaseUrl(baseUrl)}`;
}

/** Connection phase. */
export type ConnectionPhase = 'disconnected' | 'connecting' | 'connected' | 'failed';

/** Why the last attempt failed. */
export type FailureKind = 'noAdmiral' | 'noCredential' | 'unreachable' | 'unauthorized' | 'incompatible' | 'error';

/** The Admiral being talked to. */
export interface ConnectionTarget {
  kind: 'local' | 'remote';
  baseUrl: string;
  /** "local" or host:port. */
  label: string;
  /** Where the endpoint was found (a settings file, a TUI profile, or entered). */
  source: string;
}

/** Who the credential is. */
export interface ConnectionIdentity {
  /** The signed-in user's id; null for a token that names no user. */
  userId: string | null;
  email: string | null;
  tenantId: string | null;
  tenantName: string | null;
  globalAdmin: boolean;
  tenantAdmin: boolean;
}

/** Snapshot of the connection. */
export interface ConnectionState {
  phase: ConnectionPhase;
  target?: ConnectionTarget;
  failure?: { kind: FailureKind; summary: string; message: string };
  serverVersion?: string | null;
  contractVersion?: string | null;
  identity?: ConnectionIdentity;
  /** What the credential in use is ("session for a@b.c"). */
  credentialOrigin?: string;
}

/** What surfaces need while connected. */
export interface ActiveConnection {
  target: ConnectionTarget;
  baseUrl: string;
  /** Tenant filter from armada.tenant, if any. */
  tenant: string | undefined;
  /** The dashboard base URL (armada.dashboardUrl, Harbor's DashboardUrl, or the Admiral's /dashboard). */
  dashboardUrl: string;
  /** The credential for the WebSocket `token` query parameter. */
  socketToken: string | undefined;
  /** The credential in use, for requests the extension sends itself (the API explorer). Never logged. */
  credential: HostCredential | undefined;
}

/** Diagnostics sink (the "Armada" log output channel). Never given a secret. */
export interface ConnectionLog {
  info(line: string): void;
  warn(line: string): void;
  error(line: string): void;
}

/** Host dependencies, injectable for tests. */
export interface ConnectionManagerDeps {
  secrets: vscode.SecretStorage;
  globalState?: vscode.Memento;
  log: ConnectionLog;
  getSettings?: () => ArmadaSettings;
  /** The endpoints this machine knows about, in priority order. */
  discover?: () => Promise<AdmiralEndpoint[]>;
  /** True when an Admiral answers its health route; used to annotate the picker. */
  probe?: (baseUrl: string) => Promise<boolean>;
}

interface Failure {
  kind: FailureKind;
  summary: string;
  message: string;
}

interface PickItem extends vscode.QuickPickItem {
  endpoint?: AdmiralEndpoint;
  enterUrl?: boolean;
}

/** Connection lifecycle for the extension. */
export class ConnectionManager implements vscode.Disposable {
  private readonly _Deps: ConnectionManagerDeps;
  private readonly _GetSettings: () => ArmadaSettings;
  private readonly _Discover: () => Promise<AdmiralEndpoint[]>;
  private readonly _Probe: (baseUrl: string) => Promise<boolean>;
  private readonly _OnDidChange = new vscode.EventEmitter<ConnectionState>();
  private _State: ConnectionState = { phase: 'disconnected' };
  private _Credential: HostCredential | undefined;
  private _Endpoint: AdmiralEndpoint | undefined;
  private _InFlight: Promise<Failure | undefined> | undefined;

  /** Fires after every state change. */
  public readonly onDidChange: vscode.Event<ConnectionState> = this._OnDidChange.event;

  /**
   * @throws Error when deps, secrets or log is missing.
   */
  public constructor(deps: ConnectionManagerDeps) {
    if (!deps) throw new Error('deps is required');
    if (!deps.secrets) throw new Error('secrets is required');
    if (!deps.log) throw new Error('log is required');
    this._Deps = deps;
    this._GetSettings = deps.getSettings ?? readSettings;
    this._Discover = deps.discover ?? (() => discoverEndpoints());
    this._Probe = deps.probe ?? probeHealth;
  }

  /** The current state. */
  public get state(): ConnectionState {
    return this._State;
  }

  /** True while connected. */
  public get connected(): boolean {
    return this._State.phase === 'connected';
  }

  /** The active connection, or undefined. */
  public get active(): ActiveConnection | undefined {
    const target = this._State.target;
    if (this._State.phase !== 'connected' || !target) return undefined;
    const settings = this._GetSettings();
    return {
      target,
      baseUrl: target.baseUrl,
      tenant: settings.tenant || undefined,
      dashboardUrl: this.dashboardUrl(),
      socketToken: this._Credential?.secret,
      credential: this._Credential,
    };
  }

  /**
   * The active connection.
   * @throws NotConnectedError when not connected.
   */
  public requireActive(): ActiveConnection {
    const active = this.active;
    if (!active) throw new NotConnectedError();
    return active;
  }

  /** The dashboard base URL for links: armada.dashboardUrl, Harbor's DashboardUrl, or the target's /dashboard. */
  public dashboardUrl(): string {
    const settings = this._GetSettings();
    if (settings.dashboardUrl) return settings.dashboardUrl;
    if (this._Endpoint?.dashboardUrl) return this._Endpoint.dashboardUrl.replace(/\/+$/, '');
    const target = this._State.target;
    return target ? `${target.baseUrl}/dashboard` : '';
  }

  /** Startup: connects without prompting unless the user disconnected last time. Never throws. */
  public async restore(): Promise<boolean> {
    if (this._Deps.globalState?.get<boolean>(MANUAL_DISCONNECT_KEY) === true) {
      this._Deps.log.info('[connect] skipped at startup: disconnected by the user (run "Armada: Connect")');
      await this.setState({ phase: 'disconnected' }, undefined);
      return false;
    }
    return this.connect({ interactive: false });
  }

  /**
   * Interactive: shows the endpoint picker and connects to the pick, asking to sign in only when no stored credential
   * works. Not interactive: connects to the endpoint last picked, else the first discovered endpoint that works.
   * Concurrent callers share one attempt. Never throws.
   */
  public async connect(options: { interactive?: boolean } = {}): Promise<boolean> {
    if (options.interactive !== true) return (await this.exclusive(() => this.autoConnect())) === undefined;
    const endpoint = await this.pick();
    if (!endpoint) return false;
    return this.connectTo(endpoint);
  }

  /**
   * Connects to one endpoint, asking to sign in when no stored credential works; on success remembers it for startup.
   * Never throws.
   */
  public async connectTo(endpoint: AdmiralEndpoint): Promise<boolean> {
    await this._Deps.globalState?.update(MANUAL_DISCONNECT_KEY, undefined);
    const failure = await this.exclusive(() => this.tryEndpoint(endpoint));
    if (!failure) {
      await this._Deps.globalState?.update(ENDPOINT_KEY, endpoint.baseUrl);
      void vscode.window.showInformationMessage(`Armada: ${tf('Connected to {{baseUrl}}.', { baseUrl: endpoint.baseUrl })}`);
      return true;
    }
    if (failure && (failure.kind === 'noCredential' || failure.kind === 'unauthorized')) return this.promptForSignIn(endpoint, failure);
    this.explain();
    return false;
  }

  /** Reconnects to the current or last target without the picker; with none, shows the picker. Never throws. */
  public async reconnect(): Promise<boolean> {
    if (!this._Endpoint) return this.connect({ interactive: true });
    const endpoint = this._Endpoint;
    const failure = await this.exclusive(() => this.tryEndpoint(endpoint));
    if (failure) this.explain();
    return !failure;
  }

  /**
   * The Admiral refused the sign-in of the connection in use: it expired or was revoked. Says so once and offers to sign in to the
   * same Admiral again, instead of looking connected while every view fails. Never throws.
   */
  public async sessionEnded(): Promise<void> {
    const endpoint = this._Endpoint;
    const target = this._State.target;
    if (!this.connected || !endpoint || !target) return;
    const failure: Failure = { kind: 'unauthorized', summary: t('credential rejected'), message: t('Your session expired. Sign in again.') };
    // Set before the first await, so other requests that fail at the same moment do not ask again.
    this._State = { ...this._State, phase: 'failed', failure };
    await this.fail(target, failure);
    const choice = await vscode.window.showWarningMessage(`Armada: ${failure.message}`, t('Sign in'));
    if (choice && !this.connected) await this.promptForSignIn(endpoint, failure);
  }

  /**
   * Drops the connection, removes the session or token kept for this Admiral from SecretStorage, and remembers the choice so a
   * restart does not reconnect until "Connect".
   */
  public async disconnect(): Promise<void> {
    await this._Deps.globalState?.update(MANUAL_DISCONNECT_KEY, true);
    const baseUrl = this._State.target?.baseUrl;
    const key = baseUrl ? credentialSecretKey(baseUrl) : undefined;
    const hadKey = key !== undefined && (await this._Deps.secrets.get(key)) !== undefined;
    if (hadKey && key) await this._Deps.secrets.delete(key);
    useAdmiral(undefined, undefined);
    await this.setState({ phase: 'disconnected' }, undefined);
    this._Deps.log.info('[connect] disconnected by the user');
    void vscode.window.showInformationMessage(hadKey
      ? `Armada: ${t('Disconnected. The sign-in kept for this Admiral was removed from secret storage.')}`
      : `Armada: ${t('Disconnected. Run "Armada: Connect" to connect again.')}`);
  }

  public dispose(): void {
    this._OnDidChange.dispose();
  }

  private exclusive(run: () => Promise<Failure | undefined>): Promise<Failure | undefined> {
    if (this._InFlight) {
      // Concurrent callers share the attempt already running.
      return this._InFlight;
    }
    this._InFlight = run().catch((err): Failure => {
      this._Deps.log.error(`[connect] unexpected failure: ${describeError(err)}`);
      return { kind: 'error', summary: t('error'), message: describeError(err) };
    }).finally(() => {
      this._InFlight = undefined;
    });
    return this._InFlight;
  }

  private async autoConnect(): Promise<Failure | undefined> {
    let endpoints: AdmiralEndpoint[];
    try {
      endpoints = await this._Discover();
    } catch (err) {
      this._Deps.log.error(`[connect] discovery failed: ${describeError(err)}`);
      endpoints = [];
    }
    const saved = this._Deps.globalState?.get<string>(ENDPOINT_KEY);
    if (saved) {
      const endpoint = findEndpoint(endpoints, saved) ?? enteredEndpoint(saved);
      this._Deps.log.info(`[connect] reconnecting to ${endpoint.baseUrl}, picked with "Armada: Connect"`);
      return this.tryEndpoint(endpoint);
    }
    if (!endpoints.length) {
      return this.fail(undefined, {
        kind: 'noAdmiral',
        summary: t('no Admiral found'),
        message: t('No Armada Admiral was found on this machine (no Harbor settings, TUI profile or Armada data directory). Run "Armada: Connect" and enter the Admiral URL.'),
      });
    }
    this._Deps.log.info(`[connect] found ${endpoints.map((e) => `${e.baseUrl} (${e.sources.join(', ')})`).join('; ')}`);
    let first: { endpoint: AdmiralEndpoint; failure: Failure } | undefined;
    for (const endpoint of endpoints) {
      const failure = await this.tryEndpoint(endpoint);
      if (!failure) return undefined;
      first ??= { endpoint, failure };
    }
    if (!first) return undefined;
    this._Endpoint = first.endpoint;
    if (endpoints.length === 1) return first.failure;
    // Report the first (highest priority) endpoint's failure, and say what else was tried.
    return this.fail(toTarget(first.endpoint), {
      ...first.failure,
      message: tf('{{message}} Also tried {{addresses}}.', { message: first.failure.message, addresses: endpoints.slice(1).map((e) => e.baseUrl).join(', ') }),
    });
  }

  /** One attempt against an endpoint with every credential it has. Undefined on success, else why it failed. */
  private async tryEndpoint(endpoint: AdmiralEndpoint): Promise<Failure | undefined> {
    const credentials = [...(await this.storedCredentials(endpoint.baseUrl)), ...endpoint.credentials];
    this._Endpoint = endpoint;
    return this.attempt(toTarget(endpoint), credentials);
  }

  private async storedCredentials(baseUrl: string): Promise<EndpointCredential[]> {
    const raw = await this._Deps.secrets.get(credentialSecretKey(baseUrl));
    if (!raw) return [];
    try {
      const parsed = JSON.parse(raw) as { secret?: unknown; header?: unknown };
      if (typeof parsed.secret !== 'string' || !parsed.secret) return [];
      const header = parsed.header === 'X-Token' ? 'X-Token' : 'Bearer';
      return [{ secret: parsed.secret, header, origin: header === 'X-Token' ? t('session from signing in') : t('token entered in VS Code') }];
    } catch {
      return [];
    }
  }

  private async attempt(target: ConnectionTarget, credentials: EndpointCredential[]): Promise<Failure | undefined> {
    await this.setState({ phase: 'connecting', target }, undefined);
    this._Deps.log.info(`[connect] connecting to ${target.baseUrl} (${target.kind}, from ${target.source})`);
    useAdmiral(target.baseUrl, undefined);

    let serverVersion: string | null = null;
    let contractVersion: string | null = null;
    try {
      const health = await readHealth();
      serverVersion = health.version;
      contractVersion = health.contractVersion;
      this._Deps.log.info(`[connect] health ${health.status ?? 'unknown'}, Armada ${serverVersion ?? 'unknown'}, contract ${contractVersion ?? 'not reported'}`);
    } catch (err) {
      return this.fail(target, { kind: 'unreachable', summary: t('unreachable'), message: describeError(err) });
    }
    const versions = { serverVersion, contractVersion };

    const contract = checkContract(contractVersion, serverVersion);
    if (!contract.compatible) return this.fail(target, { kind: 'incompatible', summary: contract.summary, message: contract.reason }, versions);
    if (contract.reason) this._Deps.log.info(`[connect] ${contract.reason}`);

    if (!credentials.length) {
      return this.fail(target, {
        kind: 'noCredential',
        summary: t('no credential'),
        message: tf('You are not signed in to {{baseUrl}}. Run "Armada: Connect" to sign in.', { baseUrl: target.baseUrl }),
      }, versions);
    }

    for (const credential of credentials) {
      useAdmiral(target.baseUrl, credential);
      let who: WhoAmIResult;
      try {
        who = await whoami();
      } catch (err) {
        if (err instanceof ApiError && (err.status === 401 || err.status === 403)) {
          this._Deps.log.info(`[connect] ${target.baseUrl} rejected the ${credential.origin} as ${credential.header}`);
          continue;
        }
        return this.fail(target, { kind: 'error', summary: t('error'), message: describeError(err) }, versions);
      }
      if (!who.user) continue;
      const user = who.user;
      const identity: ConnectionIdentity = {
        userId: user.id ?? null,
        email: user.email ?? null,
        tenantId: who.tenant?.id ?? user.tenantId ?? null,
        tenantName: who.tenant?.name ?? null,
        globalAdmin: user.isAdmin === true,
        tenantAdmin: user.isAdmin === true || user.isTenantAdmin === true,
      };
      useSignedInUser(identity.userId);
      await this.setState({ phase: 'connected', target, ...versions, identity, credentialOrigin: credential.origin }, credential);
      this._Deps.log.info(`[connect] connected to ${target.baseUrl} with the ${credential.origin} as ${identity.email ?? 'unknown user'}${identity.tenantName ? ` (${identity.tenantName})` : ''}; global admin ${identity.globalAdmin}, tenant admin ${identity.tenantAdmin}`);
      return undefined;
    }
    return this.fail(target, {
      kind: 'unauthorized',
      summary: t('credential rejected'),
      message: tf(credentials.length === 1 ? '{{baseUrl}} rejected the stored credential ({{origins}}).' : '{{baseUrl}} rejected every stored credential ({{origins}}).', { baseUrl: target.baseUrl, origins: unique(credentials.map((c) => c.origin)).join(', ') }),
    }, versions);
  }

  private async pick(): Promise<AdmiralEndpoint | undefined> {
    const discovered = this._Discover().catch(() => [] as AdmiralEndpoint[]);
    const items = discovered.then(async (endpoints) => {
      const reachable = await Promise.all(endpoints.map((e) => this._Probe(e.baseUrl).catch(() => false)));
      const current = this.connected ? this._State.target?.baseUrl : undefined;
      const list: PickItem[] = endpoints.map((endpoint, i) => ({
        label: `$(${endpoint.kind === 'local' ? 'home' : 'remote'}) ${endpoint.label}`,
        description: `${endpoint.baseUrl}${current && canonicalBaseUrl(current) === canonicalBaseUrl(endpoint.baseUrl) ? `  (${t('connected')})` : ''}`,
        detail: [endpoint.detail, reachable[i] ? t('responding') : t('not responding'), endpoint.credentials.length ? t('sign-in found') : t('will ask you to sign in')].join('  ·  '),
        endpoint,
      }));
      list.push({ label: `$(edit) ${t('Enter an Admiral URL...')}`, detail: t('Any Armada Admiral, for example https://armada.example.com or http://10.0.0.5:7890'), enterUrl: true });
      return list;
    });
    const picked = await vscode.window.showQuickPick(items, {
      title: `Armada: ${t('Connect to an Admiral')}`,
      placeHolder: t('Pick an Admiral found on this machine, or enter a URL'),
      matchOnDescription: true,
      matchOnDetail: true,
      ignoreFocusOut: true,
    });
    if (!picked) return undefined;
    if (picked.endpoint) return picked.endpoint;
    const url = await vscode.window.showInputBox({
      title: `Armada: ${t('Connect to an Admiral')}`,
      prompt: t('Armada Admiral URL'),
      value: this._State.target?.baseUrl ?? '',
      placeHolder: 'https://armada.example.com',
      ignoreFocusOut: true,
      validateInput: (value) => (/^\s*(https?:\/\/)?[^\s/]+/i.test(value) ? undefined : t('Enter a URL such as https://armada.example.com or http://10.0.0.5:7890')),
    });
    if (url === undefined || !url.trim()) return undefined;
    return findEndpoint(await discovered, url) ?? enteredEndpoint(url);
  }

  private async promptForSignIn(endpoint: AdmiralEndpoint, failure: Failure): Promise<boolean> {
    const how = await vscode.window.showQuickPick([
      { label: `$(account) ${t('Sign in with email and password')}`, value: 'password' as const },
      { label: `$(shield) ${t('Use a one-time code')}`, value: 'code' as const },
      { label: `$(key) ${t('Enter a personal token')}`, value: 'token' as const },
    ], { title: `Armada: ${tf('Sign in to {{baseUrl}}', { baseUrl: endpoint.baseUrl })}`, placeHolder: failure.kind === 'unauthorized' ? failure.message : t('You are not signed in to this Admiral') });
    if (!how) return false;
    if (how.value === 'password') return this.signInWithPassword(endpoint);
    if (how.value === 'code') return this.signInWithCode(endpoint);
    const key = await vscode.window.showInputBox({
      title: `Armada: ${tf('Sign in to {{baseUrl}}', { baseUrl: endpoint.baseUrl })}`,
      prompt: failure.kind === 'unauthorized' ? tf('{{message}} Enter a personal token.', { message: failure.message }) : t('A personal token from the dashboard (Settings > Access)'),
      password: true,
      ignoreFocusOut: true,
    });
    if (key === undefined) return false;
    const secret = key.trim();
    if (!secret) {
      void vscode.window.showErrorMessage(`Armada: ${t('A token is required.')}`);
      return false;
    }
    return this.keep(endpoint, { secret, header: 'Bearer', origin: t('token entered in VS Code') });
  }

  /** Connects with a new session or token and, when the Admiral accepts it, keeps it in SecretStorage for next time. */
  private async keep(endpoint: AdmiralEndpoint, credential: EndpointCredential): Promise<boolean> {
    const result = await this.exclusive(async () => {
      this._Endpoint = endpoint;
      return this.attempt(toTarget(endpoint), [credential]);
    });
    if (result) {
      void vscode.window.showErrorMessage(`Armada: ${tf('Could not connect to {{baseUrl}}. {{message}}', { baseUrl: endpoint.baseUrl, message: result.message })}`);
      return false;
    }
    await this._Deps.secrets.store(credentialSecretKey(endpoint.baseUrl), JSON.stringify({ secret: credential.secret, header: credential.header }));
    await this._Deps.globalState?.update(ENDPOINT_KEY, endpoint.baseUrl);
    void vscode.window.showInformationMessage(`Armada: ${tf('Connected to {{baseUrl}} as {{email}}.', { baseUrl: endpoint.baseUrl, email: this._State.identity?.email ?? t('the owner of the token') })}`);
    return true;
  }

  /** Trades a one-time code for a session. An account that has no password yet is asked to choose one, which it must. */
  private async signInWithCode(endpoint: AdmiralEndpoint): Promise<boolean> {
    const code = await vscode.window.showInputBox({ title: `Armada: ${tf('Sign in to {{baseUrl}}', { baseUrl: endpoint.baseUrl })}`, prompt: t('One-time code. A new Admiral prints one at its first start.'), password: true, ignoreFocusOut: true });
    if (!code?.trim()) return false;
    return this.openSession(endpoint, { code: code.trim() }, t('session from a one-time code'), `Armada: ${t('The code is not right, was used already, or has expired.')}`);
  }

  /** offerCode: a refused password offers Use a one-time code, which then signs in with the code. */
  private async openSession(endpoint: AdmiralEndpoint, request: AuthenticateRequest, origin: string, refused: string, offerCode = false): Promise<boolean> {
    useAdmiral(endpoint.baseUrl, undefined);
    let token: string | null = null;
    let firstPassword = false;
    try {
      const result = await authenticate({ ...request, locale: vscode.env.language, client: 'VSCode' });
      token = result.success ? result.token : null;
      firstPassword = result.passwordChangeRequired === true;
    } catch (err) {
      if (err instanceof ApiError && err.status === 401) return this.refuse(endpoint, refused, offerCode);
      void vscode.window.showErrorMessage(`Armada: ${tf('Sign-in failed. {{error}}', { error: describeError(err) })}`);
      return false;
    }
    if (!token) return this.refuse(endpoint, refused, offerCode);
    const credential: EndpointCredential = { secret: token, header: 'X-Token', origin };
    if (firstPassword && !(await this.chooseFirstPassword(endpoint, credential))) return false;
    return this.keep(endpoint, credential);
  }

  private async refuse(endpoint: AdmiralEndpoint, refused: string, offerCode: boolean): Promise<boolean> {
    const code = t('Use a one-time code');
    const choice = await vscode.window.showErrorMessage(refused, ...(offerCode ? [code] : []));
    return choice === code ? this.signInWithCode(endpoint) : false;
  }

  private async chooseFirstPassword(endpoint: AdmiralEndpoint, credential: HostCredential): Promise<boolean> {
    const password = await vscode.window.showInputBox({
      title: `Armada: ${t('Choose a password')}`, prompt: t('This account has no password yet. You sign in with it from now on.'), password: true, ignoreFocusOut: true,
      validateInput: (v) => (v.length < 8 ? t('Use at least 8 characters') : undefined),
    });
    if (!password) {
      void vscode.window.showWarningMessage(`Armada: ${t('Not connected, because the account needs a password first. Get a new one-time code to try again.')}`);
      return false;
    }
    useAdmiral(endpoint.baseUrl, credential);
    try {
      await changePassword({ NewPassword: password });
      return true;
    } catch (err) {
      void vscode.window.showErrorMessage(`Armada: ${tf('The password could not be saved. {{error}}', { error: describeError(err) })}`);
      return false;
    }
  }

  /** Signs in with email and password (picking the tenant when the email has several) and keeps the session token. */
  private async signInWithPassword(endpoint: AdmiralEndpoint): Promise<boolean> {
    const email = await vscode.window.showInputBox({ title: `Armada: ${tf('Sign in to {{baseUrl}} (1/2)', { baseUrl: endpoint.baseUrl })}`, prompt: t('Email'), placeHolder: 'you@company.com', ignoreFocusOut: true });
    if (!email?.trim()) return false;
    useAdmiral(endpoint.baseUrl, undefined);
    const tenants = (await lookupTenants(email.trim()).catch(() => undefined))?.tenants ?? [];
    let tenantId: string | undefined = tenants[0]?.id;
    if (tenants.length > 1) {
      tenantId = (await vscode.window.showQuickPick(tenants.map((t) => ({ label: t.name, description: t.id, id: t.id })), { title: `Armada: ${t('Tenant')}`, placeHolder: t('Which tenant?') }))?.id;
      if (!tenantId) return false;
    }
    if (!tenantId) {
      void vscode.window.showErrorMessage(`Armada: ${tf('No tenant has the user {{email}}.', { email: email.trim() })}`);
      return false;
    }
    const password = await vscode.window.showInputBox({ title: `Armada: ${tf('Sign in to {{baseUrl}} (2/2)', { baseUrl: endpoint.baseUrl })}`, prompt: tf('Password for {{email}}', { email: email.trim() }), password: true, ignoreFocusOut: true });
    if (password === undefined) return false;
    // After an upgrade from 1.x the password every installation started with no longer works: the Admiral wrote a one-time
    // code to first-sign-in.txt instead (Armada.Core Constants.DefaultUserEmail, FirstCredentialService).
    const first = email.trim().toLowerCase() === DEFAULT_ADMIN_EMAIL;
    const refused = `Armada: ${t('The email or password is not right. Check both and try again. If you forgot the password, an administrator can set a new one for you.')}${first ? ` ${t('First sign-in, or the first after an upgrade? The Admiral wrote a one-time code to first-sign-in.txt in its data directory.')}` : ''}`;
    return this.openSession(endpoint, { email: email.trim(), password, tenantId }, tf('session for {{email}}', { email: email.trim() }), refused, first);
  }

  private async fail(target: ConnectionTarget | undefined, failure: Failure, versions: { serverVersion?: string | null; contractVersion?: string | null } = {}): Promise<Failure> {
    useAdmiral(undefined, undefined);
    await this.setState({ phase: 'failed', target, failure, ...versions }, undefined);
    this._Deps.log.warn(`[connect] ${target ? `${target.baseUrl}: ` : ''}${failure.message}`);
    return failure;
  }

  private explain(): void {
    const failure = this._State.failure;
    if (!failure) return;
    const actions: string[] = [];
    if (failure.kind === 'unreachable' || failure.kind === 'error') actions.push(t('Retry'));
    actions.push(t('Connect...'), t('Show Output'));
    void vscode.window.showErrorMessage(`Armada: ${failure.message}`, ...actions).then((choice) => {
      if (choice === t('Retry')) void this.reconnect();
      else if (choice === t('Connect...')) void this.connect({ interactive: true });
      else if (choice === t('Show Output')) void vscode.commands.executeCommand('armada.showOutput');
    });
  }

  private async setState(state: ConnectionState, credential: HostCredential | undefined): Promise<void> {
    this._State = state;
    this._Credential = state.phase === 'connected' ? credential : undefined;
    const identity = state.phase === 'connected' ? state.identity : undefined;
    await vscode.commands.executeCommand('setContext', CONNECTED_CONTEXT_KEY, state.phase === 'connected');
    await vscode.commands.executeCommand('setContext', STATE_CONTEXT_KEY, state.phase);
    await vscode.commands.executeCommand('setContext', GLOBAL_ADMIN_CONTEXT_KEY, identity?.globalAdmin === true);
    await vscode.commands.executeCommand('setContext', TENANT_ADMIN_CONTEXT_KEY, identity?.tenantAdmin === true);
    this._OnDidChange.fire(state);
  }
}

/** True when the Admiral answers GET /api/v1/status/health within 2.5 seconds. Never throws. */
export async function probeHealth(baseUrl: string): Promise<boolean> {
  try {
    const response = await fetch(`${normalizeBaseUrl(baseUrl)}/api/v1/status/health`, { headers: { ...CONTRACT_HEADERS }, signal: AbortSignal.timeout(2500) });
    return response.ok;
  } catch {
    return false;
  }
}

function toTarget(endpoint: AdmiralEndpoint): ConnectionTarget {
  return {
    kind: endpoint.kind,
    baseUrl: endpoint.baseUrl,
    label: endpoint.kind === 'local' ? t('local') : hostLabel(endpoint.baseUrl),
    source: endpoint.detail,
  };
}

function findEndpoint(endpoints: AdmiralEndpoint[], url: string): AdmiralEndpoint | undefined {
  const key = canonicalBaseUrl(normalizeBaseUrl(url));
  return endpoints.find((e) => canonicalBaseUrl(e.baseUrl) === key);
}

/** An endpoint for a URL that was typed in (or picked earlier and no longer discovered). */
function enteredEndpoint(url: string): AdmiralEndpoint {
  const baseUrl = normalizeBaseUrl(url);
  const isLocal = isLoopbackUrl(baseUrl);
  return {
    baseUrl,
    kind: isLocal ? 'local' : 'remote',
    label: isLocal ? t('Local Admiral') : hostLabel(baseUrl),
    sources: ['saved'],
    detail: t('entered in VS Code'),
    credentials: [],
  };
}

function hostLabel(baseUrl: string): string {
  try {
    return new URL(baseUrl).host || baseUrl;
  } catch {
    return baseUrl;
  }
}

function unique(values: string[]): string[] {
  return values.filter((v, i) => values.indexOf(v) === i);
}
