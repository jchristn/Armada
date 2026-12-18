/*
 * Where an Admiral on this machine is when nothing else says so: http://127.0.0.1:7890, if this machine has an Armada data
 * directory (ARMADA_DATA_DIR or ~/.armada). The directory's files are not read: no key is in them, and a port other than
 * the default comes from the TUI profile that follows the local Admiral. No `vscode` import.
 */

import * as fs from 'fs';
import * as os from 'os';
import * as path from 'path';

/** Environment variable that moves the Armada data directory (Armada.Core Constants.DataDirectoryEnvVar). */
export const DATA_DIRECTORY_ENV = 'ARMADA_DATA_DIR';

/** Default Admiral REST port (Constants.DefaultAdmiralPort). */
export const DEFAULT_ADMIRAL_PORT = 7890;

/** Inputs, injectable for tests. */
export interface DiscoveryEnvironment {
  env?: Record<string, string | undefined>;
  homeDir?: string;
  readFile?: (file: string) => string;
  /** True when the path exists. */
  exists?: (file: string) => boolean;
}

/** The Armada data directory: ARMADA_DATA_DIR when set, else ~/.armada. */
export function armadaDataDirectory(environment: DiscoveryEnvironment = {}): string {
  const env = environment.env ?? process.env;
  const override = env[DATA_DIRECTORY_ENV];
  if (override && override.trim()) return override.trim();
  return path.join(environment.homeDir ?? os.homedir(), '.armada');
}

/** The base URL of an Admiral with default settings on this machine, or null when Armada was never used here. Never throws. */
export function defaultLocalAdmiral(environment: DiscoveryEnvironment = {}): string | null {
  return (environment.exists ?? fs.existsSync)(armadaDataDirectory(environment)) ? `http://127.0.0.1:${DEFAULT_ADMIRAL_PORT}` : null;
}

/** True for http://localhost, 127.x.x.x or [::1] on any port. */
export function isLoopbackUrl(url: string): boolean {
  let parsed: URL;
  try {
    parsed = new URL(url);
  } catch {
    return false;
  }
  const host = parsed.hostname.replace(/^\[|\]$/g, '').toLowerCase();
  return host === 'localhost' || host === '::1' || /^127(\.\d{1,3}){3}$/.test(host);
}
