/**
 * The client contract this package speaks. The Admiral reports its own as `ContractVersion` (major.minor) on
 * GET /api/v1/status/health, and the client sends this one in the `X-Armada-Contract` header of every request. Two
 * sides work together when their major versions are equal. Pure, with no request of its own: api/client.ts does the
 * check on the first call to a server.
 */

/** The contract version (major.minor) of this client. Equal to Constants.ContractVersion of the Admiral it ships with. */
export const CONTRACT_VERSION = '2.0';

/** The contract major an Admiral has to report. */
export const CONTRACT_MAJOR = Number.parseInt(CONTRACT_VERSION, 10);

/** The request header that carries the client's contract version. */
export const CONTRACT_HEADER = 'X-Armada-Contract';

/** The error code of an Admiral that refuses the client's contract, and of the error the client raises itself. */
export const CONTRACT_MISMATCH_CODE = 'ContractMismatch';

/** Which side has to be updated. `unknown` when the Admiral refused without saying what it speaks. */
export type ContractSide = 'admiral' | 'client' | 'unknown';

/** What differs between the two sides, and what to do about it. */
export interface ContractProblem {
  /** The side to update. */
  side: ContractSide;
  /** A sentence for a person, naming the side to update. */
  message: string;
  /** The contract the Admiral reported, or null when it reported none (1.3.0 and earlier) or it is not known. */
  serverContract: string | null;
  /** The Admiral's product version, or null when it is not known. */
  serverVersion: string | null;
}

/**
 * Compares what an Admiral reports with this client. Returns null when they work together. An Admiral that reports no
 * contract is from before contracts were numbered, which makes it contract 1.
 */
export function compareContract(serverContract: string | null | undefined, serverVersion?: string | null): ContractProblem | null {
  const reported = (serverContract ?? '').trim();
  const product = serverVersion ? ` ${serverVersion}` : '';
  const base = { serverContract: reported || null, serverVersion: serverVersion || null };
  if (reported && !/^\d+(\.|$)/.test(reported)) {
    return { ...base, side: 'unknown', message: `The Armada Admiral${product} reported a contract version that cannot be read ("${reported}"). This client needs contract ${CONTRACT_MAJOR}.x.` };
  }
  const major = reported ? Number.parseInt(reported, 10) : 1;
  if (major === CONTRACT_MAJOR) return null;
  const spoken = reported ? `contract ${reported}` : 'contract 1';
  return major < CONTRACT_MAJOR
    ? { ...base, side: 'admiral', message: `The Armada Admiral${product} is too old for this client: it speaks ${spoken} and this client needs ${CONTRACT_MAJOR}.x. Update the Admiral.` }
    : { ...base, side: 'client', message: `This client is too old for the Armada Admiral${product}: the Admiral speaks ${spoken} and this client speaks ${CONTRACT_VERSION}. Update this client.` };
}
