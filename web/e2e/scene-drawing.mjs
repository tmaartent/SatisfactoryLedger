// Times the 3D view of large areas of a big world, with and without foundations; scripts/agent/owner-drawing.sh runs it.
import { bigWorldAt, busiest, foundations, inTheBrowser, median, none } from './big-world.mjs';

const [x, y] = busiest;
const turns = 5;

async function timesOf(browser, metresAcross, held) {
  const half = metresAcross * 50;
  const { page, busy, letIn, look } = await bigWorldAt(
    browser,
    `area?x0=${x - half}&y0=${y - half}&x1=${x + half}&y1=${y + half}`,
    held,
    '.stage canvas',
  );
  const longest = () => page.evaluate(() => Math.max(...window.frames));
  const forget = () => page.evaluate(() => (window.frames.length = window.drawCalls = 0));
  await forget();
  const before = await busy();
  letIn();
  await page.waitForTimeout(4000);
  const [arriving, arrivalFrame] = [(await busy()) - before, await longest()];
  await look(`scene-${metresAcross}`);

  const [frames, long, calls] = [[], [], []];
  const box = await page.locator('.stage canvas').boundingBox();
  const middle = { x: box.x + box.width / 2, y: box.y + box.height / 2 };
  for (let turn = 0; turn < turns; turn++) {
    await page.mouse.move(middle.x, middle.y);
    await page.mouse.down();
    await forget();
    await page.mouse.move(middle.x + 200, middle.y, { steps: 30 });
    const [frame, drawn] = await page.evaluate(() => [
      window.frames.reduce((sum, one) => sum + one, 0) / window.frames.length,
      window.drawCalls / window.frames.length,
    ]);
    frames.push(frame);
    calls.push(drawn);
    long.push(await longest());
    await page.mouse.up();
  }
  await page.close();
  return [arriving, arrivalFrame, median(frames), median(long), median(calls)];
}

const names = [
  'work, first 4 s',
  'longest frame then',
  'a frame, turning',
  'longest, turning',
  'draw calls a frame',
];
await inTheBrowser(async (browser) => {
  await timesOf(browser, 100, foundations);
  for (const across of [400, 800]) {
    const without = await timesOf(browser, across, none);
    const withThem = await timesOf(browser, across, foundations);
    console.log(`\n${`3D, ${across} m across`.padEnd(20)}  without     with`);
    names.forEach((name, at) => {
      const cell = (value) => `${Math.round(value)}`.padStart(9);
      console.log(name.padEnd(20) + cell(without[at]) + cell(withThem[at]));
    });
  }
});
