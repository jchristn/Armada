import type { FlowTone } from '../../../lib/missionFlow';

/** A shape per tone, so that a status is never told by color alone. */
const TONE_PATH: Record<FlowTone, string> = {
  done: 'M3 8.5 6.5 12 13 4.5',
  running: 'M5 3.5v9l7-4.5z',
  waiting: 'M8 4v4.2l2.8 1.8M8 1.8a6.2 6.2 0 1 0 0 12.4A6.2 6.2 0 0 0 8 1.8z',
  pending: 'M4 8h.01M8 8h.01M12 8h.01',
  returned: 'M6 3 2.5 6.5 6 10M2.5 6.5H10a3.5 3.5 0 0 1 0 7H7',
  failed: 'M4 4l8 8M12 4l-8 8',
  cancelled: 'M8 1.8a6.2 6.2 0 1 0 0 12.4A6.2 6.2 0 0 0 8 1.8zM3.8 3.8l8.4 8.4',
  neutral: 'M8 8h.01',
};

const NODE_PATH = {
  request: 'M2.5 3h11v7.5H7L4 13.5v-3H2.5z',
  result: 'M4 14V2.5h8.5L10.5 6l2 3.5H4',
  link: 'M6.5 9.5l3-3M7 4.5 8.3 3.2a3 3 0 0 1 4.3 4.3L11.3 8.8M9 11.5l-1.3 1.3a3 3 0 0 1-4.3-4.3L4.7 7.2',
} as const;

export default function FlowIcon({ tone, shape }: { tone?: FlowTone; shape?: keyof typeof NODE_PATH }) {
  return (
    <svg className="mflow-icon" viewBox="0 0 16 16" width="14" height="14" aria-hidden="true" focusable="false">
      <path d={shape ? NODE_PATH[shape] : TONE_PATH[tone ?? 'neutral']} fill={tone === 'running' ? 'currentColor' : 'none'} stroke="currentColor" strokeWidth={tone === 'pending' ? 2.6 : 1.8} strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  );
}
