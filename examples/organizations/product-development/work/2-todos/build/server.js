import { readFile } from 'node:fs/promises';
import { createServer } from 'node:http';
import { openAccounts } from './accounts.js';
import { Refused } from './refused.js';
import { openStore } from './store.js';
import { openTodos } from './todos.js';

const MAX_BODY = 10_000;
const FILES = {
  '/': ['index.html', 'text/html; charset=utf-8'],
  '/page.js': ['page.js', 'text/javascript; charset=utf-8'],
  '/row.js': ['row.js', 'text/javascript; charset=utf-8'],
  '/style.css': ['style.css', 'text/css; charset=utf-8']
};

export function createApp(file) {
  const store = openStore(file);
  const accounts = openAccounts(store);
  const todos = openTodos(store);

  async function answer(request, response) {
    const path = request.url.split('?')[0];
    const session = /(?:^|; )session=([0-9a-f]+)/.exec(request.headers.cookie ?? '')?.[1];

    if (request.method === 'GET' && Object.hasOwn(FILES, path)) return sendFile(response, ...FILES[path]);
    switch (`${request.method} ${path}`) {
      case 'POST /api/accounts': {
        const { email, password } = await readBody(request);
        return sendSession(response, 201, await accounts.signUp(email, password));
      }
      case 'POST /api/session': {
        const { email, password } = await readBody(request);
        return sendSession(response, 200, await accounts.signIn(email, password));
      }
      case 'GET /api/session':
        return send(response, 200, { email: accounts.who(session).email });
      case 'DELETE /api/session':
        accounts.signOut(session);
        return sendSession(response, 200, '');
      case 'GET /api/todos':
        return send(response, 200, todos.list(accounts.who(session)));
      case 'POST /api/todos': {
        const person = accounts.who(session);
        return send(response, 201, todos.add(person, (await readBody(request)).text));
      }
    }

    const id = /^\/api\/todos\/([0-9a-f-]+)$/.exec(path)?.[1];
    if (id && request.method === 'PUT') {
      const person = accounts.who(session);
      return send(response, 200, todos.edit(person, id, (await readBody(request)).text));
    }
    if (id && request.method === 'DELETE') {
      todos.remove(accounts.who(session), id);
      return send(response, 200, {});
    }
    throw new Refused(404, 'There is nothing here.');
  }

  return createServer((request, response) => {
    answer(request, response).catch((error) => {
      if (!(error instanceof Refused)) console.error(error);
      send(response, error instanceof Refused ? error.status : 500, { error: error instanceof Refused ? error.message : 'Something went wrong.' });
    });
  });
}

// Another site can send a form, but not JSON, so only the page of this app gets through.
async function readBody(request) {
  if (!request.headers['content-type']?.startsWith('application/json')) throw new Refused(415, 'Send JSON.');
  const parts = [];
  let size = 0;
  for await (const part of request) {
    size += part.length;
    if (size <= MAX_BODY) parts.push(part);
  }
  if (size > MAX_BODY) throw new Refused(413, 'That is too long.');
  try {
    return Object(JSON.parse(Buffer.concat(parts).toString('utf8')));
  } catch {
    throw new Refused(400, 'That is not JSON.');
  }
}

function send(response, status, body, headers = {}) {
  response.writeHead(status, { 'content-type': 'application/json', 'cache-control': 'no-store', ...headers });
  response.end(JSON.stringify(body));
}

// The page itself cannot read the cookie, and another site cannot make the browser send it.
function sendSession(response, status, session) {
  const end = session === '' ? '; Max-Age=0' : '';
  send(response, status, {}, { 'set-cookie': `session=${session}; HttpOnly; SameSite=Strict; Path=/${end}` });
}

async function sendFile(response, name, type) {
  const content = await readFile(new URL(`./public/${name}`, import.meta.url));
  response.writeHead(200, { 'content-type': type, 'content-security-policy': "default-src 'self'", 'x-content-type-options': 'nosniff' });
  response.end(content);
}
