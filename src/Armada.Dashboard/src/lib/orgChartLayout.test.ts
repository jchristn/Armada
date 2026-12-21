import { describe, expect, it } from 'vitest';
import type { Employee, OrganizationTreeNode } from 'armada-ai-client/types/models';
import { organizationRows } from './employees';
import {
  allOpen, anchoredScroll, avatarHue, cardStatus, frameChart, chartKeyTarget, chartKeyToggle, clampZoom, collapsedIds, fitZoom, initials, isOpen, managersAbove, MAX_ZOOM, MIN_ZOOM, parseOpenChoices, parseZoom,
  stepZoom, withOpen, workingEmployeeIds,
} from './orgChartLayout';

const employee = (id: string, over: Partial<Employee> = {}) => ({ id, name: id, status: 'Active', duties: ['Build'], ...over }) as unknown as Employee;
const node = (id: string, reports: OrganizationTreeNode[] = []): OrganizationTreeNode => ({ employee: employee(id), depth: 0, reports });

// vp -> (dir -> (eng1, eng2), qa -> (tester)), pm ; solo
const trees = [node('vp', [node('dir', [node('eng1'), node('eng2')]), node('qa', [node('tester')]), node('pm')]), node('solo')];
const ids = (rows: ReturnType<typeof organizationRows>) => rows.map((row) => row.node.employee.id);

describe('which teams are open', () => {
  it('opens only the roots by default, so the top two levels show', () => {
    expect(isOpen({}, 'vp', 0)).toBe(true);
    expect(isOpen({}, 'dir', 1)).toBe(false);
    expect([...collapsedIds(trees, {})].sort()).toEqual(['dir', 'qa']);
    expect(ids(organizationRows(trees, collapsedIds(trees, {})))).toEqual(['vp', 'dir', 'qa', 'pm', 'solo']);
  });

  it('keeps a choice made by hand over the default, and opens or closes every team at once', () => {
    const choices = withOpen({}, ['dir'], true);
    expect(ids(organizationRows(trees, collapsedIds(trees, choices)))).toEqual(['vp', 'dir', 'eng1', 'eng2', 'qa', 'pm', 'solo']);
    expect(collapsedIds(trees, withOpen(choices, ['vp'], false))).toEqual(new Set(['vp', 'qa']));
    expect(allOpen(trees, true)).toEqual({ vp: true, dir: true, qa: true });
    expect(collapsedIds(trees, allOpen(trees, true)).size).toBe(0);
    expect(collapsedIds(trees, allOpen(trees, false))).toEqual(new Set(['vp', 'dir', 'qa']));
  });

  it('reads back only what it wrote', () => {
    expect(parseOpenChoices(JSON.stringify({ dir: true, vp: false }))).toEqual({ dir: true, vp: false });
    expect(parseOpenChoices('{"dir":"yes","qa":true}')).toEqual({ qa: true });
    expect(parseOpenChoices('[1]')).toEqual({});
    expect(parseOpenChoices('not json')).toEqual({});
    expect(parseOpenChoices(null)).toEqual({});
  });

  it('finds the managers to open to show an employee', () => {
    expect(managersAbove(trees, 'eng2')).toEqual(['vp', 'dir']);
    expect(managersAbove(trees, 'pm')).toEqual(['vp']);
    expect(managersAbove(trees, 'vp')).toEqual([]);
    expect(managersAbove(trees, 'nobody')).toEqual([]);
  });
});

describe('the status on a card', () => {
  it('says the worst first: retired, frozen, needs attention, working, idle', () => {
    const advice = [{ kind: 'Idle' }] as never[];
    expect(cardStatus({ employee: { status: 'Retired' }, freeze: {} as never, working: true })).toBe('Retired');
    expect(cardStatus({ employee: { status: 'Frozen' } })).toBe('Frozen');
    expect(cardStatus({ employee: { status: 'Active' }, freeze: {} as never, advice })).toBe('Frozen');
    expect(cardStatus({ employee: { status: 'Active' }, advice, working: true })).toBe('NeedsAttention');
    expect(cardStatus({ employee: { status: 'Active' }, health: 'Unhealthy' })).toBe('NeedsAttention');
    expect(cardStatus({ employee: { status: 'Active' }, health: 'Healthy', working: true })).toBe('Working');
    expect(cardStatus({ employee: { status: 'Active' } })).toBe('Idle');
  });

  it('counts an employee as working only while a mission of its runs', () => {
    expect(workingEmployeeIds([{ employeeId: 'a', status: 'InProgress' }, { employeeId: 'b', status: 'Complete' }, { employeeId: null, status: 'InProgress' }])).toEqual(new Set(['a']));
  });

  it('draws initials from the words that start with a capital, and a steady hue', () => {
    expect(initials('VP of Product')).toBe('VP');
    expect(initials('Ask Armada')).toBe('AA');
    expect(initials('engineer')).toBe('E');
    expect(initials('Quality Judge Two')).toBe('QJ');
    expect(initials('翻訳者')).toBe('翻');
    expect(avatarHue('emp_1')).toBe(avatarHue('emp_1'));
    expect(avatarHue('emp_1')).toBeGreaterThanOrEqual(0);
    expect(avatarHue('emp_1')).toBeLessThan(360);
  });
});

