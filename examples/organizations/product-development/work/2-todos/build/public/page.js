import { row } from './row.js';

const find = (id) => document.getElementById(id);

async function call(method, path, body) {
  const response = await fetch(path, { method, headers: { 'content-type': 'application/json' }, body: body && JSON.stringify(body) });
  const answer = await response.json();
  if (response.ok) return answer;
  throw Object.assign(new Error(answer.error), { status: response.status });
}

// Runs what a click asks for and shows what went wrong.
async function attempt(act) {
  find('message').textContent = '';
  try {
    await act();
  } catch (error) {
    if (error.status === 401) await show();
    find('message').textContent = error.message;
  }
}

function on(element, event, act) {
  element.addEventListener(event, (happened) => {
    happened.preventDefault();
    attempt(act);
  });
}

async function show() {
  let person = null;
  try {
    person = await call('GET', '/api/session');
  } catch (error) {
    if (error.status !== 401) throw error;
  }
  find('sign-in').hidden = person !== null;
  find('home').hidden = person === null;
  find('todos').replaceChildren();
  if (!person) return;
  find('who').textContent = person.email;
  await list();
}

async function list() {
  const todos = await call('GET', '/api/todos');
  find('todos').replaceChildren(...todos.map((todo) => row(document, todo, { save, remove })));
  find('empty').hidden = todos.length > 0;
}

const save = (todo, text) => attempt(async () => {
  await call('PUT', `/api/todos/${todo.id}`, { text });
  await list();
});

const remove = (todo) => attempt(async () => {
  await call('DELETE', `/api/todos/${todo.id}`);
  await list();
});

async function enter(path) {
  if (!find('sign-in').reportValidity()) return;
  await call('POST', path, { email: find('email').value, password: find('password').value });
  find('sign-in').reset();
  await show();
}

on(find('sign-in'), 'submit', () => enter('/api/session'));
on(find('sign-up'), 'click', () => enter('/api/accounts'));
on(find('sign-out'), 'click', async () => {
  await call('DELETE', '/api/session');
  await show();
});
on(find('add'), 'submit', async () => {
  await call('POST', '/api/todos', { text: find('text').value });
  find('add').reset();
  await list();
});

show().catch((error) => { find('message').textContent = error.message; });
