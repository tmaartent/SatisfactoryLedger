// PROTOTYPE #535, throwaway: the floors of every factory, at several thresholds.
import { chromium } from '@playwright/test';
const id = '01a2add2-cca4-7cc4-8847-b4e3df9aacc1';
const browser = await chromium.launch();
const page = await browser.newPage();
await page.goto(`http://localhost:4200/snapshots/${id}/area?factory=01a1cbee-339f-7e73-b7fd-e2a630154b6e&variant=A`);
await page.waitForFunction(() => window.foundationsPrototype?.slabs, null, { timeout: 45000 });
const rows = await page.evaluate(async (id) => {
  const { slabs, floorsOf } = window.foundationsPrototype;
  const queue = [...slabs.factories], rows = [];
  await Promise.all([1, 2, 3, 4].map(async () => {
    for (let f = queue.shift(); f; f = queue.shift()) {
      const answer = await fetch(`/api/v1/world/snapshots/${id}/factory-preview`, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ machines: f.machines.map((m) => m.id) }) });
      if (!answer.ok) { rows.push(`${f.name}: preview ${answer.status}`); continue; }
      const on = new Set((await answer.json()).connected);
      const ms = slabs.machinesOf(f);
      if (!ms.length) continue;
      const span = (k) => [Math.min(...ms.map(k)) - 2500, Math.max(...ms.map(k)) + 2500];
      const [x0, x1] = span((m) => m.rect.x), [y0, y1] = span((m) => m.rect.y), [z0, z1] = span((m) => m.z);
      const run = (share, apart) => floorsOf(slabs, f, on, { x0, x1, y0, y1, z0, z1 }, share, apart);
      const n = (r) => r.floors.filter((x) => !x.roof).length;
      const base = run(0.6, 400);
      const subs = [...slabs.bySlab.keys()].map((s) => base.roleOf(s)).filter((r) => r.startsWith('subfloor')).map((r) => r.match(/\d+/)[0]);
      rows.push(`${f.name}: ${ms.length} machines, floors ${n(base)}${base.floors.at(-1)?.roof ? '+roof' : ''} | at 50% ${n(run(0.5, 400))}, 70% ${n(run(0.7, 400))}, 80% ${n(run(0.8, 400))} | 3 m ${n(run(0.6, 300))}, 6 m ${n(run(0.6, 600))}, 8 m ${n(run(0.6, 800))} | subfloors ${subs.length}${subs.length ? ` (${Math.min(...subs)}-${Math.max(...subs)}%)` : ''} | gaps ${[...new Set(base.floors.filter((x) => !x.roof).map((x, i, a) => i ? Math.round((x.top - a[i - 1].top) / 100) : null).filter(Boolean))].join(',')} | machines ${base.floors.map((x) => x.machines).join(',')}`);
    }
  }));
  return rows;
}, id);
console.log(rows.sort().join('\n'));
await browser.close();
