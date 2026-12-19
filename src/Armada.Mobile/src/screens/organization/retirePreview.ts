import type { RetirePreview } from 'armada-ai-client/types/models';
import { permissionName } from '@dashboard/lib/approvals';

type Translate = (text: string, params?: Record<string, string | number | null | undefined>) => string;

/** A part of what retiring an employee does: a sentence, and the names below it. */
export interface RetirePart {
  key: string;
  text: string;
  rows: string[];
}

/** Pure: "InProgress" as "In progress", in the reader's language when the catalog has it. */
function words(t: Translate, name: string): string {
  const translated = t(name);
  return translated === name ? name.replace(/([a-z])([A-Z])/g, (_, a: string, b: string) => `${a} ${b.toLowerCase()}`) : translated;
}

/** Pure: what retiring an employee does, in the order a person cares: its work, its reports, its permissions. */
export function retireParts(t: Translate, preview: RetirePreview): RetirePart[] {
  const parts: RetirePart[] = [];
  if (preview.openWork.length > 0) {
    parts.push({ key: 'work', text: t('Work that is not finished:'), rows: preview.openWork.map((work) => `${t(work.kind)}: ${work.title || work.id} (${words(t, work.status)})`) });
  }
  parts.push(preview.directReports.length === 0
    ? { key: 'reports', text: t('It has no direct reports.'), rows: [] }
    : {
        key: 'reports',
        text: t('Its direct reports move to {{successor}}:', { successor: preview.successorName ?? preview.successorId ?? t('the top of the tree') }),
        rows: preview.directReports.map((report) => [report.name, report.title].filter(Boolean).join(', ')),
      });
  if (preview.authority.length > 0) {
    parts.push({ key: 'permissions', text: t('Permissions that stop with it:'), rows: preview.authority.map((item) => (item.employeeId === preview.employeeId ? permissionName(t, item.kind) : `${item.employeeName}: ${permissionName(t, item.kind)}`)) });
  }
  if (preview.standingOrders.length > 0) parts.push({ key: 'orders', text: t('Standing orders it holds: {{count}}.', { count: preview.standingOrders.length }), rows: [] });
  if (preview.secretGrants.length > 0) parts.push({ key: 'secrets', text: t('Secret grants it holds: {{count}}.', { count: preview.secretGrants.length }), rows: [] });
  return parts;
}
