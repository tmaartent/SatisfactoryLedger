// PROTOTYPE #535, throwaway: the lift by touch (swipe, tap, hold and drag, edge) and by mouse, and the round pillars.
import { chromium } from '@playwright/test';
const out = process.argv[2], S = 'http://localhost:4200/snapshots/01a2add2-cca4-7cc4-8847-b4e3df9aacc1/area';
const trigons = '01a1cbb0-3aef-7e4d-97be-2e439dd3d0d8', stators = '01a1ca7c-ef69-7563-bcc2-dc15ad93a566', plastic = '01a1cba8-4578-75bb-a657-cd1ab3b5a6f7';
const browser = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
const open = async (q, size, touch) => {
  const page = await (await browser.newContext({ viewport: size, hasTouch: touch, isMobile: touch, deviceScaleFactor: touch ? 2 : 1 })).newPage();
  page.on('pageerror', (e) => console.log('pageerror', String(e).slice(0, 300)));
  await page.goto(`${S}?${q}`); await page.waitForFunction(() => window.foundationsPrototype?.slabs, null, { timeout: 45000 }); await page.waitForTimeout(2500);
  return page;
};
const on = (page) => page.evaluate(() => { const l = document.querySelector('.stops'); return `scroll ${Math.round(l.scrollTop)}/${l.scrollHeight - l.clientHeight}, on: ${[...l.querySelectorAll('.on b')].map((b) => b.textContent).join(',')}`; });
const wide = { width: 1400, height: 900 }, phone = { width: 390, height: 844 };
const jobs = {
  touch: async () => {
    const page = await open(`factory=${trigons}&variant=D`, phone, true), cdp = await page.context().newCDPSession(page);
    const box = await page.locator('.stops').boundingBox(), x = box.x + box.width / 2, mid = box.y + box.height / 2;
    const t = (type, y) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x, y }] });
    console.log('T start', await on(page)); await page.screenshot({ path: `${out}/D-trigons-phone.png` });
    await t('touchStart', mid + 80); for (let i = 1; i <= 12; i++) { await t('touchMove', mid + 80 - i * 14); await page.waitForTimeout(16); } await t('touchEnd'); await page.waitForTimeout(900);
    console.log('T after swipe', await on(page));
    await t('touchStart', mid); await page.waitForTimeout(60); await t('touchEnd'); await page.waitForTimeout(300); console.log('T after tap', await on(page));
    const more = async (n) => { await page.locator(`[data-stop="${n - 1}"] .more`).tap(); await page.waitForTimeout(250); };
    await page.locator('[data-stop="11"] b').tap(); await page.waitForTimeout(200); console.log('T tap 12', await on(page));
    await more(16); console.log('T + on 16', await on(page));
    await more(14); console.log('T − on 14', await on(page)); await page.screenshot({ path: `${out}/D-trigons-phone-range.png` });
    await more(14); console.log('T + on 14', await on(page));
    await more(16); console.log('T − on 16', await on(page));
    await more(10); console.log('T + on 10', await on(page));
    const m = await page.locator('[data-stop="12"] .more').boundingBox(), mx = m.x + m.width / 2, my = m.y + m.height / 2, u = (type, y) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x: mx, y }] });
    await u('touchStart', my); for (let i = 1; i <= 10; i++) { await u('touchMove', my + i * 12); await page.waitForTimeout(16); } await u('touchEnd'); await page.waitForTimeout(900); console.log('T swipe starting on a button', await on(page));
    await page.getByRole('button', { name: 'All', exact: true }).tap(); await page.waitForTimeout(200); console.log('T all', await on(page));
  },
  mouse: async () => {
    const page = await open(`factory=${stators}&variant=D`, wide, false); console.log('M start', await on(page)); await page.screenshot({ path: `${out}/D-stators.png` });
    const at = async (n) => { const b = await page.locator(`[data-stop="${n}"]`).boundingBox(); return [b.x + b.width / 2, b.y + b.height / 2]; };
    await page.mouse.click(...await at(1)); await page.waitForTimeout(400); console.log('M click', await on(page)); await page.screenshot({ path: `${out}/D-stators-floor2.png` });
    await page.mouse.move(...await at(1)); await page.mouse.down(); await page.mouse.move(...await at(2)); await page.mouse.move(...await at(3)); await page.mouse.up(); await page.mouse.move(...await at(0)); console.log('M drag', await on(page)); await page.locator('[data-stop="2"] .more').click(); console.log('M − on 3', await on(page)); await page.waitForTimeout(400); await page.screenshot({ path: `${out}/D-stators-gap.png` });
  },
  plastic: async () => {
    const page = await open(`factory=${plastic}&variant=D`, wide, false); await page.screenshot({ path: `${out}/D-plastic.png` });
    const c = await page.locator('.stage canvas').boundingBox(); await page.mouse.move(c.x + c.width / 2, c.y + c.height / 2); for (let i = 0; i < 9; i++) { await page.mouse.wheel(0, -240); await page.waitForTimeout(80); }
    await page.waitForTimeout(600); await page.screenshot({ path: `${out}/D-plastic-near.png` });
  },
  area: async () => { const page = await open('x0=306740&y0=-200394&x1=327590&y1=-178294&variant=D', wide, false); await page.screenshot({ path: `${out}/D-area.png` }); console.log('area', await page.evaluate(() => document.body.innerText.match(/pieces in[^\n]*/)?.[0] ?? 'drawn')); },
};
await Promise.all(Object.entries(jobs).map(([n, j]) => j().catch((e) => console.log(n, 'FAILED', String(e).slice(0, 400)))));
await browser.close();
