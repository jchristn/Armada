/** Addresses of the bundled observability tools. A deployment can set them at build time; otherwise they sit on this host. */
function address(configured: string | undefined, port: number): string {
  if (configured) return configured.replace(/\/$/, '');
  const url = new URL(window.location.origin);
  url.port = String(port);
  return url.origin;
}

export const grafanaUrl = () => address(import.meta.env.VITE_GRAFANA_URL, 3001);
export const prometheusUrl = () => address(import.meta.env.VITE_PROMETHEUS_URL, 9090);
export const tempoUrl = () => address(import.meta.env.VITE_TEMPO_URL, 3200);

function explore(source: 'loki' | 'tempo', query: Record<string, string>, from: string, to: string): string {
  const uid = `armada-${source}`;
  const pane = { datasource: uid, queries: [{ refId: 'A', datasource: { type: source, uid }, ...query }], range: { from, to } };
  return `${grafanaUrl()}/explore?schemaVersion=1&panes=${encodeURIComponent(JSON.stringify({ a: pane }))}`;
}

/** The minutes around some work, so a query does not read all logs. An open end is now. */
function around(fromUtc: string, toUtc: string | null): [string, string] {
  const minute = 60000;
  return [String(Date.parse(fromUtc) - minute), toUtc ? String(Date.parse(toUtc) + minute) : 'now'];
}

/** Grafana's log query for the lines written while a lineage ran. */
export function lineageLogsUrl(id: string, fromUtc: string, toUtc: string | null): string {
  return explore('loki', { expr: `{service_name="armada"} | armada_lineage_id="${id}"`, queryType: 'range' }, ...around(fromUtc, toUtc));
}

/** Grafana's view of a trace, from a W3C traceparent, or null when it names none. */
export function traceUrl(traceParent: string | null | undefined, fromUtc: string, toUtc: string | null): string | null {
  const trace = /^[0-9a-f]{2}-([0-9a-f]{32})-/.exec(traceParent ?? '')?.[1];
  return trace ? explore('tempo', { query: trace, queryType: 'traceql' }, ...around(fromUtc, toUtc)) : null;
}
