/** Fields that 2.0 renamed, on the records the essentials read. */
const RENAMED: Record<string, string> = {
  persona: 'employeeName',
  personaName: 'employeeName',
  personaOverrides: 'employeeOverrides',
  escalationCount: 'tierUpCount',
  escalatedFromModel: 'tieredUpFromModel',
  escalatedFromCaptainId: 'tieredUpFromCaptainId',
  escalated: 'tieredUp',
  reworkEscalated: 'reworkTieredUp',
  threadId: 'conversationId',
  thread: 'conversation',
};

/** Event names that 2.0 renamed. */
const RENAMED_EVENTS: Record<string, string> = {
  'mission.escalated': 'mission.tiered_up',
  'ask.chunk': 'conversation.chunk',
  'ask.message': 'conversation.message',
  'ask.proposal': 'proposal.changed',
  'ask.thinking': 'conversation.thinking',
  'ask.thread': 'conversation.changed',
  'ask.tool': 'conversation.tool',
  'ask.turn': 'turn.changed',
  'ask.work': 'conversation.work',
};

/** Values that 2.0 renamed, by the field that holds them. */
const RENAMED_VALUES: Record<string, Record<string, string>> = {
  type: RENAMED_EVENTS,
  eventType: RENAMED_EVENTS,
  disposition: { Escalated: 'TieredUp' },
  kind: { ask_proposal: 'proposal' },
  entityType: { ask_proposal: 'proposal' },
};

/** Pure: a record, page or WebSocket message of a 1.x Admiral under the names this app reads. A new name that is already there wins. */
export function modernRecord(value: unknown): unknown {
  if (Array.isArray(value)) return value.map(modernRecord);
  if (!value || typeof value !== 'object') return value;
  const source = value as Record<string, unknown>;
  const out: Record<string, unknown> = {};
  for (const [key, entry] of Object.entries(source)) {
    const name = RENAMED[key] ?? key;
    if (name !== key && name in source) continue;
    out[name] = typeof entry === 'string' ? RENAMED_VALUES[key]?.[entry] ?? entry : modernRecord(entry);
  }
  // A 1.x page says its number and the number of pages. The next number stands in for the token 2.0 sends.
  if (Array.isArray(source.objects) && Number(source.pageNumber) < Number(source.totalPages) && !source.continuationToken) {
    out.continuationToken = String(Number(source.pageNumber) + 1);
  }
  return out;
}

/** Pure: the page number and size a 1.x Admiral knows, for a list request in the words of 2.0; null when it asks for no page. */
function legacyPage(maxResults: unknown, skip: unknown, token: unknown): { number: number; size?: number } | null {
  const size = Number(maxResults) || undefined;
  if (!size && !skip && !token) return null;
  if (token) return { number: Number(token) || 1, size };
  return { number: Math.floor((Number(skip) || 0) / (size ?? 100)) + 1, size };
}

/** Pure: a request in the words of 2.0 as a 1.x Admiral reads it. It knows page numbers, and ignores the names it does not know. */
export function legacyRequest(path: string, body: unknown): { path: string; body: unknown } {
  // 1.x says reject where 2.0 says deny (AG-13.3).
  const renamed = path.replace(/^(\/api\/v1\/conversations\/[^/?]+\/proposals\/[^/?]+)\/deny(?=\?|$)/, '$1/reject').replace(/^\/api\/v1\/conversations(?=\/|$)/, '/api/v1/ask/threads');
  const [pathname, query] = renamed.split('?');
  let sentPath = renamed;
  if (query) {
    const parts = query.split('&').map((part) => part.split('='));
    const value = (name: string) => decodeURIComponent(parts.find(([key]) => key === name)?.[1] ?? '');
    const page = legacyPage(value('maxResults'), value('skip'), value('continuationToken'));
    if (page) {
      const kept = parts.filter(([key]) => !['maxResults', 'skip', 'continuationToken'].includes(key)).map((part) => part.join('='));
      kept.push(`pageNumber=${page.number}`);
      if (page.size) kept.push(`pageSize=${page.size}`);
      sentPath = `${pathname}?${kept.join('&')}`;
    }
  }
  if (!body || typeof body !== 'object' || Array.isArray(body)) return { path: sentPath, body };
  const { MaxResults, Skip, ContinuationToken, ...rest } = body as Record<string, unknown>;
  const page = legacyPage(MaxResults, Skip, ContinuationToken);
  return { path: sentPath, body: page ? { ...rest, PageNumber: page.number, ...(page.size ? { PageSize: page.size } : {}) } : body };
}
