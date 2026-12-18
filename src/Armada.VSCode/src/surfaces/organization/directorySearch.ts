/*
 * The directory inside the Organization view: one search line (words, and duty:, skill: or tag: to narrow it), read
 * from the Admiral's directory, and who may reach an employee from outside its team. Pure but for findInDirectory.
 */

import { findEmployees } from 'armada-ai-client';
import { fetchAllPages } from 'armada-ai-client/paging';
import type { DirectoryEntry, DirectorySearchQuery, Duty, Employee, OrganizationTreeNode } from 'armada-ai-client/types/models';
import { t, tf } from '../../i18n';
import { DIRECTORY_TEXT, DUTY_TEXT } from './organizationText';

/** Entries read per request. */
const PAGE_SIZE = 200;

/**
 * Reads a search line: "payments duty:Build skill:"release notes"".
 * @returns The search, or null when the line is empty.
 * @throws Error naming a duty that does not exist.
 */
export function parseDirectorySearch(line: string): DirectorySearchQuery | null {
  const query: DirectorySearchQuery = {};
  const words = line.replace(/(?:^|\s)(duty|skill|tag):(?:"([^"]*)"|(\S*))/gi, (_, key: string, quoted: string | undefined, plain: string | undefined) => {
    const value = (quoted ?? plain ?? '').trim();
    if (!value) return ' ';
    if (key.toLowerCase() === 'skill') query.skill = value;
    else if (key.toLowerCase() === 'tag') query.tag = value;
    else {
      const duty = (Object.keys(DUTY_TEXT) as Duty[]).find((d) => d.toLowerCase() === value.toLowerCase());
      if (!duty) throw new Error(tf(DIRECTORY_TEXT.unknownDuty, { duty: value, duties: Object.keys(DUTY_TEXT).join(', ') }));
      query.duty = duty;
    }
    return ' ';
  }).replace(/\s+/g, ' ').trim();
  if (words) query.text = words;
  return Object.keys(query).length ? query : null;
}

/** Everyone in the directory that matches, page by page. */
export async function findInDirectory(query: DirectorySearchQuery): Promise<DirectoryEntry[]> {
  return (await fetchAllPages((page) => findEmployees({ ...query, ...page }), { maxResults: PAGE_SIZE })).objects;
}

/** A match as a row of the view: the employee of the tree when it is there, else what the directory says of it. */
export function directoryNode(entry: DirectoryEntry, known: Employee | undefined): OrganizationTreeNode {
  const employee = known ?? ({
    id: entry.employeeId, name: entry.name, handle: entry.handle, title: entry.title, description: entry.description, duties: entry.duties, status: 'Active',
    parentEmployeeId: entry.managerEmployeeId, shared: entry.shared, hasOffice: entry.hasOffice, isBuiltIn: true,
  } as Employee);
  return { employee, depth: 0, reports: [] };
}

/** Who outside its team may reach an employee, in a sentence; empty when nobody may. */
export function exposureText(exposure: string | null | undefined): string {
  if (exposure === 'Public') return t(DIRECTORY_TEXT.exposedPublic);
  return exposure === 'Tenant' ? t(DIRECTORY_TEXT.exposedTenant) : '';
}
