import { describe, expect, it } from 'vitest';
import { translateTemplate } from '../../i18n/runtime';
import { revisionAuthorText } from './revisionText';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);

describe('revisionAuthorText', () => {
  it('names who changed the definition and who asked for it', () => {
    expect(revisionAuthorText(t, { origin: 'PersonDirected' }, { employee: 'VP of Product', director: 'Joel' })).toBe('VP of Product, directed by Joel');
    expect(revisionAuthorText(t, { origin: 'SelfInitiated' }, { employee: 'VP of Product' })).toBe('VP of Product, on its own');
    expect(revisionAuthorText(t, { origin: 'Person' }, { author: 'Joel' })).toBe('Joel');
  });

  it('says what kind of author it was while no name is known', () => {
    expect(revisionAuthorText(t, { origin: 'PersonDirected' }, {})).toBe('An agent, directed by a person');
  });
});
