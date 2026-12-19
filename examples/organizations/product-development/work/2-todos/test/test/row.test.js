import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import { row } from '../public/row.js';
import { fakeDocument, press } from '../testing/fake-document.js';

const todo = { id: '1', text: '<b>Buy milk</b>' };

test('a to-do is shown as text, not as HTML', () => {
  const item = row(fakeDocument, todo, {});
  assert.equal(item.children[0].textContent, todo.text);
  for (const file of ['page.js', 'row.js'])
    assert.doesNotMatch(readFileSync(new URL(`../public/${file}`, import.meta.url), 'utf8'), /innerHTML|outerHTML|insertAdjacentHTML|document\.write/);
});

test('Save sends the new text, Cancel and Remove do what they say', () => {
  const asked = [];
  const item = row(fakeDocument, todo, { save: (which, text) => asked.push([which.id, text]), remove: (which) => asked.push([which.id]) });
  press(item, 'Edit');
  assert.equal(item.children[0].value, todo.text);
  press(item, 'Cancel');
  assert.equal(item.children[0].textContent, todo.text);
  press(item, 'Edit');
  item.children[0].value = 'Buy bread';
  press(item, 'Save');
  press(row(fakeDocument, todo, { remove: (which) => asked.push([which.id]) }), 'Remove');
  assert.deepEqual(asked, [['1', 'Buy bread'], ['1']]);
});
