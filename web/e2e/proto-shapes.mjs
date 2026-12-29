// PROTOTYPE #535, throwaway: small areas where each drawn shape is common.
import { chromium } from '@playwright/test';
import { readFileSync } from 'node:fs';
const out = process.argv[2], id = '01a2add2-cca4-7cc4-8847-b4e3df9aacc1';
const { pieces } = JSON.parse(readFileSync(`public/prototype-foundations/${id}.json`));
const best = (want, half) => { const n = new Map(); for (const p of pieces) if (want.includes(p[9])) { const k = `${Math.round(p[0] / half)}:${Math.round(p[1] / half)}`; n.set(k, (n.get(k) ?? 0) + 1); } const [k, c] = [...n].sort((a, b) => b[1] - a[1])[0]; const [x, y] = k.split(':').map((v) => v * half); return { x, y, half, c }; };
const jobs = { round: { x: 311790, y: -208194, half: 2500 }, inverted: best([3, 4, 5], 2500), pipes: best([6, 7, 8], 2500), plastic: null };
const browser = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
await Promise.all(Object.entries(jobs).map(async ([name, a]) => {
  const page = await browser.newPage({ viewport: { width: 1300, height: 850 } }); page.on('pageerror', (e) => console.log(name, String(e).slice(0, 200)));
  const q = a ? `x0=${a.x - a.half}&y0=${a.y - a.half}&x1=${a.x + a.half}&y1=${a.y + a.half}` : 'factory=01a1cba8-4578-75bb-a657-cd1ab3b5a6f7';
  await page.goto(`http://localhost:4200/snapshots/${id}/area?${q}&variant=D`);
  await page.waitForFunction(() => window.foundationsPrototype?.slabs, null, { timeout: 45000 }); await page.waitForTimeout(2500);
  const c = await page.locator('.stage canvas').boundingBox(); await page.mouse.move(c.x + c.width / 2, c.y + c.height / 2);
  await page.mouse.down(); await page.mouse.move(c.x + c.width / 2, c.y + c.height / 2 - 130, { steps: 6 }); await page.mouse.up(); await page.waitForTimeout(700);
  await page.locator('.stage').screenshot({ path: `${out}/shape-${name}.png` }); console.log(name, q, a?.c ?? '');
}));
await browser.close();
