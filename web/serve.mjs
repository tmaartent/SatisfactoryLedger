// Serves a build of the app: `node serve.mjs [--proxy] [--host <address>] <folder> <port>`. A path without a file gets
// index.html, for the app's own router. With --proxy, /api goes on to the API and the Assistant, as proxy.conf.js says
// for the dev server too; without it, as in the page tests, where the answers are recorded, it is a 404.
import { createReadStream, existsSync, statSync } from 'node:fs';
import { createServer, request as httpRequest } from 'node:http';
import { request as httpsRequest } from 'node:https';
import { isIP } from 'node:net';
import { extname, join, resolve, sep } from 'node:path';
import { pipeline } from 'node:stream';
import { parseArgs } from 'node:util';

const { values, positionals } = parseArgs({
  options: {
    proxy: { type: 'boolean', default: false },
    host: { type: 'string', default: 'localhost' },
  },
  allowPositionals: true,
});
const root = resolve(positionals[0]);
const port = Number(positionals[1]);
const proxied = values.proxy ? Object.entries((await import('./proxy.conf.js')).default) : [];
const types = {
  '.css': 'text/css',
  '.html': 'text/html',
  '.ico': 'image/x-icon',
  '.js': 'text/javascript',
  '.json': 'application/json',
  '.png': 'image/png',
  '.svg': 'image/svg+xml',
  '.webmanifest': 'application/manifest+json',
  '.webp': 'image/webp',
  '.woff': 'font/woff',
  '.woff2': 'font/woff2',
};

// Against DNS rebinding, as the dev server does: a site elsewhere can point its own name at this machine. An address or
// localhost can't be such a name, and .ts.net is the owner's tailnet (ADR-0033).
const known = (host = '') => {
  const name = host.replace(/:\d+$/, '').replace(/^\[|\]$/g, '');
  return name === 'localhost' || name.endsWith('.ts.net') || isIP(name) !== 0;
};

// Null for a path that can't be read. Only a path: `//elsewhere/api` or a whole URL would name another server.
const pathOf = (url) => {
  try {
    const { pathname, search } = new URL(`http://localhost${url.startsWith('/') ? '' : '/'}${url}`);
    return { pathname, search, file: decodeURIComponent(pathname) };
  } catch {
    return null;
  }
};

const passOn = (request, response, path, { target, secure }) => {
  const to = new URL(target);
  to.pathname = path.pathname;
  to.search = path.search;
  const send = to.protocol === 'https:' ? httpsRequest : httpRequest;
  const onward = send(
    to,
    {
      method: request.method,
      headers: { ...request.headers, host: to.host },
      ...(to.protocol === 'https:' && { rejectUnauthorized: secure }),
    },
    (answer) => {
      response.writeHead(answer.statusCode, answer.headers);
      answer.pipe(response);
      answer.on('error', () => response.destroy());
    },
  );
  onward.on('error', () => {
    if (response.headersSent) response.destroy();
    else response.writeHead(502).end();
  });
  response.on('close', () => onward.destroy());
  request.pipe(onward);
};

createServer((request, response) => {
  if (!known(request.headers.host)) {
    response.writeHead(403).end();
    return;
  }
  const path = pathOf(request.url);
  if (!path) {
    response.writeHead(400).end();
    return;
  }
  const { pathname } = path;
  const service = proxied.find(([prefix]) => pathname.startsWith(prefix));
  if (service) {
    passOn(request, response, path, service[1]);
    return;
  }
  const asked = join(root, path.file);
  const found = asked.startsWith(root + sep) && existsSync(asked) && statSync(asked).isFile();
  const file = found ? asked : join(root, 'index.html');
  if (pathname.startsWith('/api/') || (!found && extname(pathname)) || !existsSync(file)) {
    response.writeHead(404).end();
    return;
  }
  response.writeHead(200, {
    'Content-Type': types[extname(file)] ?? 'application/octet-stream',
    'Cache-Control': 'no-cache',
  });
  pipeline(createReadStream(file), response, () => {});
}).listen(port, values.host);
