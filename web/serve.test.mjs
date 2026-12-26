import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import { mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { createServer, request } from 'node:http';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { after, before, test } from 'node:test';
import { fileURLToPath } from 'node:url';

const folder = mkdtempSync(join(tmpdir(), 'serve-'));
writeFileSync(join(folder, 'index.html'), 'the app');
writeFileSync(join(folder, 'main.js'), 'the script');

const listening = (server) =>
  new Promise((done) => server.listen(0, '127.0.0.1', () => done(server.address().port)));

const aService = (name) =>
  createServer((asked, answer) => {
    if (asked.url.endsWith('/endless')) {
      answer.write('first part');
      return;
    }
    let size = 0;
    asked.on('data', (part) => (size += part.length));
    asked.on('end', () =>
      answer.writeHead(201).end(`${name} ${asked.method} ${asked.url} ${size}`),
    );
  });

const api = aService('api');
const assistant = aService('assistant');
const servers = [];
let withProxy;
let withoutProxy;

const ask = (port, path, { method = 'GET', host = 'localhost', body } = {}) =>
  new Promise((done, failed) => {
    const asking = request(
      { host: '127.0.0.1', port, path, method, headers: { host } },
      (answer) => {
        let text = '';
        answer.on('data', (part) => (text += part));
        answer.on('end', () => done({ status: answer.statusCode, text }));
      },
    );
    asking.on('error', failed);
    asking.end(body);
  });

const serve = async (env, ...options) => {
  const probe = createServer();
  const port = await listening(probe);
  await new Promise((done) => probe.close(done));
  const script = fileURLToPath(new URL('serve.mjs', import.meta.url));
  servers.push(
    spawn(process.execPath, [script, ...options, '--host', '127.0.0.1', folder, String(port)], {
      env: { ...process.env, ...env },
      stdio: 'inherit',
    }),
  );
  for (let attempt = 0; attempt < 100; attempt++) {
    if (await ask(port, '/').catch(() => null)) return port;
    await new Promise((done) => setTimeout(done, 100));
  }
  throw new Error('serve.mjs did not start');
};

before(async () => {
  const at = async (server) => `http://127.0.0.1:${await listening(server)}`;
  withProxy = await serve(
    { services__api__https__0: await at(api), services__assistant__https__0: await at(assistant) },
    '--proxy',
  );
  withoutProxy = await serve({});
});

after(() => {
  servers.forEach((server) => server.kill());
  for (const service of [api, assistant]) {
    service.closeAllConnections();
    service.close();
  }
  rmSync(folder, { recursive: true });
});

test('a file is served, and a page of the app gets index.html', async () => {
  assert.deepEqual(await ask(withProxy, '/main.js'), { status: 200, text: 'the script' });
  assert.deepEqual(await ask(withProxy, '/world/map?at=1'), { status: 200, text: 'the app' });
  assert.equal((await ask(withProxy, '/gone.js')).status, 404);
});

test('a path outside the folder is not served', async () => {
  assert.notEqual((await ask(withProxy, '/..%2f..%2fpackage.json')).status, 200);
});

test('the API and the Assistant each get their calls, with the body', async () => {
  const body = Buffer.alloc(3_000_000);
  assert.deepEqual(await ask(withProxy, '/api/v1/saves?a=1', { method: 'POST', body }), {
    status: 201,
    text: 'api POST /api/v1/saves?a=1 3000000',
  });
  assert.equal(
    (await ask(withProxy, '/api/v1/assistant/x')).text,
    'assistant GET /api/v1/assistant/x 0',
  );
});

test('a streamed answer comes in while the API is still writing it', async () => {
  const first = await new Promise((done, failed) => {
    const path = '/api/v1/endless';
    const asking = request({ host: '127.0.0.1', port: withProxy, path }, (answer) =>
      answer.once('data', (part) => {
        done(String(part));
        asking.destroy();
      }),
    );
    asking.on('error', failed);
    asking.end();
  });
  assert.equal(first, 'first part');
});

test('a call never goes to another server than the API or the Assistant', async () => {
  const elsewhere = aService('elsewhere');
  const port = await listening(elsewhere);
  for (const path of [`//127.0.0.1:${port}/api/x`, `http://127.0.0.1:${port}/api/x`])
    assert.doesNotMatch((await ask(withProxy, path)).text, /elsewhere/, path);
  elsewhere.close();
});

test('a malformed path is refused, and the server goes on', async () => {
  assert.equal((await ask(withProxy, '/%')).status, 400);
  assert.notEqual((await ask(withProxy, '//')).status, 500);
  assert.equal((await ask(withProxy, '/')).status, 200);
});

test('without the proxy an API call is a 404', async () => {
  assert.equal((await ask(withoutProxy, '/api/v1/saves')).status, 404);
});

test('only an address, localhost and the tailnet are known hosts', async () => {
  for (const host of ['localhost:4200', '192.168.1.5:4200', '[::1]:4200', 'pc.some.ts.net:8080'])
    assert.equal((await ask(withProxy, '/', { host })).status, 200, host);
  assert.equal((await ask(withProxy, '/', { host: 'elsewhere.example' })).status, 403);
});