describe('the keyboard in the chart', () => {
  const rows = organizationRows(trees, collapsedIds(trees, { dir: true }));
  const go = (from: string, key: string) => chartKeyTarget(rows, from, key);

  it('goes up to the manager and down to the first report of an open team', () => {
    expect(go('eng1', 'ArrowUp')).toBe('dir');
    expect(go('dir', 'ArrowUp')).toBe('vp');
    expect(go('vp', 'ArrowUp')).toBeNull();
    expect(go('vp', 'ArrowDown')).toBe('dir');
    expect(go('dir', 'ArrowDown')).toBe('eng1');
    expect(go('qa', 'ArrowDown')).toBeNull();
    expect(go('eng1', 'ArrowDown')).toBeNull();
  });

  it('goes left and right along the level, also into the next team, and to the ends with Home and End', () => {
    expect(go('dir', 'ArrowRight')).toBe('qa');
    expect(go('qa', 'ArrowRight')).toBe('pm');
    expect(go('pm', 'ArrowRight')).toBeNull();
    expect(go('qa', 'ArrowLeft')).toBe('dir');
    expect(go('vp', 'ArrowRight')).toBe('solo');
    expect(go('eng2', 'ArrowLeft')).toBe('eng1');
    expect(go('eng2', 'Home')).toBe('vp');
    expect(go('vp', 'End')).toBe('solo');
    expect(go('vp', 'x')).toBeNull();
    expect(chartKeyTarget(rows, 'nobody', 'ArrowUp')).toBeNull();
  });

  it('opens and closes a team with Space, + and -', () => {
    expect(chartKeyToggle(' ')).toBe('toggle');
    expect(chartKeyToggle('+')).toBe('open');
    expect(chartKeyToggle('-')).toBe('close');
    expect(chartKeyToggle('Enter')).toBeNull();
  });
});

describe('the zoom of the canvas', () => {
  it('steps within its bounds and fits a large chart', () => {
    expect(stepZoom(1, 1)).toBe(1.2);
    expect(stepZoom(1, -1)).toBe(0.83);
    expect(stepZoom(MAX_ZOOM, 1)).toBe(MAX_ZOOM);
    expect(stepZoom(MIN_ZOOM, -1)).toBe(MIN_ZOOM);
    expect(clampZoom(Number.NaN)).toBe(1);
    expect(fitZoom({ width: 2000, height: 500 }, { width: 1000, height: 600 })).toBe(0.5);
    expect(fitZoom({ width: 500, height: 300 }, { width: 1000, height: 600 })).toBe(1);
    expect(fitZoom({ width: 100000, height: 300 }, { width: 1000, height: 600 })).toBe(MIN_ZOOM);
    expect(parseZoom('0.5')).toBe(0.5);
    expect(parseZoom('nonsense')).toBe(1);
    expect(parseZoom(null)).toBe(1);
  });
});

describe('framing the chart', () => {
  const view = { width: 1000, height: 500 };
  it('fits a chart that is still readable at 60% or more, never above the actual size', () => {
    expect(frameChart({ width: 800, height: 300 }, view, { left: 300, right: 500 })).toEqual({ zoom: 1, scrollLeft: 0, scrollTop: 0 });
    expect(frameChart({ width: 1600, height: 400 }, view, { left: 700, right: 900 })).toEqual({ zoom: 0.62, scrollLeft: 0, scrollTop: 0 });
    expect(frameChart({ width: 1000, height: 820 }, view, { left: 400, right: 600 }).zoom).toBe(0.6);
  });

  it('keeps a wide chart at its actual size, shows the top and centers the roots as far as it can', () => {
    expect(frameChart({ width: 3000, height: 600 }, view, { left: 1400, right: 1600 })).toEqual({ zoom: 1, scrollLeft: 1000, scrollTop: 0 });
    // Several roots: their group is centered.
    expect(frameChart({ width: 3000, height: 600 }, view, { left: 1000, right: 2400 })).toEqual({ zoom: 1, scrollLeft: 1200, scrollTop: 0 });
    // Roots spread wider than the viewport: the first is centered, not the empty middle.
    expect(frameChart({ width: 3000, height: 600 }, view, { left: 800, right: 2400, firstRight: 1000 })).toEqual({ zoom: 1, scrollLeft: 400, scrollTop: 0 });
    // A root near an edge: the scroll stops at the edge of the chart.
    expect(frameChart({ width: 3000, height: 600 }, view, { left: 50, right: 250 }).scrollLeft).toBe(0);
    expect(frameChart({ width: 3000, height: 600 }, view, { left: 2850, right: 2990 }).scrollLeft).toBe(2000);
  });

  it('keeps an opened card where it stood on screen', () => {
    expect(anchoredScroll({ left: 100, top: 20 }, { x: 400, y: 80 }, { x: 650, y: 80 })).toEqual({ left: 350, top: 20 });
    expect(anchoredScroll({ left: 100, top: 20 }, { x: 400, y: 80 }, { x: 400, y: 80 })).toEqual({ left: 100, top: 20 });
  });
});
