import { describe, expect, it } from 'vitest';
import { a2aUrl, dashboardUrl, harborLinkUrl } from './admiral';

describe('harborLinkUrl', () => {
  it('maps https to wss and appends the Harbor link path', () => {
    expect(harborLinkUrl('https://admiral.example.com')).toBe('wss://admiral.example.com/v1.0/harbor/connect');
    expect(harborLinkUrl('https://admiral.example.com/')).toBe('wss://admiral.example.com/v1.0/harbor/connect');
  });
  it('maps http to ws and keeps the port', () => {
    expect(harborLinkUrl('http://10.0.0.5:7890')).toBe('ws://10.0.0.5:7890/v1.0/harbor/connect');
  });
  it('rejects empty and invalid URLs', () => {
    expect(harborLinkUrl('')).toBeNull();
    expect(harborLinkUrl('not a url')).toBeNull();
  });
  it('builds the A2A address of a tenant', () => {
    expect(a2aUrl('https://admiral.example.com/', 'ten_1')).toBe('https://admiral.example.com/a2a/ten_1');
    expect(a2aUrl('https://admiral.example.com', null)).toBeNull();
    expect(a2aUrl('', 'ten_1')).toBeNull();
  });
  it('builds the dashboard URL', () => {
    expect(dashboardUrl('https://admiral.example.com/')).toBe('https://admiral.example.com/dashboard');
  });
});
