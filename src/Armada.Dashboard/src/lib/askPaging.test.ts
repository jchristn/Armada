import { nextToken, pageOf } from '../test/asPage';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { EnumerationResult, PageParams } from 'armada-ai-client/types/models';

vi.mock('armada-ai-client', () => ({
  getConversation: vi.fn(),
  enumerateTrackedWork: vi.fn(),
  enumerateProposals: vi.fn(),
  enumerateConversationToolCalls: vi.fn(),
  enumerateTrackedWorkMissions: vi.fn(),
  enumerateTrackedWorkTargets: vi.fn(),
  listCliPermissionRequests: vi.fn(),
}));

const client = await import('armada-ai-client');
const { loadAskThreadView, readAllPages, withToolCalls, withWorkRows, ASK_PAGE_SIZE } = await import('./askPaging');

function page<T>(objects: T[], totalRecords: number, continuationToken?: string): EnumerationResult<T> {
  return { success: true, totalRecords, objects, totalMs: 0, continuationToken };
}

beforeEach(() => vi.clearAllMocks());

describe('askPaging', () => {
  it('reads every page and stops at the last one, not at the first', async () => {
    const reads: PageParams[] = [];
    const all = await readAllPages(async (query) => {
      reads.push(query);
      const pageNumber = pageOf(query);
      return page(pageNumber < 3 ? [pageNumber * 10, pageNumber * 10 + 1] : [30], 5, nextToken(pageNumber, 3));
    });
    expect(all).toEqual([10, 11, 20, 21, 30]);
    expect(reads).toEqual([
      { maxResults: ASK_PAGE_SIZE },
      { maxResults: ASK_PAGE_SIZE, continuationToken: 'page_2' },
      { maxResults: ASK_PAGE_SIZE, continuationToken: 'page_3' },
    ]);
  });

  it('stops on an empty page even when the server reports more pages', async () => {
    const all = await readAllPages(async (query) => page<number>(pageOf(query) === 1 ? [1] : [], 50, 'page_2'));
    expect(all).toEqual([1]);
  });

  it('composes the thread view from the counted collections and skips the reads it does not need', async () => {
    vi.mocked(client.getConversation).mockResolvedValue({ conversation: { id: 'ath_1' } as never, trackedWorkCount: 2, pendingProposalCount: 0, pendingCliPermissionCount: 0, activeTurn: { turnId: 'atn_1', toolCallCount: 1 } });
    vi.mocked(client.enumerateTrackedWork).mockResolvedValue(page([{ id: 'atw_1' }, { id: 'atw_2' }] as never[], 2));
    vi.mocked(client.enumerateConversationToolCalls).mockResolvedValue(page([{ callId: 'c1', toolName: 'status' }] as never[], 1));
    const view = await loadAskThreadView('ath_1');
    expect(view.trackedWork?.map((w) => w.id)).toEqual(['atw_1', 'atw_2']);
    expect(view.pendingProposals).toEqual([]);
    expect(view.pendingCliPermissions).toEqual([]);
    expect(view.activeTurn?.toolCalls?.map((c) => c.callId)).toEqual(['c1']);
    expect(client.enumerateProposals).not.toHaveBeenCalled();
    expect(client.listCliPermissionRequests).not.toHaveBeenCalled();
  });

  it('attaches tool calls only to messages that have them', async () => {
    vi.mocked(client.enumerateConversationToolCalls).mockResolvedValue(page([{ callId: 'c1', toolName: 'enumerate' }] as never[], 1));
    const messages = await withToolCalls('ath_1', [
      { id: 'amg_1', conversationId: 'ath_1', sequence: 1, role: 'User', kind: 'Text', toolCallCount: 0 },
      { id: 'amg_2', conversationId: 'ath_1', sequence: 2, role: 'Assistant', kind: 'Text', toolCallCount: 1 },
    ]);
    expect(messages[0].toolCalls).toBeUndefined();
    expect(messages[1].toolCalls?.[0].toolName).toBe('enumerate');
    expect(client.enumerateConversationToolCalls).toHaveBeenCalledTimes(1);
  });

  it('loads the first page of work rows with the total, so a card can say it shows part of them', async () => {
    vi.mocked(client.enumerateTrackedWorkMissions).mockResolvedValue(page([{ id: 'msn_1', title: 'a', status: 'Complete' }] as never[], 250));
    const snapshot = await withWorkRows('ath_1', 'atw_1', { entityType: 'Voyage', entityId: 'vyg_1', status: 'InProgress', missionCount: 250 });
    expect(snapshot.missions?.length).toBe(1);
    expect(snapshot.rowTotal).toBe(250);
    const run = await withWorkRows('ath_1', 'atw_2', { entityType: 'Job', entityId: 'job_1', status: 'Running' });
    expect(run.missions).toBeUndefined();
    expect(client.enumerateTrackedWorkTargets).not.toHaveBeenCalled();
  });
});
