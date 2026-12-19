import { expect, it } from 'vitest';
import definitions from '../../../Armada.Core/Services/Insights/InsightCatalog.cs?raw';
import { catalogKeys, catalogProblems } from '../test/catalogKeys';
import { INSIGHT_SCREEN_SENTENCES, INSIGHT_SENTENCES } from './insights';

const sources = {
  ...import.meta.glob<string>(['../components/insights/*.tsx', '../components/home/OrganizationCards.tsx', '../components/usage/UsageByEmployee.tsx', '../components/employees/RevisionEffectSection.tsx', '../components/lineages/*.tsx',
    '../pages/InsightsHub.tsx', '../pages/LineageDetail.tsx', './insights.ts', './insightAnswers.ts', './insightCharts.ts', './lineageTimeline.ts', './lineages.ts', './useInsights.ts', '!**/*.test.tsx'], { eager: true, query: '?raw', import: 'default' }),
};
const DEFINITION = /Define\(\w+, "(?<name>[^"]+)", [\w., ]+, "[^"]+",\s+"(?<text>[^"]+)"/g;

it('has every string of Insights, and the name and the text of every definition, in every language', () => {
  const defined = [...definitions.matchAll(DEFINITION)].flatMap((match) => [match.groups!.name, match.groups!.text]);
  expect(defined.length).toBeGreaterThan(100);
  const screens = Object.keys(INSIGHT_SCREEN_SENTENCES);
  // The API's own wording of a note is never shown, and the path of a shape is no text.
  const keys = catalogKeys(sources, [...defined, ...INSIGHT_SENTENCES, 'Insights', 'Insights sections', 'Count again from the server']).filter((key) => !screens.includes(key) && !/^M-?\d/.test(key));
  expect(catalogProblems(keys)).toEqual([]);
});
