import assert from 'node:assert/strict';
import { after, before, test } from 'node:test';
import { createApp } from '../server.js';
import { startApp } from '../testing/app.js';

let app;
let ann;
let ben;
before(async () => {
  app = await startApp();
  ann = app.person();
  ben = app.person();
  await ann('POST', '/api/accounts', { email: 'ann@example.com', password: 'correct horse' });
  await ben('POST', '/api/accounts', { email: 'ben@example.com', password: 'battery staple' });
});
after(() => app.stop());

test('somebody adds, edits and removes a to-do', async () => {
  const added = await ann('POST', '/api/todos', { text: ' Buy milk ' });
  assert.equal(added.status, 201);
  const { id } = added.body;
  assert.deepEqual((await ann('GET', '/api/todos')).body, [{ id, text: 'Buy milk' }]);
  assert.equal((await ann('PUT', `/api/todos/${id}`, { text: 'Buy bread' })).status, 200);
  assert.deepEqual((await ann('GET', '/api/todos')).body, [{ id, text: 'Buy bread' }]);
  assert.equal((await ann('DELETE', `/api/todos/${id}`)).status, 200);
  assert.deepEqual((await ann('GET', '/api/todos')).body, []);
  assert.equal((await ann('DELETE', `/api/todos/${id}`)).status, 404);
});

test('nobody reads or changes the to-do of somebody else by its id', async () => {
  const { id } = (await ann('POST', '/api/todos', { text: 'Only for Ann' })).body;
  assert.deepEqual((await ben('GET', '/api/todos')).body, []);
  assert.equal((await ben('GET', `/api/todos/${id}`)).status, 404);
  const missing = await ben('PUT', '/api/todos/00000000-0000-0000-0000-000000000000', { text: 'Mine' });
  assert.deepEqual(await ben('PUT', `/api/todos/${id}`, { text: 'Mine' }), missing);
  assert.equal(missing.status, 404);
  assert.equal((await ben('DELETE', `/api/todos/${id}`)).status, 404);
  assert.deepEqual((await ann('GET', '/api/todos')).body, [{ id, text: 'Only for Ann' }]);
  await ann('DELETE', `/api/todos/${id}`);
});

test('without signing in there is no list', async () => {
  const stranger = app.person();
  assert.equal((await stranger('GET', '/api/todos')).status, 401);
  assert.equal((await stranger('POST', '/api/todos', { text: 'Hello' })).status, 401);
});

test('an empty to-do is refused, also as an edit', async () => {
  for (const text of ['', '   ', undefined, 7, 'x'.repeat(501)]) assert.equal((await ann('POST', '/api/todos', { text })).status, 400);
  const { id } = (await ann('POST', '/api/todos', { text: 'Stays' })).body;
  assert.equal((await ann('PUT', `/api/todos/${id}`, { text: ' ' })).status, 400);
  assert.deepEqual((await ann('GET', '/api/todos')).body, [{ id, text: 'Stays' }]);
  await ann('DELETE', `/api/todos/${id}`);
});

test('accounts and to-dos are there after a restart', async () => {
  const { id } = (await ann('POST', '/api/todos', { text: 'Survive' })).body;
  const again = createApp(app.file);
  await new Promise((resolve) => again.listen(0, '127.0.0.1', resolve));
  const url = `http://127.0.0.1:${again.address().port}`;
  const signedIn = await fetch(`${url}/api/session`, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ email: 'ann@example.com', password: 'correct horse' }) });
  const todos = await fetch(`${url}/api/todos`, { headers: { cookie: signedIn.headers.get('set-cookie').split(';')[0] } });
  assert.deepEqual(await todos.json(), [{ id, text: 'Survive' }]);
  again.closeAllConnections();
  await new Promise((resolve) => again.close(resolve));
});
