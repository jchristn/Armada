import { accessibleName, auditAccessibility, formatIssues } from './a11y';

function audit(html: string) {
  const root = document.createElement('div');
  root.innerHTML = html;
  document.body.replaceChildren(root);
  const issues = auditAccessibility(document);
  document.body.replaceChildren();
  return issues.map((issue) => issue.rule);
}

describe('accessibility audit', () => {
  it.each([
    ['a button with text', '<button>Save</button>'],
    ['an icon button with a title', '<button title="Copy"><svg></svg></button>'],
    ['a field in its label', '<label>Name <input /></label>'],
    ['a field named by a label elsewhere', '<label for="n">Name</label><input id="n" />'],
    ['a field with a placeholder only', '<input placeholder="Filter..." />'],
    ['a dialog named by its heading', '<div role="dialog" aria-labelledby="h"><h2 id="h">Edit</h2></div>'],
    ['a decorative picture', '<img alt="" />'],
    ['a hidden control', '<div aria-hidden="true"><button></button></div>'],
    ['a file field that is not shown', '<input type="file" style="display: none">'],
    ['a link in a tree row', '<ul role="tree" aria-label="Chart"><li role="treeitem" tabindex="0"><a href="/a">Ann</a></li></ul>'],
  ])('accepts %s', (_name, html) => {
    expect(audit(html)).toEqual([]);
  });

  it.each([
    ['a button with only an icon', '<button><svg></svg></button>', ['control-name']],
    ['a field with no label', '<input />', ['control-name']],
    ['a select with no label', '<select><option>One</option></select>', ['control-name']],
    ['a button in a link', '<a href="/a">Open <button>Copy</button></a>', ['nested-control']],
    ['a picture with no alternative', '<img src="a.png" />', ['image-name']],
    ['a dialog with text but no name', '<div role="dialog">Are you sure?</div>', ['dialog-name']],
    ['a description that is gone', '<button aria-describedby="gone">Save</button>', ['broken-reference']],
  ])('reports %s', (_name, html, rules) => {
    expect(audit(html)).toEqual(rules);
  });

  it('names an element as a screen reader does and prints the issue on one line', () => {
    document.body.innerHTML = '<span id="a">From label</span><button aria-labelledby="a" aria-label="Other">Text</button><i role="img"></i>';
    expect(accessibleName(document.querySelector('button')!)).toBe('From label');
    expect(formatIssues(auditAccessibility(document))).toBe('- [image-name] <i role="img"></i> has no text alternative');
    document.body.replaceChildren();
  });
});
