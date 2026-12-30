// Times a floor chosen on the map of a big world, for its largest factories with floors; scripts/agent/owner-drawing.sh runs it.
import { answer, bigWorldAt, foundations, inTheBrowser, median } from './big-world.mjs';

const settle = 1500;
const factories = JSON.parse(answer('factories'));
const byFloors = factories
  .filter(({ floors }) => floors.length > 2)
  .sort((one, other) => other.floors.length - one.floors.length);

await inTheBrowser(async (browser) => {
  console.log(`\n${''.padEnd(28)}work per press  longest frame  (medians over the floors)`);
  for (const { factoryId, name, floors } of byFloors.slice(0, 2)) {
    const { page, busy, letIn, look } = await bigWorldAt(
      browser,
      `map?factory=${factoryId}`,
      foundations,
      '.leaflet-overlay-pane > canvas',
      { factories },
    );
    letIn();
    await page.waitForTimeout(5000);
    await look(`map-${floors.length}-all`);
    const [used, longest] = [[], []];
    for (const { number } of floors) {
      await page.evaluate(() => (window.frames.length = 0));
      const before = await busy();
      await page.getByRole('button', { name: `Floor ${number},` }).click();
      await page.waitForTimeout(settle);
      used.push((await busy()) - before);
      longest.push(await page.evaluate(() => Math.max(...window.frames)));
      await look(`map-${floors.length}-floor-${number}`);
    }
    console.log(
      `${name}, ${floors.length} floors`.padEnd(28) +
        `${Math.round(median(used))} ms`.padStart(14) +
        `${Math.round(median(longest))} ms`.padStart(15),
    );
    await page.close();
  }
});
