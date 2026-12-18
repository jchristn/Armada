import type { EmployeeTemplateSource } from 'armada-ai-client/types/models';

/** Where a template came from (English, translate with t()). Shared by the dashboard and the mobile app. */
export const TEMPLATE_SOURCE_TEXT: Record<EmployeeTemplateSource, string> = {
  BuiltIn: 'Built in',
  Library: 'From the library',
  Imported: 'Imported',
  Custom: 'Written here',
};

/** Address of a template's page. */
export function employeeTemplateHref(id: string): string {
  return `/employee-templates/${encodeURIComponent(id)}`;
}

/** Whether a template can be removed: the built-in ones stay. */
export function canDeleteTemplate(source: EmployeeTemplateSource): boolean {
  return source !== 'BuiltIn';
}
