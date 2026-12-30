import { describe, expect, it } from 'vitest';
import type { SecretGrantPreview, SecretGrantScope } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { grantEffectText, WITHHELD_TEXT } from './secretGrants';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const effect = (scopes: SecretGrantScope[], over = {}) => grantEffectText(t as never, {
  receivingRuns: 0, runs: [], warnings: [], warningKeys: [], grant: { granteeKind: 'Employee', deliveryMode: 'EnvironmentVariable', scopes, ...over },
} as unknown as SecretGrantPreview);
const every: SecretGrantScope = { kind: 'Vessel', value: '*' };
const ASKED = 'In a conversation, the employee gets it when a person asks for it.';

describe('what a grant says about conversations', () => {
  it('says that a grant for every vessel covers them', () => {
    expect(effect([every])).toContain(ASKED);
    expect(effect([every, { kind: 'Duty', value: 'Converse' }])).toContain(ASKED);
  });

  it('says that a grant for named vessels does not', () => {
    expect(effect([{ kind: 'Vessel', value: 'vsl_1' }])).toContain('Conversations do not get it. Only a grant for every vessel covers them.');
  });

  it('says nothing about them when the grant is for other work', () => {
    const works = 'No open mission receives it now. Every later mission that matches receives it too, until the grant ends.';
    expect(effect([every, { kind: 'Registry', value: 'reg_1' }])).toBe(works);
    expect(effect([every, { kind: 'Duty', value: 'Build' }])).toBe(works);
    expect(effect([every], { deliveryMode: 'Brokered' })).toBe(works);
  });

  it('never says that conversations receive no secret', () => {
    expect(Object.values(WITHHELD_TEXT).join(' ')).not.toContain('Conversations never');
  });
});
