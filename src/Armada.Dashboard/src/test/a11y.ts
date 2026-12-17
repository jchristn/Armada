/**
 * Accessibility audit of rendered DOM, run after every test (setup.ts), as the mobile app does. It checks what a
 * machine can check for certain: controls, dialogs and pictures with a name, no control inside another one, and ARIA
 * references that lead somewhere.
 */

export interface A11yIssue {
  rule: 'control-name' | 'image-name' | 'nested-control' | 'dialog-name' | 'broken-reference';
  message: string;
  element: Element;
}

const CONTROL_ROLES = ['button', 'link', 'checkbox', 'radio', 'switch', 'tab', 'menuitem', 'menuitemcheckbox', 'menuitemradio', 'option', 'combobox', 'listbox', 'textbox', 'searchbox', 'slider', 'spinbutton', 'treeitem', 'tree'];
const CONTROLS = ['button', 'a[href]', 'input:not([type="hidden"])', 'select', 'textarea', ...CONTROL_ROLES.map((role) => `[role="${role}"]`)].join(',');
const DIALOGS = 'dialog,[role="dialog"],[role="alertdialog"]';
const PICTURES = 'img,[role="img"]';
/** Elements that may not hold another control: a click or a key press on the inner one would also reach them. */
const LEAF_CONTROLS = ['button', 'a[href]', ...['button', 'link', 'checkbox', 'radio', 'switch', 'tab', 'menuitem', 'option'].map((role) => `[role="${role}"]`)].join(',');
const REFERENCES = ['aria-labelledby', 'aria-describedby', 'aria-errormessage', 'aria-activedescendant'];

const FIELDS = new Set(['INPUT', 'SELECT', 'TEXTAREA']);
const escapeId = (id: string) => id.replace(/["\\]/g, '\\$&');

/** Text an element shows, with the names of the pictures in it and without what is hidden from screen readers. */
function visibleText(node: Node): string {
  if (node.nodeType === 3) return node.textContent ?? '';
  if (!(node instanceof Element) || node.getAttribute('aria-hidden') === 'true' || node.hasAttribute('hidden')) return '';
  const label = node.getAttribute('aria-label')?.trim();
  if (label) return label;
  if (node.tagName === 'IMG') return node.getAttribute('alt') ?? '';
  if (node.tagName === 'TITLE') return node.textContent ?? '';
  return [...node.childNodes].map(visibleText).join(' ') || (node.getAttribute('title') ?? '');
}

/** The name a screen reader gives the element, by the sources of the accessible name computation in their order. */
export function accessibleName(element: Element): string {
  const ids = element.getAttribute('aria-labelledby')?.split(/\s+/).filter(Boolean) ?? [];
  const labelledBy = ids.map((id) => element.ownerDocument.getElementById(id)).map((label) => (label ? visibleText(label) : '')).join(' ').trim();
  if (labelledBy) return labelledBy;
  const label = element.getAttribute('aria-label')?.trim();
  if (label) return label;
  const field = FIELDS.has(element.tagName);
  // Not element.labels: in jsdom that walks the whole page for each field.
  const labels = field ? [element.closest('label'), ...(element.id ? element.ownerDocument.querySelectorAll(`label[for="${escapeId(element.id)}"]`) : [])] : [];
  const fromLabels = labels.map((found) => (found ? visibleText(found) : '')).join(' ').trim();
  if (fromLabels) return fromLabels;
  const type = element.getAttribute('type');
  if (type === 'submit' || type === 'reset' || type === 'button') {
    const value = (element as HTMLInputElement).value;
    if (value || (type !== 'button' && field)) return value || type;
  }
  // A dialog is never named by all the text in it.
  const text = field || element.matches(DIALOGS) ? (element.getAttribute('alt') ?? '') : visibleText(element).trim();
  return text || element.getAttribute('title')?.trim() || element.getAttribute('placeholder')?.trim() || '';
}

/** Hidden from everybody, or from screen readers only. */
function hidden(element: Element): boolean {
  return element.closest('[aria-hidden="true"],[hidden],[style*="display: none"]') !== null;
}

/** Every issue in the tree below `root`, in document order per rule. */
export function auditAccessibility(root: ParentNode): A11yIssue[] {
  const issues: A11yIssue[] = [];
  for (const element of root.querySelectorAll(CONTROLS)) {
    const named = accessibleName(element) !== '';
    const outer = element.parentElement?.closest(LEAF_CONTROLS);
    if ((named && !outer) || hidden(element)) continue;
    if (!named) issues.push({ rule: 'control-name', message: 'has no accessible name', element });
    if (outer) issues.push({ rule: 'nested-control', message: `is inside another control, ${describe(outer)}`, element });
  }
  for (const element of root.querySelectorAll(PICTURES)) {
    // An empty alt says that the picture is decoration.
    if (element.getAttribute('alt') !== '' && !accessibleName(element) && !hidden(element)) issues.push({ rule: 'image-name', message: 'has no text alternative', element });
  }
  for (const element of root.querySelectorAll(DIALOGS)) {
    if (!accessibleName(element) && !hidden(element)) issues.push({ rule: 'dialog-name', message: 'has no accessible name', element });
  }
  for (const attribute of REFERENCES) {
    for (const element of root.querySelectorAll(`[${attribute}]`)) {
      const missing = (element.getAttribute(attribute) ?? '').split(/\s+/).filter((id) => id && !element.ownerDocument.getElementById(id));
      if (missing.length > 0) issues.push({ rule: 'broken-reference', message: `${attribute} names ${missing.join(', ')}, which is not in the page`, element });
    }
  }
  return issues;
}

function describe(element: Element): string {
  const copy = element.cloneNode(false) as Element;
  return copy.outerHTML.slice(0, 200);
}

/** One line per issue. */
export function formatIssues(issues: readonly A11yIssue[]): string {
  return issues.map((issue) => `- [${issue.rule}] ${describe(issue.element)} ${issue.message}`).join('\n');
}
