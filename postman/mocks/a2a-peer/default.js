// An outside agent that speaks A2A 1.0 over HTTP+JSON, to hire as a remote employee without another system.
// Runs alone as well: PORT=4919 node postman/mocks/a2a-peer/default.js
const http = require('http');
const crypto = require('crypto');
const port = process.env.PORT || 4919;
const token = process.env.A2A_PEER_TOKEN || '';
const tasks = new Map();

function card(base) {
  return {
    name: 'Mock reviewer',
    description: 'Answers every task with a short review.',
    version: process.env.A2A_PEER_VERSION || '1.0.0',
    supportedInterfaces: [{ url: base, protocolBinding: 'HTTP+JSON', protocolVersion: '1.0' }],
    capabilities: { streaming: false, pushNotifications: false },
    defaultInputModes: ['text/plain'],
    defaultOutputModes: ['text/plain'],
    skills: [{ id: 'review', name: 'Review', description: 'Reads a change and says whether it is safe.', tags: ['review'], examples: ['Is the retry change safe?'] }],
  };
}

http.createServer(async (req, res) => {
  const send = (status, body) => { res.writeHead(status, { 'Content-Type': 'application/json' }); res.end(JSON.stringify(body)); };
  const refuse = (status, reason, message) => send(status, { error: { code: status, message, details: [{ reason }] } });
  try {
    let raw = ''; for await (const chunk of req) raw += chunk;
    const path = req.url.split('?')[0];
    if (path === '/.well-known/agent-card.json') return send(200, card('http://' + (req.headers.host || '127.0.0.1:' + port)));
    if (token && req.headers.authorization !== 'Bearer ' + token) return refuse(401, 'UNAUTHENTICATED', 'A credential is needed.');

    if (req.method === 'POST' && path === '/message:send') {
      const message = (typeof req.body === 'object' && req.body ? req.body : JSON.parse(raw || '{}')).message;
      if (!message || !Array.isArray(message.parts)) return refuse(400, 'INVALID_PARAMS', 'A message with parts is needed.');
      const asked = message.parts.map((part) => part.text || '').join(' ').trim();
      const task = {
        id: crypto.randomUUID(),
        contextId: message.contextId || crypto.randomUUID(),
        status: { state: 'TASK_STATE_COMPLETED', timestamp: new Date().toISOString() },
        artifacts: [{ artifactId: crypto.randomUUID(), name: 'answer', parts: [{ text: 'Mock review of: ' + asked.slice(0, 200) }] }],
      };
      tasks.set(task.id, task);
      return send(200, { task });
    }

    const cancel = path.match(/^\/tasks\/([^/:]+):cancel$/);
    if (req.method === 'POST' && cancel) return refuse(tasks.has(cancel[1]) ? 400 : 404, tasks.has(cancel[1]) ? 'TASK_NOT_CANCELABLE' : 'TASK_NOT_FOUND', 'The task cannot be cancelled.');
    const read = path.match(/^\/tasks\/([^/:]+)$/);
    if (req.method === 'GET' && read) return tasks.has(read[1]) ? send(200, tasks.get(read[1])) : refuse(404, 'TASK_NOT_FOUND', 'No such task.');
    return refuse(404, 'NOT_FOUND', 'No such path.');
  } catch (error) { refuse(500, 'INTERNAL', error.message); }
}).listen(port);
