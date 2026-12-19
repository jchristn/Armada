import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { after, before, test } from 'node:test';
import { startApp } from '../testing/app.js';

const ann = { email: 'ann@example.com', password: 'correct horse' };
let app;
before(async () => { app = await startApp(); });
after(() => app.stop());

test('somebody creates an account, signs out and signs in again', async () => {
  const browser = app.person();
  assert.equal((await browser('GET', '/api/session')).status, 401);
  assert.equal((await browser('POST', '/api/accounts', ann)).status, 201);
  assert.deepEqual((await browser('GET', '/api/session')).body, { email: ann.email });
  await browser('DELETE', '/api/session');
  assert.equal((await browser('GET', '/api/session')).status, 401);
  assert.equal((await browser('POST', '/api/session', { ...ann, email: ' Ann@Example.com ' })).status, 200);
  assert.equal((await browser('GET', '/api/session')).status, 200);
});

test('signing out ends the session, also for a copy of the cookie', async () => {
  const browser = app.person();
  const { cookie } = await browser('POST', '/api/session', ann);
  await browser('DELETE', '/api/session');
  const copied = await fetch(`${app.url}/api/session`, { headers: { cookie: cookie.split(';')[0] } });
  assert.equal(copied.status, 401);
});

test('the file holds no password, and the same password is stored differently for two people', async () => {
  await app.person()('POST', '/api/accounts', { ...ann, email: 'twin@example.com' });
  const text = readFileSync(app.file, 'utf8');
  assert.ok(!text.includes(ann.password));
  const [first, second] = JSON.parse(text).accounts;
  assert.notEqual(first.salt, second.salt);
  assert.notEqual(first.hash, second.hash);
});

test('the session is a random value in an HttpOnly, SameSite cookie', async () => {
  const first = (await app.person()('POST', '/api/session', ann)).cookie;
  const second = (await app.person()('POST', '/api/session', ann)).cookie;
  assert.match(first, /^session=[0-9a-f]{64}; HttpOnly; SameSite=Strict; Path=\/$/);
  assert.notEqual(first, second);
});

test('a wrong email and a wrong password get the same answer', async () => {
  const email = await app.person()('POST', '/api/session', { ...ann, email: 'nobody@example.com' });
  const password = await app.person()('POST', '/api/session', { ...ann, password: 'wrong horse' });
  assert.equal(email.status, 401);
  assert.deepEqual(email, password);
});

test('an account needs an email, a password of 8 characters, and an email nobody has', async () => {
  const browser = app.person();
  assert.equal((await browser('POST', '/api/accounts', { ...ann, email: 'ann' })).status, 400);
  assert.equal((await browser('POST', '/api/accounts', { email: 'new@example.com', password: 'short' })).status, 400);
  assert.equal((await browser('POST', '/api/accounts', { ...ann, email: 'ANN@example.com' })).status, 409);
});

test('a form of another site, a long text and broken JSON are refused', async () => {
  const post = (type, body) => fetch(`${app.url}/api/session`, { method: 'POST', headers: { 'content-type': type }, body });
  assert.equal((await post('text/plain', JSON.stringify(ann))).status, 415);
  assert.equal((await post('application/json', 'x'.repeat(20_000))).status, 413);
  assert.equal((await post('application/json', '{')).status, 400);
});

test('the page is served', async () => {
  for (const path of ['/', '/page.js', '/style.css']) assert.equal((await fetch(app.url + path)).status, 200);
  assert.equal((await fetch(`${app.url}/data.json`)).status, 404);
});
