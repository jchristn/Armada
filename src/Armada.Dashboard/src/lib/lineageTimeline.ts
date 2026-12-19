import type { LineageTimelineEntry, LineageTimelineKind } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';
import { insightPart } from './insights';

/** The row of what people did, and of work that no employee has. */
export const PEOPLE_ROW = 'people';

export const TIMELINE_KIND_TEXT: Record<LineageTimelineKind, string> = {
  Turn: 'Answer', Mission: 'Mission', Finding: 'Finding', Escalation: 'Question that went up', Guard: 'Stopped by a limit', HumanAct: 'A person acted',
};

export interface TimelineBar { entry: LineageTimelineEntry; start: number; end: number; /** Still runs. */ open: boolean; lane: number; /** The work came from another employee: the hop it arrived with. */ handed: number | null }
export interface TimelineMark { entry: LineageTimelineEntry; at: number }
export interface TimelineRow { key: string; name: string | null; lanes: number; bars: TimelineBar[]; marks: TimelineMark[] }
export interface Timeline { rows: TimelineRow[]; start: number; end: number }

/** Entries as rows of employees, the first one to act first and people last. Bars of one row that overlap lie below one another. */
export function buildTimeline(entries: readonly LineageTimelineEntry[], now: number): Timeline {
  const rows = new Map<string, TimelineRow>();
  const free = new Map<string, number[]>();
  const hops = new Map<string, number>();
  let start = Infinity;
  let end = -Infinity;
  for (const entry of [...entries].sort((a, b) => Date.parse(a.startUtc) - Date.parse(b.startUtc))) {
    const key = entry.kind === 'HumanAct' || !entry.employeeId ? PEOPLE_ROW : entry.employeeId;
    const row = rows.get(key) ?? { key, name: key === PEOPLE_ROW ? null : entry.employeeName, lanes: 1, bars: [], marks: [] };
    rows.set(key, row);
    const at = Date.parse(entry.startUtc);
    start = Math.min(start, at);
    if (entry.kind === 'Turn' || entry.kind === 'Mission') {
      const open = !entry.endUtc;
      const until = Math.max(at, open ? now : Date.parse(entry.endUtc!));
      const ends = free.get(key) ?? [];
      let lane = ends.findIndex((last) => last <= at);
      if (lane < 0) lane = ends.length;
      ends[lane] = until;
      free.set(key, ends);
      row.lanes = Math.max(row.lanes, ends.length);
      const handed = entry.hop != null && entry.hop > 0 && entry.hop !== hops.get(key) ? entry.hop : null;
      if (entry.hop != null) hops.set(key, entry.hop);
      row.bars.push({ entry, start: at, end: until, open, lane, handed });
      end = Math.max(end, until);
    } else {
      row.marks.push({ entry, at });
      end = Math.max(end, at);
    }
  }
  return { rows: [...rows.values()].sort((a, b) => Number(a.key === PEOPLE_ROW) - Number(b.key === PEOPLE_ROW)), start: Number.isFinite(start) ? start : now, end: Number.isFinite(end) ? Math.max(end, start + 1000) : now };
}

const MINUTE = 60000;
const STEPS = [1, 2, 5, 10, 15, 30, 60, 120, 180, 360, 720, 1440, 2880, 10080, 43200].map((minutes) => minutes * MINUTE);

/** Round moments for the axis, at most as many as fit. */
export function timeTicks(start: number, end: number, most: number): number[] {
  const span = end - start;
  const step = STEPS.find((item) => span / item <= most) ?? Math.ceil(span / most);
  const offset = new Date(start).getTimezoneOffset() * MINUTE;
  const ticks: number[] = [];
  for (let at = Math.ceil((start - offset) / step) * step + offset; at <= end; at += step) ticks.push(at);
  return ticks;
}

/** What an entry is about, in the reader's language. A mission has the title it was given. */
export function timelineLabel(t: Translate, entry: Pick<LineageTimelineEntry, 'kind' | 'label'>): string {
  if (entry.kind === 'Mission') return entry.label;
  if (entry.kind === 'Guard') return insightPart(t, 'guardTrips', entry.label);
  if (entry.kind === 'HumanAct') return insightPart(t, 'attentionActs', entry.label);
  if (entry.kind === 'Escalation') return insightPart(t, 'escalations', entry.label);
  return t(LABEL_TEXT[entry.label] ?? entry.label);
}

/** Why a turn ran, and how severe a finding is. */
const LABEL_TEXT: Record<string, string> = {
  Message: 'To a person', FollowUp: 'After an approval', Summary: 'A summary', Report: 'A report of finished work', Narration: 'An update', Consult: 'To another employee',
  Blocking: 'Blocks the work', NonBlocking: 'Does not block',
};

export function timelineHref(entry: Pick<LineageTimelineEntry, 'kind' | 'id'>): string | null {
  return entry.kind === 'Mission' ? `/missions/${encodeURIComponent(entry.id)}` : null;
}
