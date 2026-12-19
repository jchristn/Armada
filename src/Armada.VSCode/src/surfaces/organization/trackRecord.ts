/*
 * An employee's track record as a page to read: how well it catches planted defects on each captain, how its findings
 * fared and how its own work went. Read only; a measurement is started on the dashboard, in the terminal UI or with the CLI.
 */

import * as api from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, EmployeeTrackRecordReport } from 'armada-ai-client/types/models';
import { attemptsOf, checksWork, emptyRecordText, isEarlierDefinition, measuredModel, rateLine, TRACK_RECORD_TEXT, unreviewedText, unsettledText } from '@dashboard/lib/trackRecord';
import { t, tf } from '../../i18n';
import { showMarkdown } from './organizationSay';

/** tf() and t() as the one function the shared words take. */
const say = (text: string, params?: Record<string, string | number | null | undefined>): string => (params ? tf(text, params) : t(text));
const number = (value: number): string => value.toLocaleString();

/** The track record as markdown. */
export function trackRecordMarkdown(employee: Pick<Employee, 'name' | 'duties' | 'currentRevisionId'>, record: EmployeeTrackRecordReport, captainName: (id: string) => string | undefined): string {
  const checks = checksWork(employee);
  const empty = emptyRecordText(record, checks);
  const attempts = attemptsOf(record);
  const rate = (value: Parameters<typeof rateLine>[1]): string => rateLine(say, value, number);
  const paragraphs = [
    `# ${employee.name}: ${t(TRACK_RECORD_TEXT.title)}`,
    checks ? t(TRACK_RECORD_TEXT.intro) : '',
    empty ? t(empty) : checks && record.detection.length === 0 ? t(TRACK_RECORD_TEXT.notMeasured) : '',
    ...record.detection.map((row) => [
      `## ${captainName(row.captainId) ?? row.captainId}, ${measuredModel(say, row.modelIdentity)}`,
      [
        `- **${t(TRACK_RECORD_TEXT.found)}**: ${rate(row.detectionRate)}`,
        `- **${t(TRACK_RECORD_TEXT.stopped)}**: ${rate(row.falsePositiveRate)}`,
        `- **${t(TRACK_RECORD_TEXT.measured)}**: ${new Date(row.lastReviewUtc).toLocaleString()}, ${t(isEarlierDefinition(row, employee.currentRevisionId) ? TRACK_RECORD_TEXT.earlier : TRACK_RECORD_TEXT.inUse)}`,
      ].join('\n'),
      unreviewedText(say, row, number) ?? '',
    ].filter(Boolean).join('\n\n')),
    empty ? '' : [
      checks || record.findings.raised > 0 ? `- **${t(TRACK_RECORD_TEXT.upheld)}**: ${record.findings.raised > 0 ? rate(record.precision) : t(TRACK_RECORD_TEXT.noFindings)}` : '',
      attempts.attempts > 0 ? `- **${t(TRACK_RECORD_TEXT.work)}**: ${tf('{{count}} of {{of}}', { count: number(attempts.succeeded), of: number(attempts.attempts) })}` : '',
    ].filter(Boolean).join('\n'),
    unsettledText(say, record, number) ?? '',
  ];
  // The last list stands apart from the captains above it.
  if (record.detection.length > 0) paragraphs.splice(3 + record.detection.length, 0, '---');
  return paragraphs.filter(Boolean).join('\n\n') + '\n';
}

/** Reads the track record of an employee and opens it. */
export async function showTrackRecord(employeeId: string): Promise<undefined> {
  const [employee, record, captains] = await Promise.all([
    api.getEmployee(employeeId),
    api.getEmployeeTrackRecord(employeeId),
    // Without the names the page shows ids.
    listAll(api.listCaptains).then((all) => all.objects, () => []),
  ]);
  await showMarkdown(trackRecordMarkdown(employee, record, (id) => captains.find((captain) => captain.id === id)?.name));
  return undefined;
}
