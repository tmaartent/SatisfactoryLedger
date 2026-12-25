// Opens a page of the running app as a phone on a slow connection; scripts/agent/slow-phone.sh runs it and says how.
import { chromium, devices } from '@playwright/test';
import { mkdirSync } from 'node:fs';
import { join } from 'node:path';

const [address, megabits, shots, tap] = process.argv.slice(2);
const uncompressedLimit = 100_000;
const quietMs = 3_000;
const longestMs = 180_000;
const rawId = /Persistent_Level:\S*|\b(?:Build|BP|Desc|Recipe)_\w+_C\b\S*/g;

const browser = await chromium.launch();
const page = await (await browser.newContext({ ...devices['Pixel 7'] })).newPage();
const network = await page.context().newCDPSession(page);
await network.send('Network.enable');
await network.send('Network.emulateNetworkConditions', {
  offline: false,
  latency: 40,
  downloadThroughput: (Number(megabits) * 1_000_000) / 8,
  uploadThroughput: (Number(megabits) * 1_000_000) / 8,
});

const started = Date.now();
let firstCall = null;
const calls = new Map();
let lastChange = started;
network.on('Network.requestWillBeSent', ({ requestId, request }) => {
  const { pathname, search } = new URL(request.url);
  if (!pathname.startsWith('/api/') || /\/catalog\/(icons|map-art)/.test(pathname)) return;
  firstCall ??= Date.now();
  calls.set(requestId, { path: pathname + search, size: 0 });
  lastChange = Date.now();
});
network.on('Network.responseReceived', ({ requestId, response }) => {
  const call = calls.get(requestId);
  if (!call) return;
  const headers = Object.entries(response.headers).map(([name, value]) => [
    name.toLowerCase(),
    value,
  ]);
  call.status = response.status;
  call.encoding = Object.fromEntries(headers)['content-encoding'];
});
network.on('Network.dataReceived', ({ requestId, dataLength }) => {
  const call = calls.get(requestId);
  if (call) call.size += dataLength;
});
const ended = (outcome) => (event) => {
  const call = calls.get(event.requestId);
  if (!call) return;
  Object.assign(call, {
    outcome,
    sent: event.encodedDataLength ?? 0,
    seconds: (Date.now() - firstCall) / 1000,
  });
  lastChange = Date.now();
};
network.on('Network.loadingFinished', ended('in'));
network.on('Network.loadingFailed', ended('failed'));

mkdirSync(shots, { recursive: true });
const problems = [];
const look = async (name) => {
  await page.screenshot({ path: join(shots, `${name}.png`) });
  const hasAColumnOfClassNames = new URL(page.url()).pathname === '/catalog';
  if (hasAColumnOfClassNames) return;
  const shown = await page.locator('body').innerText();
  for (const id of new Set(shown.match(rawId) ?? []))
    problems.push(`raw id on the page (${name}): ${id}`);
};

await page.goto(address, { waitUntil: 'commit' });
if (tap) {
  await page.getByRole('button', { name: tap }).first().click({ timeout: longestMs });
  await page.waitForTimeout(500);
  await look('tapped');
}
const loading = () => [...calls.values()].some((call) => !call.outcome);
while (
  (calls.size === 0 || loading() || Date.now() - lastChange < quietMs) &&
  Date.now() - started < longestMs
)
  await page.waitForTimeout(250);
await look('loaded');
await browser.close();

const kilobytes = (bytes) => `${Math.round(bytes / 1000)} kB`.padStart(10);
console.log(`${'sent'.padStart(10)}${'size'.padStart(10)}${'in after'.padStart(10)}  answer`);
for (const call of [...calls.values()].sort((a, b) => (b.sent ?? 0) - (a.sent ?? 0))) {
  const after = `${call.seconds?.toFixed(1) ?? '-'} s`.padStart(10);
  console.log(
    `${kilobytes(call.sent ?? 0)}${kilobytes(call.size)}${after}  ${call.status ?? '-'} ${call.path}`,
  );
  if (!call.outcome) problems.push(`still loading after ${longestMs / 1000} s: ${call.path}`);
  else if (call.size > uncompressedLimit && !call.encoding)
    problems.push(`not compressed: ${call.path}`);
}
if (calls.size === 0) problems.push('the page asked the API for nothing: is the path right?');
console.log(`screenshots in ${shots}`);
for (const problem of problems) console.log(`FAIL ${problem}`);
process.exit(problems.length ? 1 : 0);
