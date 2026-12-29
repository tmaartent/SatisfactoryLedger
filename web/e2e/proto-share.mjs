// PROTOTYPE #535, throwaway: per factory, floors at 60..95% as the page counts them (15 m margin), and each floor's own share.
import { chromium } from '@playwright/test';
const id = '01a2add2-cca4-7cc4-8847-b4e3df9aacc1';
const browser = await chromium.launch(); const page = await browser.newPage();
await page.goto(`http://localhost:4200/snapshots/${id}/area?factory=01a1cbee-339f-7e73-b7fd-e2a630154b6e&variant=A`);
await page.waitForFunction(() => window.foundationsPrototype?.slabs, null, { timeout: 45000 });
const rows = await page.evaluate(async (id) => {
  const { slabs, floorsOf } = window.foundationsPrototype; const queue = [...slabs.factories], rows = [];
  await Promise.all([1, 2, 3, 4].map(async () => { for (let f = queue.shift(); f; f = queue.shift()) {
    const a = await fetch(`/api/v1/world/snapshots/${id}/factory-preview`, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ machines: f.machines.map((m) => m.id) }) });
    if (!a.ok) { rows.push(`${f.name}: ${a.status}`); continue; }
    const on = new Set((await a.json()).connected), ms = slabs.machinesOf(f); if (!ms.length) continue;
    const span = (k) => [Math.min(...ms.map(k)) - 1500, Math.max(...ms.map(k)) + 1500];
    const [x0, x1] = span((m) => m.rect.x), [y0, y1] = span((m) => m.rect.y), [z0, z1] = span((m) => m.z);
    const run = (s) => floorsOf(slabs, f, on, { x0, x1, y0, y1, z0, z1 }, s, 400).floors.filter((x) => !x.roof);
    const show = (fl) => fl.map((x) => `${Math.round(x.top / 100)}m:${x.machines}m/${(x.why.match(/\d+%/) ?? ['top'])[0]}`).join(' ');
    const counts = [.6, .65, .7, .75, .8, .85, .9, .95].map((s) => run(s).length);
    rows.push(`${f.name} [${counts}]` + (new Set(counts).size > 1 ? `\n    60: ${show(run(.6))}\n    80: ${show(run(.8))}` : ''));
  } })); return rows; }, id);
console.log('counts at 60,65,70,75,80,85,90,95\n' + rows.sort().join('\n')); await browser.close();
