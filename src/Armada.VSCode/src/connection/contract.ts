/*
 * The Admiral contract this build of the extension speaks. The Admiral reports ContractVersion (major.minor) on
 * GET /api/v1/status/health (Armada.Core Constants.ContractVersion); a different major means one side is too old, and
 * the extension refuses to connect with a message that says which. Admirals released before the contract version
 * existed (1.3.0 and earlier) do not report one; they speak contract 1 and are refused like any 1.x Admiral, with the
 * extension version that works with them. Pure, so it is unit tested directly.
 */

import { CONTRACT_MAJOR } from 'armada-ai-client/contract';
import { t, tf } from '../i18n';

/** The contract major this extension is built for: the one its API client speaks. */
export const SUPPORTED_CONTRACT_MAJOR = CONTRACT_MAJOR;

/** The last version of the extension that speaks contract 1, for someone whose Admiral stays on 1.x. */
export const LAST_CONTRACT_1_EXTENSION = '1.8.0';

const updateAdmiral = (): string => tf('Update Armada, or install version {{version}} of this extension (Extensions view, "Install Specific Version...") to keep using a 1.x Admiral.', { version: LAST_CONTRACT_1_EXTENSION });

/** Why a contract is not compatible. */
export type ContractProblem = 'serverTooOld' | 'extensionTooOld' | 'unknown';

/** The result of a contract check. */
export interface ContractCheck {
  compatible: boolean;
  problem?: ContractProblem;
  /** Short text for the status bar. */
  summary: string;
  /** Full explanation; empty when compatible. */
  reason: string;
}

/** Checks the server's ContractVersion against SUPPORTED_CONTRACT_MAJOR. */
export function checkContract(serverContractVersion: string | null | undefined, serverVersion?: string | null): ContractCheck {
  const raw = (serverContractVersion ?? '').trim();
  const product = serverVersion ? ` ${serverVersion}` : '';
  if (!raw) {
    return {
      compatible: false,
      problem: 'serverTooOld',
      summary: t('server too old'),
      reason: tf('The Armada Admiral{{product}} is too old for this extension (it reports no contract version, which makes it contract 1; the extension needs {{supported}}.x). {{advice}}', { product, supported: SUPPORTED_CONTRACT_MAJOR, advice: updateAdmiral() }),
    };
  }
  const major = /^\d+/.exec(raw) ? Number.parseInt(raw, 10) : Number.NaN;
  if (Number.isNaN(major)) {
    return { compatible: false, problem: 'unknown', summary: t('unknown contract'), reason: tf('The Armada Admiral{{product}} reported an unreadable contract version ("{{contract}}").', { product, contract: raw }) };
  }
  if (major < SUPPORTED_CONTRACT_MAJOR) {
    return {
      compatible: false,
      problem: 'serverTooOld',
      summary: t('server too old'),
      reason: tf('The Armada Admiral{{product}} is too old for this extension (contract {{contract}}, the extension needs {{supported}}.x). {{advice}}', { product, contract: raw, supported: SUPPORTED_CONTRACT_MAJOR, advice: updateAdmiral() }),
    };
  }
  if (major > SUPPORTED_CONTRACT_MAJOR) {
    return {
      compatible: false,
      problem: 'extensionTooOld',
      summary: t('extension too old'),
      reason: tf('This extension is too old for the Armada Admiral{{product}} (contract {{contract}}, the extension supports {{supported}}.x). Update the Armada extension.', { product, contract: raw, supported: SUPPORTED_CONTRACT_MAJOR }),
    };
  }
  return { compatible: true, summary: '', reason: '' };
}
