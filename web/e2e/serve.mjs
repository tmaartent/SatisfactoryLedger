// Serves the built app for the page tests: `node e2e/serve.mjs <folder> <port>`. A path without a file gets index.html,
// for the app's own router. The API's answers are recorded in the tests, so a call that reaches this server is a 404.
import { createReadStream, existsSync, statSync } from 'node:fs';
import { createServer } from 'node:http';
import { extname, join, resolve, sep } from 'node:path';

const root = resolve(process.argv[2]);
const port = Number(process.argv[3]);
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

createServer((request, response) => {
  const path = decodeURIComponent(new URL(request.url, 'http://localhost').pathname);
  const asked = join(root, path);
  const found = asked.startsWith(root + sep) && existsSync(asked) && statSync(asked).isFile();
  if (path.startsWith('/api/') || (!found && extname(path))) {
    response.writeHead(404).end();
    return;
  }
  const file = found ? asked : join(root, 'index.html');
  response.writeHead(200, { 'Content-Type': types[extname(file)] ?? 'application/octet-stream' });
  createReadStream(file).pipe(response);
}).listen(port, 'localhost');
