import { catalogKeys, catalogProblems } from '../test/catalogKeys';

const sources = import.meta.glob([
  '../components/missions/flow/VoyageFlowView.tsx',
  '../components/missions/flow/FlowSummary.tsx',
  '../components/missions/flow/FlowPanel.tsx',
  '../components/missions/flow/FlowNodeCard.tsx',
  '../components/missions/flow/FlowCanvas.tsx',
  './voyageFlow.ts',
  './voyageFlowLayout.ts',
], { query: '?raw', import: 'default', eager: true }) as Record<string, string>;

/** The texts of the voyage flow, also those that reach t() through a variable or a table. */
const TEXTS = [
  'Who asked, every mission with each of its steps, and how the voyage ended.',
  'Missions done',
  '{{done}} of {{total}}',
  '{{done}} of {{total}} missions done',
  '{count, plural, one {# step} other {# steps}}',
  'Missions whose work is finished.',
  'Missions with a captain at work now.',
  'Missions that ended in a failure.',
  'Missions that wait for a captain, a person or another mission, and those that have not started.',
  'Missions that were cancelled.',
  'From the start of the voyage to its end, or to now while it goes on.',
  '{{shown}} of {{total}} missions are shown, the oldest first, because this voyage is very large. The numbers cover those; the table below lists every mission.',
  'This voyage is very large, so not every step is shown. The numbers cover those shown; the table below lists every mission.',
  'The voyage could not be read: {{message}}',
  'The voyage could not be read again, so this may be out of date: {{message}}',
  'The missions of this voyage and their steps. Use the arrow keys to move between them and Enter to open one.',
  'Zoom so the whole voyage fits.',
  'Open the flow of this mission.',
  'Missions and steps as a list',
  'Starts after {{name}}',
  'Starts after every other mission',
  'Back to the voyage',
  '{{name}}: {{status}}',
  'Open the voyage that this mission belongs to, with all of its missions.',
  'continues parent',
  'forks from parent',
  'integration',
];

it('has every text of the voyage flow in every language', () => {
  expect(Object.keys(sources).length).toBeGreaterThanOrEqual(6);
  // The path of an icon is no text.
  expect(catalogProblems(catalogKeys(sources, TEXTS).filter((key) => !/^M\d/.test(key)))).toEqual([]);
});
