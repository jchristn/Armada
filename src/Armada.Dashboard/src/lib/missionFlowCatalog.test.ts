import { catalogKeys, catalogProblems } from '../test/catalogKeys';
import { DISPOSITION_WORDS, FLOW_CARGO_TEXT, FLOW_COUNT_TEXT, FLOW_EDGE_TEXT, FLOW_OUTCOME_TEXT } from './missionFlow';
import { STATUS_WORDS } from './statusDescriptions';

const sources = import.meta.glob(['../components/missions/flow/*.{ts,tsx}', '!../components/missions/flow/*.test.tsx', './missionFlow.ts', './missionFlowWords.ts', './missionFlowDetails.ts'], { query: '?raw', import: 'default', eager: true }) as Record<string, string>;

it('has every text of the mission flow in every language', () => {
  expect(Object.keys(sources).length).toBeGreaterThan(5);
  const tables = [DISPOSITION_WORDS, FLOW_CARGO_TEXT, FLOW_COUNT_TEXT, FLOW_EDGE_TEXT, FLOW_OUTCOME_TEXT, STATUS_WORDS].flatMap((table) => Object.values(table));
  const ofTheList = ['Flow', 'Show the employees this mission passed through as a flowchart, with what each received, made and used.'];
  // The path of an icon is no text.
  expect(catalogProblems(catalogKeys(sources, [...tables, ...ofTheList]).filter((key) => !/^M\d/.test(key)))).toEqual([]);
});
