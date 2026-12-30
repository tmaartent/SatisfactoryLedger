// Times a factory's 3D view with all floors, and with every other middle floor hidden; scripts/agent/owner-drawing.sh runs it.
import { answer, bigWorldAt, foundations, inTheBrowser, median } from './big-world.mjs';

const turns = 5;
const factories = JSON.parse(answer('factories'));
const byMachines = factories
  .filter(({ floors }) => floors.length > 2)
  .sort((one, other) => other.machines.length - one.machines.length);
const mostFloors = [...byMachines].sort((one, other) => other.floors.length - one.floors.length);
const timed = new Set([byMachines[0], byMachines[1], mostFloors[0]]);

async function timesOf(browser, factory) {
  const connected = [...factory.machines.map(({ id }) => id), ...factory.ownLogistics];
  const { page, busy, letIn, look } = await bigWorldAt(
    browser,
    `area?x0=0&y0=0&x1=0&y1=0&factory=${factory.factoryId}`,
    foundations,
    '.stage canvas',
    {
      factories,
      'factory-preview': {
        connected,
        logistics: factory.ownLogistics,
        ...{ arriving: [], leaving: [], inputs: [], outputs: [], supplies: [] },
      },
    },
  );
  letIn();
  await page.waitForTimeout(4000);

  const forget = () => page.evaluate(() => (window.frames.length = window.drawCalls = 0));
  const box = await page.locator('.stage canvas').boundingBox();
  const middle = { x: box.x + box.width / 3, y: box.y + box.height / 2 };
  const turning = async () => {
    const [frames, long, calls] = [[], [], []];
    for (let turn = 0; turn < turns; turn++) {
      await page.mouse.move(middle.x, middle.y);
      await page.mouse.down();
      await forget();
      await page.mouse.move(middle.x + 200, middle.y, { steps: 30 });
      const [frame, longest, drawn] = await page.evaluate(() => [
        window.frames.reduce((sum, one) => sum + one, 0) / window.frames.length,
        Math.max(...window.frames),
        window.drawCalls / window.frames.length,
      ]);
      frames.push(frame);
      long.push(longest);
      calls.push(drawn);
      await page.mouse.up();
    }
    return [median(frames), median(long), median(calls)];
  };

  const all = await turning();
  const presses = [];
  for (let floor = 2; floor < factory.floors.length; floor += 2) {
    const before = await busy();
    await page.getByRole('button', { name: `Hide Floor ${floor}`, exact: true }).click();
    await page.waitForTimeout(500);
    presses.push((await busy()) - before);
  }
  await look(`floors-${factory.floors.length}`);
  const hidden = await turning();
  await page.close();
  return { all, hidden, press: median(presses) };
}

const names = ['a frame, turning', 'longest, turning', 'draw calls a frame'];
await inTheBrowser(async (browser) => {
  for (const factory of timed) {
    const { all, hidden, press } = await timesOf(browser, factory);
    const { name, floors, machines } = factory;
    console.log(`\n${name}, ${floors.length} floors, ${machines.length} machines`);
    console.log(`${''.padEnd(20)}all floors  middle ones hidden`);
    names.forEach((what, at) =>
      console.log(
        what.padEnd(20) + all[at].toFixed(1).padStart(10) + hidden[at].toFixed(1).padStart(20),
      ),
    );
    console.log(`work in the 0.5 s after a floor is hidden: ${Math.round(press)} ms`);
  }
});
