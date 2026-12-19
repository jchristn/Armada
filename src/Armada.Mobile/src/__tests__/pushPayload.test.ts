import {
  ACTION_APPROVE,
  ACTION_DENY,
  appPathForPushLink,
  canAct,
  parsePushData,
  responseAction,
} from '../push/payload';

describe('push deep link validation', () => {
  it.each([
    ['/missions/msn_abc123', '/missions/msn_abc123'],
    ['/voyages/vyg_1', '/voyages/vyg_1'],
    ['/captains/cpt_1', '/captains/cpt_1'],
    ['/deployments/dpl_1', '/deployments/dpl_1'],
    ['/ask/ath_1', '/ask/ath_1'],
    ['/conversations/ath_1', '/conversations/ath_1'],
    ['/inbox', '/inbox'],
    ['/server?tab=cli-permissions&request=cpr_1', '/server?tab=cli-permissions&request=cpr_1'],
    ['/dashboard/missions/msn_1', '/missions/msn_1'],
    ['armada://missions/msn_1', '/missions/msn_1'],
    ['https://admiral.example/dashboard/missions/msn_1', '/missions/msn_1'],
    ['/approvals', '/approvals'],
    ['/executives/emp_1?tab=reports&report=rpt_1', '/executives/emp_1?tab=reports&report=rpt_1'],
    ['/standing-orders/sor_1', '/standing-orders/sor_1'],
    ['/wakes/wak_1', '/wakes/wak_1'],
  ])('accepts %s', (link, expected) => {
    expect(appPathForPushLink(link)).toBe(expected);
  });

  it.each([
    ['javascript:alert(1)'],
    ['file:///etc/passwd'],
    ['/missions/../admin/users'],
    ['/missions/./x'],
    ['/no-such-page/x'],
    ['/missions\u0000/msn_1'],
    ['/missions/msn_1\n'],
    [''],
    ['/'],
    ['armada://'],
    [42],
    [null],
    [{ url: '/missions/msn_1' }],
    ['/missions/' + 'a'.repeat(3000)],
    ['/missions/..%2Fusers%2Fusr_x'],
    ['/missions/%E0%A4%A'],
  ])('rejects %#', (link) => {
    expect(appPathForPushLink(link)).toBeNull();
  });
});

