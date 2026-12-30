import { formatLocale } from '../i18n/catalog';

type RangeFormat = Intl.DateTimeFormat & { formatRange?: (start: Date, end: Date) => string };

/**
 * The time of a chart bucket, written compactly in the reader's zone and language: a part that both ends share, such as
 * the date or the zone, is written once. Without an end it is one point of time. Seconds are written only when there are any.
 */
export function formatChartTime(locale: string | undefined, startUtc: string, endUtc?: string | null): string {
  const start = new Date(startUtc);
  const end = endUtc ? new Date(endUtc) : start;
  if (Number.isNaN(start.getTime()) || Number.isNaN(end.getTime())) return endUtc ? `${startUtc} - ${endUtc}` : startUtc;
  const seconds = start.getUTCSeconds() !== 0 || end.getUTCSeconds() !== 0;
  const format: RangeFormat = new Intl.DateTimeFormat(locale && formatLocale(locale), {
    year: 'numeric', month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit', second: seconds ? '2-digit' : undefined, timeZoneName: 'short',
  });
  if (start.getTime() === end.getTime()) return format.format(start);
  // An engine without formatRange, or an end before its start, still gets both times.
  if (!format.formatRange || end < start) return `${format.format(start)} - ${format.format(end)}`;
  return format.formatRange(start, end);
}
