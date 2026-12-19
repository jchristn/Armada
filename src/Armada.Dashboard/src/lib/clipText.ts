/** One line of at most `max` characters, for places that cannot wrap, such as a label in a drawing. */
export function clipText(text: string, max: number): string {
  const line = text.replace(/\s+/g, ' ').trim();
  return line.length > max ? `${line.slice(0, max - 1)}…` : line;
}
