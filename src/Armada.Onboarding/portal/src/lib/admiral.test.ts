import { describe, expect, it } from 'vitest';
import { dashboardUrl, harborLinkUrl } from './admiral';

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
  it('builds the dashboard URL', () => {
    expect(dashboardUrl('https://admiral.example.com/')).toBe('https://admiral.example.com/dashboard');
  });
});
