import assert from 'node:assert/strict';
import { test } from 'node:test';
import { row } from '../public/row.js';
import { fakeDocument, press } from '../testing/fake-document.js';

test('Enter saves an edit, other keys do not', () => {
  const saved = [];
  const item = row(fakeDocument, { id: '1', text: 'Buy milk' }, { save: (todo, text) => saved.push(text) });
  press(item, 'Edit');
  const input = item.children[0];
  input.value = 'Buy bread';
  input.fire('keydown', { key: 'd' });
  input.fire('keydown', { key: 'Enter', isComposing: true });
  assert.deepEqual(saved, []);
  input.fire('keydown', { key: 'Enter' });
  assert.deepEqual(saved, ['Buy bread']);
});