describe('push payload parsing', () => {
  it('a link with malformed percent-encoding is ignored; the push still opens the app', () => {
    const parsed = parsePushData({ url: '/missions/%E0%A4%A', kind: 'failed', entityId: 'msn_1', category: 'MissionFailed' });
    expect(parsed).not.toBeNull();
    expect(parsed!.path).toBeNull();
    expect(parsed!.entityId).toBe('msn_1');
  });

  const base = { url: '/ask/ath_t1', kind: 'proposal', entityId: 'aap_p1', category: 'Proposal', conversationId: 'ath_t1', deviceId: 'pdv_d1' };

  it('parses the server data object', () => {
    expect(parsePushData(base)).toEqual({
      kind: 'proposal', path: '/ask/ath_t1', entityId: 'aap_p1', conversationId: 'ath_t1', deviceId: 'pdv_d1', category: 'Proposal',
    });
  });

  it('opens a brief as a page, and a wake that needs a person or a paused order at the order; none can be approved', () => {
    const brief = parsePushData({ url: '/executives/emp_1?tab=reports&report=rpt_1', kind: 'brief', entityId: 'rpt_1', category: 'Brief', deviceId: 'pdv_d1' })!;
    expect([brief.path, brief.category]).toEqual(['/executives/emp_1?tab=reports&report=rpt_1', 'Brief']);
    const wake = parsePushData({ url: '/standing-orders/sor_1', kind: 'wake_attention', entityId: 'wak_1', category: 'WakeAttention', deviceId: 'pdv_d1' })!;
    expect([wake.path, wake.category]).toEqual(['/standing-orders/sor_1', 'WakeAttention']);
    const paused = parsePushData({ url: '/standing-orders/sor_1', kind: 'standing_order_paused', entityId: 'sor_1', category: 'WakeAttention' })!;
    expect(paused.path).toBe('/standing-orders/sor_1');
    expect([brief, wake, paused].some(canAct)).toBe(false);
  });

  it('reads a withdrawal, which names the item and the device and opens nothing', () => {
    expect(parsePushData({ url: '/', kind: 'withdrawn', entityId: 'wak_1', deviceId: 'pdv_d1' })).toMatchObject({ kind: 'withdrawn', path: null, entityId: 'wak_1', deviceId: 'pdv_d1' });
  });

  it('ignores anything that is not an Armada push', () => {
    expect(parsePushData(null)).toBeNull();
    expect(parsePushData('x')).toBeNull();
    expect(parsePushData([base])).toBeNull();
    expect(parsePushData({ ...base, kind: 'rm_rf' })).toBeNull();
    expect(parsePushData({ url: '/missions/msn_1' })).toBeNull();
  });

  it('drops malformed ids and links instead of trusting them', () => {
    const parsed = parsePushData({ ...base, url: 'javascript:x', entityId: 'aap_1; DROP', conversationId: 'msn_wrongprefix', deviceId: '../pdv', category: 'Nope' })!;
    expect(parsed.path).toBeNull();
    expect(parsed.entityId).toBeNull();
    expect(parsed.conversationId).toBeNull();
    expect(parsed.deviceId).toBeNull();
    expect(parsed.category).toBeNull();
    expect(canAct(parsed)).toBe(false);
  });

  it('accepts real PrettyId ids, whose body can contain _ and -', () => {
    const parsed = parsePushData({ url: '/ask/ath_k2j3_Ab-9', kind: 'proposal', entityId: 'aap_muyliuwq_Fg2p67toB2W', category: 'Proposal', conversationId: 'ath_k2j3_Ab-9', deviceId: 'pdv_muyliuwq_Fg2p67toB2W' })!;
    expect(parsed.entityId).toBe('aap_muyliuwq_Fg2p67toB2W');
    expect(parsed.conversationId).toBe('ath_k2j3_Ab-9');
    expect(parsed.deviceId).toBe('pdv_muyliuwq_Fg2p67toB2W');
    expect(canAct(parsed)).toBe(true);
  });

  it('a test push links to the root: it just opens the app', () => {
    expect(parsePushData({ url: '/', kind: 'test', entityId: 'pdv_1', category: 'Test', deviceId: 'pdv_1' })).toMatchObject({ kind: 'test', path: null, category: 'Test' });
  });

  it('maps action identifiers', () => {
    expect(responseAction(ACTION_APPROVE)).toBe('approve');
    expect(responseAction(ACTION_DENY)).toBe('deny');
    expect(responseAction('expo.modules.notifications.actions.DEFAULT')).toBe('open');
    expect(responseAction('something.else')).toBe('open');
    expect(responseAction(null)).toBe('open');
  });

  it('only proposals and CLI permission requests are actionable; a proposal of a run has no conversation', () => {
    expect(canAct(parsePushData(base)!)).toBe(true);
    expect(canAct(parsePushData({ ...base, conversationId: undefined })!)).toBe(true);
    expect(canAct(parsePushData({ url: '/server?tab=cli-permissions&request=cpr_1', kind: 'cli_permission', entityId: 'cpr_1', category: 'CliPermission' })!)).toBe(true);
    expect(canAct(parsePushData({ url: '/server?tab=cli-permissions&request=cpr_1', kind: 'cli_permission', entityId: 'msn_1', category: 'CliPermission' })!)).toBe(false);
    expect(canAct(parsePushData({ url: '/missions/msn_1', kind: 'failed', entityId: 'msn_1', category: 'MissionFailed' })!)).toBe(false);
    const alert = parsePushData({ url: '/inbox?modelAlert=mal_1', kind: 'model_alert', entityId: 'mal_1', category: 'ModelAlert' });
    expect(alert).not.toBeNull();
    expect(canAct(alert!)).toBe(false);
  });
});
