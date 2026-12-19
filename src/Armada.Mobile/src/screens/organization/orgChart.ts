import type { Employee, NextWake, OrganizationTreeNode } from 'armada-ai-client/types/models';

/** One line of the Org Chart list: the heading of a manager's group, or one of the direct reports in it. */
export type OrgChartRow =
  | { kind: 'group'; key: string; manager: Employee | null; count: number }
  | { kind: 'employee'; key: string; employee: Employee; reports: number; nextWake: NextWake | null };

/**
 * Pure: the trees as a list grouped by manager. First the employees nobody manages (the roots, and those whose manager
 * the viewer may not see), then one group per manager, from the top of each tree down. An employee who manages others
 * is a row in its manager's group and the heading of its own.
 */
export function orgChartRows(trees: readonly OrganizationTreeNode[]): OrgChartRow[] {
  const rows: OrgChartRow[] = [];
  const add = (manager: Employee | null, nodes: readonly OrganizationTreeNode[]) => {
    if (nodes.length === 0) return;
    rows.push({ kind: 'group', key: `group-${manager?.id ?? 'top'}`, manager, count: nodes.length });
    for (const node of nodes) rows.push({ kind: 'employee', key: node.employee.id, employee: node.employee, reports: (node.reports ?? []).length, nextWake: node.nextWake ?? null });
  };
  add(null, trees);
  let level: readonly OrganizationTreeNode[] = trees;
  while (level.length > 0) {
    for (const node of level) add(node.employee, node.reports ?? []);
    level = level.flatMap((node) => node.reports ?? []);
  }
  return rows;
}

/** Pure: the rows whose employee matches the search; a group stays while one of its reports matches. */
export function searchOrgChart(rows: readonly OrgChartRow[], search: string): OrgChartRow[] {
  const term = search.trim().toLowerCase();
  if (!term) return [...rows];
  const out: OrgChartRow[] = [];
  let group: OrgChartRow | null = null;
  for (const row of rows) {
    if (row.kind === 'group') { group = row; continue; }
    const { employee } = row;
    if (![employee.name, employee.title, ...employee.duties].some((value) => (value ?? '').toLowerCase().includes(term))) continue;
    if (group) { out.push(group); group = null; }
    out.push(row);
  }
  return out;
}

/** The group open when the Org Chart first shows: the top of the organization. Every manager's group starts collapsed. */
export const TOP_GROUP = 'group-top';

/** Pure: the keys of every manager's group, for Expand all. */
export function orgChartGroups(rows: readonly OrgChartRow[]): string[] {
  return rows.filter((row) => row.kind === 'group').map((row) => row.key);
}

/** Pure: the rows a person sees with some groups collapsed; a collapsed group keeps its heading and hides its reports. */
export function collapseOrgChart(rows: readonly OrgChartRow[], expanded: ReadonlySet<string>): OrgChartRow[] {
  const out: OrgChartRow[] = [];
  let open = true;
  for (const row of rows) {
    if (row.kind === 'group') {
      open = expanded.has(row.key);
      out.push(row);
    } else if (open) {
      out.push(row);
    }
  }
  return out;
}
