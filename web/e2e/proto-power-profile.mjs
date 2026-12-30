// PROTOTYPE #565, throwaway: where the main thread's time goes per variant.
import { chromium } from '@playwright/test';
const b = await chromium.launch({ args: ['--use-angle=d3d11', '--enable-gpu'] });
const variant = process.argv[2];
const page = await (await b.newContext({ viewport: { width: 1500, height: 950 } })).newPage();
const cdp = await page.context().newCDPSession(page);
await cdp.send('Profiler.enable'); await cdp.send('Profiler.setSamplingInterval', { interval: 2000 }); await cdp.send('Profiler.start');
await page.goto(`http://localhost:4201/snapshots/01a2c753-7047-73d3-b511-f7fec9dd0681/map?variant=${variant}`);
await new Promise((r) => setTimeout(r, 16000));
const { profile } = await cdp.send('Profiler.stop');
const self = new Map(); const dt = profile.timeDeltas; const names = new Map(profile.nodes.map((n) => [n.id, `${n.callFrame.functionName || '?'} ${n.callFrame.url.split('/').pop().slice(0, 30)}:${n.callFrame.lineNumber}`]));
profile.samples.forEach((s, i) => self.set(names.get(s), (self.get(names.get(s)) ?? 0) + dt[i] / 1000));
console.log(variant, [...self].sort((a, b) => b[1] - a[1]).slice(0, 12).map(([n, ms]) => `${Math.round(ms)}ms ${n}`).join('\n  '));
await b.close();
