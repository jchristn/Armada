import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { translateTemplate, type I18nCatalog } from '../i18n/catalog';
import { buildEmployeeDuplicatePayload } from './duplicates';
import type { Employee } from 'armada-ai-client/types/models';

const catalog = JSON.parse(readFileSync('../Armada.Core/Resources/i18n/armada.json', 'utf8')) as I18nCatalog;

describe('Employee priorities across client surfaces', () => {
  it('duplicates routing without aliasing the source list', () => {
    const employee = { name: 'Role', promptTemplateName: 'employee.worker', captainPriorities: [{ runtime: 'Mux', endpoint: 'local' }], priorityAvailability: 'WaitForFirstPriority', priorityExhaustion: 'Wait' } as Employee;
    const copy = buildEmployeeDuplicatePayload(employee);
    expect(copy.priorityAvailability).toBe('WaitForFirstPriority');
    copy.captainPriorities![0].endpoint = 'other';
    expect(employee.captainPriorities![0].endpoint).toBe('local');
  });

  for (const locale of Object.keys(catalog.locales)) {
    it(`translates priority controls and interpolation in ${locale}`, () => {
      for (const key of ['Captain priorities', 'Minimum tier', 'Try lower priorities', 'Wait for the first priority', 'Use any eligible captain']) {
        expect(translateTemplate(locale, key, catalog)).not.toBe(key);
      }
      expect(translateTemplate(locale, 'Priority {{number}}', catalog, { number: 3 })).not.toContain('{{');
    });
  }
});
