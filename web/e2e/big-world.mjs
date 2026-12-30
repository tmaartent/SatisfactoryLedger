// A page of the built app showing a big world whose map and foundations answers are files, the rest recorded; for
// map-drawing.mjs, scene-drawing.mjs and floors-drawing.mjs, which scripts/agent/owner-drawing.sh runs.
import { chromium } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const [base, folder, shots = ''] = process.argv.slice(2);
export const answer = (name) => readFileSync(join(folder, `${name}.json`), 'utf8');
const { answers, pipes: id } = JSON.parse(
  readFileSync(new URL('./fixtures/api.json', import.meta.url), 'utf8'),
);

export const map = answer('map');
export const foundations = answer('foundations');
export const none = JSON.stringify({
  ...JSON.parse(foundations),
  shapes: [],
  rotations: [],
  pieces: [],
});

export const inTheBrowser = async (run) => {
  const browser = await chromium.launch({
    channel: 'chromium',
    args: ['--enable-gpu', '--ignore-gpu-blocklist'],
  });
  await run(browser);
  await browser.close();
};

// Opens the page without its foundations; `letIn` answers them.
export async function bigWorldAt(browser, path, held, shown, more = {}) {
  const page = await browser.newPage({ viewport: { width: 1600, height: 1000 } });
  const devtools = await page.context().newCDPSession(page);
  await devtools.send('Performance.enable');
  const busy = async () => {
    const { metrics } = await devtools.send('Performance.getMetrics');
    return metrics.find(({ name }) => name === 'TaskDuration').value * 1000;
  };
  let letIn;
  const released = new Promise((resolve) => (letIn = resolve));
  const json = (body) => ({ body, contentType: 'application/json' });
  await page.addInitScript(() => {
    window.drawCalls = 0;
    for (const name of ['drawArrays', 'drawElements']) {
      const draw = WebGL2RenderingContext.prototype[name];
      WebGL2RenderingContext.prototype[name] = function (...how) {
        window.drawCalls++;
        return draw.apply(this, how);
      };
    }
  });
  await page.route('**/api/v1/**', (route) => {
    const { pathname, search } = new URL(route.request().url());
    const recorded = answers[`${route.request().method()} ${pathname}${search}`];
    return route.fulfill(recorded ? { json: recorded.body } : { status: 404, json: {} });
  });
  await page.route(`**/api/v1/world/snapshots/${id}/map`, (route) => route.fulfill(json(map)));
  await page.route(`**/api/v1/world/snapshots/${id}/foundations`, async (route) => {
    await released;
    await route.fulfill(json(held));
  });
  for (const [name, body] of Object.entries(more))
    await page.route(`**/api/v1/world/snapshots/${id}/${name}`, (route) =>
      route.fulfill(json(JSON.stringify(body))),
    );
  await page.goto(`${base}/snapshots/${id}/${path}`);
  await page.locator(shown).waitFor();
  await page.waitForTimeout(8000);
  await page.evaluate(() => {
    window.frames = [];
    let last = performance.now();
    const next = (now) => {
      window.frames.push(now - last);
      last = now;
      requestAnimationFrame(next);
    };
    requestAnimationFrame(next);
  });
  const look = (name) =>
    shots && held === foundations
      ? page.screenshot({ path: join(shots, `${name}.png`) })
      : undefined;
  return { page, busy, letIn, look };
}

const squares = new Map();
for (const { x, y } of JSON.parse(foundations).pieces) {
  const square = `${Math.round(x / 20000)} ${Math.round(y / 20000)}`;
  squares.set(square, (squares.get(square) ?? 0) + 1);
}
const [[fullest]] = [...squares].sort(([, one], [, other]) => other - one);
export const busiest = fullest.split(' ').map((step) => Number(step) * 20000);

export const median = (times) => times.sort((one, other) => one - other)[times.length >> 1];
