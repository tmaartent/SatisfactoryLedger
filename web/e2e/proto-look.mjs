// PROTOTYPE #535, throwaway: node e2e/proto-look.mjs <out folder> <"name|factoryId|variant|WxH">...
import { chromium } from '@playwright/test';
const [out, ...jobs] = process.argv.slice(2);
const snapshot = '01a2add2-cca4-7cc4-8847-b4e3df9aacc1';
const browser = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
const one = async (job) => {
  const [name, factory, variant, size = '1400x900'] = job.split('|');
  const [width, height] = size.split('x').map(Number);
  const page = await browser.newPage({ viewport: { width, height } });
  const errors = [];
  page.on('pageerror', (e) => errors.push(String(e).slice(0, 300)));
  page.on('console', (m) => m.type() === 'error' && errors.push(m.text().slice(0, 300)));
  const start = Date.now();
  try {
    await page.goto(`http://localhost:4200/snapshots/${snapshot}/area?factory=${factory}&variant=${variant}`);
    const tab = page.getByRole('tab', { name: 'Foundations' }).or(page.getByRole('button', { name: 'Foundations' })).first();
    await tab.click({ timeout: 40000 });
    await page.getByText(/pieces in/).waitFor({ timeout: 40000 });
    await page.waitForTimeout(1500);
    const text = await page.locator('app-area-page').innerText();
    const all = await page.locator('body').innerText();
    console.log(`== ${name} ${variant} ${Date.now() - start} ms\n${(all.match(/PROTOTYPE #535[\s\S]*/) ?? [text])[0].replace(/\n+/g, ' / ').slice(0, 2500)}`);
  } catch (e) { console.log(`== ${name} FAILED ${String(e).slice(0, 300)}`); }
  if (errors.length) console.log('errors', [...new Set(errors)].slice(0, 4));
  await page.screenshot({ path: `${out}/${name}-${variant}-${size}.png` });
  await page.close();
};
const queue = [...jobs];
await Promise.all([1, 2, 3].map(async () => { while (queue.length) await one(queue.shift()); }));
await browser.close();
