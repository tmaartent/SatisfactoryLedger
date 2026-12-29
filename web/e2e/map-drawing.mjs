// Times the map drawing a big world, with and without its foundations; scripts/agent/owner-drawing.sh runs it and says how.
import { chromium } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

const [base, folder, shots = ''] = process.argv.slice(2);
const answer = (name) => readFileSync(join(folder, `${name}.json`), 'utf8');
const [map, foundations] = [answer('map'), answer('foundations')];
const none = JSON.stringify({ ...JSON.parse(foundations), shapes: [], rotations: [], pieces: [] });
const { answers, pipes: id } = JSON.parse(
  readFileSync(new URL('./fixtures/api.json', import.meta.url), 'utf8'),
);

const squares = new Map();
for (const { x, y } of JSON.parse(foundations).pieces) {
  const square = `${Math.round(x / 20000)} ${Math.round(y / 20000)}`;
  squares.set(square, (squares.get(square) ?? 0) + 1);
}
const [[fullest]] = [...squares].sort(([, one], [, other]) => other - one);
const [busiestX, busiestY] = fullest.split(' ').map((step) => Number(step) * 200);

const median = (times) => times.sort((one, other) => one - other)[times.length >> 1];
const settle = 700;
const pans = 9;
const levels = 6;

async function timesOf(browser, held) {
  const page = await browser.newPage({ viewport: { width: 1600, height: 1000 } });
  const devtools = await page.context().newCDPSession(page);
  await devtools.send('Performance.enable');
  const busy = async () => {
    const { metrics } = await devtools.send('Performance.getMetrics');
    return metrics.find(({ name }) => name === 'TaskDuration').value * 1000;
  };
  let release;
  const released = new Promise((resolve) => (release = resolve));
  const json = (body) => ({ body, contentType: 'application/json' });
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
  await page.goto(`${base}/snapshots/${id}/map`);
  await page.locator('.leaflet-overlay-pane > canvas').waitFor();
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

  const lines = [];
  const time = async (name, steps, step) => {
    const [used, longest] = [[], []];
    for (let at = 0; at < steps; at++) {
      await page.evaluate(() => (window.frames.length = 0));
      const before = await busy();
      await step(at);
      used.push((await busy()) - before);
      longest.push(await page.evaluate(() => Math.max(...window.frames)));
    }
    lines.push([name, median(used), median(longest)]);
  };
  const box = await page.locator('.leaflet-container').boundingBox();
  const middle = { x: box.x + box.width / 2, y: box.y + box.height / 2 };
  const pan = async (at) => {
    const way = at % 2 ? -1 : 1;
    await page.mouse.move(middle.x, middle.y);
    await page.mouse.down();
    await page.mouse.move(middle.x + way * 250, middle.y + way * 150, { steps: 15 });
    await page.mouse.up();
    await page.waitForTimeout(settle);
  };
  const metresAt = async (x, y) => {
    await page.mouse.move(x, y);
    await page.waitForTimeout(100);
    const said = await page.locator('.pointer').textContent();
    return said.replaceAll('−', '-').split(',').map(parseFloat);
  };
  const toTheBusiest = async () => {
    const [here, further] = [
      await metresAt(middle.x, middle.y),
      await metresAt(middle.x + 100, middle.y),
    ];
    const pixelsPerMetre = 100 / (further[0] - here[0]);
    const [right, down] = [busiestX - here[0], busiestY - here[1]].map((m) => m * pixelsPerMetre);
    const from = { x: middle.x + right / 2, y: middle.y + down / 2 };
    await page.mouse.move(from.x, from.y);
    await page.mouse.down();
    await page.mouse.move(from.x - right, from.y - down, { steps: 15 });
    await page.waitForTimeout(200);
    await page.mouse.up();
    await page.waitForTimeout(settle);
  };
  const zoom = (way) => async () => {
    await page.getByRole('button', { name: `Zoom ${way}` }).click();
    await page.waitForTimeout(settle);
  };
  const look = (name) =>
    shots && held === foundations
      ? page.screenshot({ path: join(shots, `${name}.png`) })
      : undefined;

  await time('they arrive', 1, async () => {
    release();
    if (held === foundations) await page.locator('.leaflet-foundations-pane canvas').waitFor();
    await page.waitForTimeout(4000);
  });
  await look('from-afar');
  await time('pan, whole world', pans, pan);
  await toTheBusiest();
  await time('zoom in', levels, zoom('in'));
  await look('zoomed-in');
  await time('pan, zoomed in', pans, pan);
  await time('zoom out', levels, zoom('out'));
  await page.close();
  return lines;
}

const browser = await chromium.launch({
  channel: 'chromium',
  args: ['--enable-gpu', '--ignore-gpu-blocklist'],
});
await timesOf(browser, none);
const [without, withThem] = [await timesOf(browser, none), await timesOf(browser, foundations)];
await browser.close();
const cell = (value) => `${Math.round(value)} ms`.padStart(9);
console.log(`${''.padEnd(18)}    work per step       longest frame   (medians over the steps)`);
console.log(`${''.padEnd(18)}  without     with    without     with`);
without.forEach(([name, used, longest], at) => {
  const [, usedWith, longestWith] = withThem[at];
  console.log(
    name.padEnd(18) + cell(used) + cell(usedWith) + '  ' + cell(longest) + cell(longestWith),
  );
});
