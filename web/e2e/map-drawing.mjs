// Times the map drawing a big world, with and without its foundations; scripts/agent/owner-drawing.sh runs it and says how.
import { bigWorldAt, busiest, foundations, inTheBrowser, median, none } from './big-world.mjs';

const [busiestX, busiestY] = busiest.map((centimetres) => centimetres / 100);
const settle = 700;
const pans = 9;
const levels = 6;

async function timesOf(browser, held) {
  const { page, busy, letIn, look } = await bigWorldAt(
    browser,
    'map',
    held,
    '.leaflet-overlay-pane > canvas',
  );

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

  await time('they arrive', 1, async () => {
    letIn();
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

let [without, withThem] = [];
await inTheBrowser(async (browser) => {
  await timesOf(browser, none);
  [without, withThem] = [await timesOf(browser, none), await timesOf(browser, foundations)];
});
const cell = (value) => `${Math.round(value)} ms`.padStart(9);
console.log(`${''.padEnd(18)}    work per step       longest frame   (medians over the steps)`);
console.log(`${''.padEnd(18)}  without     with    without     with`);
without.forEach(([name, used, longest], at) => {
  const [, usedWith, longestWith] = withThem[at];
  console.log(
    name.padEnd(18) + cell(used) + cell(usedWith) + '  ' + cell(longest) + cell(longestWith),
  );
});
