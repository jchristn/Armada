import { configureClient, getHealth } from 'armada-ai-client';
import { compareContract, type ContractProblem } from 'armada-ai-client/contract';
import { legacyRequest, modernRecord } from './legacy/records';

/**
 * The app checks the Admiral's contract itself instead of letting the shared client refuse the first call, because an
 * Admiral on 1.x keeps the essentials. That bridge goes in the first 2.x minor after 2.0.0: contract/legacy/server.ts says how.
 */

/** 'legacy': an Admiral older than this app, with the essentials only. 'updateApp': one this app is too old for. */
export type ContractMode = 'legacy' | 'updateApp' | null;

/** Pure: what a difference means for the app. A contract that cannot be read stops nothing. */
export function contractMode(problem: ContractProblem | null): ContractMode {
  if (problem?.side === 'admiral') return 'legacy';
  return problem?.side === 'client' ? 'updateApp' : null;
}

/** Pure: what a health answer says about the contract; undefined when it is not an Admiral's. */
export function contractProblemOf(health: unknown): ContractProblem | null | undefined {
  if (!health || typeof health !== 'object') return undefined;
  const { status, version, contractVersion } = health as { status?: unknown; version?: unknown; contractVersion?: unknown };
  if (typeof contractVersion !== 'string' && typeof status !== 'string') return undefined;
  return compareContract(typeof contractVersion === 'string' ? contractVersion : null, typeof version === 'string' ? version : null);
}

/** Ask the active Admiral what it speaks. Undefined when it did not say: then nothing changes. */
export async function readServerContract(): Promise<ContractProblem | null | undefined> {
  try {
    return contractProblemOf(await getHealth());
  } catch {
    return undefined;
  }
}

let legacyServer = false;

/** Whether the active Admiral is an older one, for code outside React. */
export function isLegacyServer(): boolean {
  return legacyServer;
}

/** Make the shared client speak with this Admiral: a 1.x one is asked in its own words, and its answers get the names of 2.0. */
export function applyContract(problem: ContractProblem | null): void {
  const legacy = contractMode(problem) === 'legacy';
  legacyServer = legacy;
  configureClient({ checkContract: false, mapResponse: legacy ? modernRecord : null, mapRequest: legacy ? legacyRequest : null });
}
