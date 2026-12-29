import { chromium } from '@playwright/test';
const browser = await chromium.launch();
const page = await browser.newPage({ viewport: { width: 1400, height: 900 } });
await page.goto('http://localhost:4200/snapshots/01a2add2-cca4-7cc4-8847-b4e3df9aacc1/area?factory=01a1ca76-281e-7333-9f0e-1e0ec46bc980&variant=A');
const high = page.getByLabel('Highest floor shown'), low = page.getByLabel('Lowest floor shown');
await high.waitFor({ timeout: 45000 }); await page.waitForTimeout(1500);
const say = async (w) => console.log(w, await low.evaluate((e) => [e.min, e.max, e.value]), await high.evaluate((e) => [e.min, e.max, e.value]), await page.locator('.cut.floors span').first().innerText());
await say('start'); await low.focus(); await page.keyboard.press('ArrowRight'); await page.keyboard.press('ArrowRight'); await say('low +2');
await high.focus(); for (let i = 0; i < 6; i++) { await page.keyboard.press('ArrowLeft'); await say('high -1'); }
const s = await page.locator('.cut.floors mat-slider').boundingBox();
await page.mouse.move(s.x + s.width * 0.42, s.y + s.height / 2); await page.mouse.down(); await page.mouse.move(s.x + s.width * 0.8, s.y + s.height / 2, { steps: 5 }); await page.mouse.up(); await say('mouse drag');
await browser.close();
