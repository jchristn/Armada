import { mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createApp } from '../server.js';

// The app on a free port with a file of its own.
export async function startApp() {
  const folder = mkdtempSync(join(tmpdir(), 'todo-'));
  const file = join(folder, 'data.json');
  const server = createApp(file);
  await new Promise((resolve) => server.listen(0, '127.0.0.1', resolve));
  const url = `http://127.0.0.1:${server.address().port}`;
  return {
    url,
    file,
    person: () => person(url),
    async stop() {
      server.closeAllConnections();
      await new Promise((resolve) => server.close(resolve));
      rmSync(folder, { recursive: true });
    }
  };
}

// A browser of one person: it keeps its cookie.
function person(url) {
  let cookie = '';
  return async (method, path, body) => {
    const response = await fetch(url + path, { method, headers: { cookie, 'content-type': 'application/json' }, body: body && JSON.stringify(body) });
    const set = response.headers.get('set-cookie');
    if (set) cookie = set.split(';')[0];
    return { status: response.status, body: await response.json(), cookie: set };
  };
}
