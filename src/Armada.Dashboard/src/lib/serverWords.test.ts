import { describe, expect, it } from 'vitest';
import type { InboxItem } from 'armada-ai-client/types/models';
import catalogSource from '../../../Armada.Core/Resources/i18n/armada.json?raw';
import { translateTemplate, type I18nCatalog } from '../i18n/catalog';
import { inboxItemDetail, inboxItemTitle, type Translate } from './deploymentApprovalLabel';
import { serverWords } from './serverWords';

const catalog = JSON.parse(catalogSource) as I18nCatalog;
const de: Translate = (text, params) => translateTemplate('de', text, catalog, params);
const en: Translate = (text, params) => translateTemplate('en', text, catalog, params);

const item = {
  kind: 'stalled_captain', severity: 'Warning', title: 'Stalled captain: Ada', detail: 'This captain is stalled and may need recovery or a dock reclaim.',
  titleKey: 'Stalled captain: {{captain}}', messageKey: 'This captain is stalled and may need recovery or a dock reclaim.', messageParams: { captain: 'Ada' },
  entityType: 'captain', entityId: 'cpt_1', href: '/captains/cpt_1',
} as InboxItem;

describe('server sentences', () => {
  it('words an inbox item in the client language and keeps the English one in English', () => {
    expect(inboxItemTitle(de, item)).toBe('Hängender Captain: Ada');
    expect(inboxItemDetail(de, item)).not.toBe(item.detail);
    expect(inboxItemTitle(en, item)).toBe(item.title);
    expect(inboxItemDetail(en, item)).toBe(item.detail);
  });

  it('shows stored text and an older server as they came', () => {
    expect(inboxItemDetail(de, { ...item, messageKey: null, detail: 'exit code 3' })).toBe('exit code 3');
    expect(inboxItemTitle(de, { ...item, titleKey: undefined })).toBe(item.title);
  });

  it('resolves a captain selection reason and never fills a value twice', () => {
    expect(serverWords(de, { key: 'usageSelection.reason.reserve' }, '')).not.toContain('usageSelection');
    expect(serverWords(en, { key: 'Merge failed: {{subject}} -> {{target}}', params: { subject: '{{target}}', target: 'main' } }, '')).toBe('Merge failed: {{target}} -> main');
  });
});
