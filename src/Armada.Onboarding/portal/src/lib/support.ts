import type { SupportCategory, SupportStatus } from '../api/types';
import { uploadSupportAttachment } from '../api/client';
import { readFileAsBase64 } from './files';

export const CATEGORIES: Array<{ value: SupportCategory; label: string }> = [
  { value: 'Account', label: 'Account and sign-in' },
  { value: 'Billing', label: 'Billing' },
  { value: 'Harbor', label: 'Harbor' },
  { value: 'MobileApp', label: 'Mobile app' },
  { value: 'Bug', label: 'Something is broken' },
  { value: 'Other', label: 'Something else' },
];

export const STATUSES: SupportStatus[] = ['Open', 'WaitingOnSupport', 'WaitingOnCustomer', 'Closed'];

export function categoryLabel(value: string): string {
  return CATEGORIES.find((c) => c.value === value)?.label ?? value;
}

/** Uploads files one at a time; returns the names that failed. */
export async function uploadAll(caseId: string, files: File[]): Promise<string[]> {
  const failed: string[] = [];
  for (const file of files) {
    try {
      await uploadSupportAttachment(caseId, {
        FileName: file.name,
        ContentType: file.type || 'application/octet-stream',
        DataBase64: await readFileAsBase64(file),
      });
    } catch {
      failed.push(file.name);
    }
  }
  return failed;
}
