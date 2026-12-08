// Finds near-identical evidence screenshots, so a PR publishes one shot per view that looks different (skill
// page-evidence). It compares every pair of the given shots on each device; a pair whose shots differ by less than the
// limit (the share of pixels) on every device is a near-duplicate. Where evidence() was given the elements that show
// the feature, only their boxes are compared (each shot's, cut from both shots); otherwise the whole screen. Called by scripts/agent/pr-evidence.sh:
//
//   node e2e/evidence-alike.mjs <evidence dir> <limit %> <name>...   exit 1 and one line per near-duplicate pair
//   node e2e/evidence-alike.mjs --all <evidence dir> <name>...       every pair with its share, to calibrate the limit
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { join } from 'node:path';
import pixelmatch from 'pixelmatch';
import { PNG } from 'pngjs';

const args = process.argv.slice(2);
const all = args[0] === '--all';
const [dir, ...rest] = all ? args.slice(1) : args;
const limit = all ? Infinity : Number(rest.shift());
const names = rest;
if (!dir || Number.isNaN(limit) || names.length === 0) {
  console.error(
    'Usage: node e2e/evidence-alike.mjs <evidence dir> <limit %> <name>... | --all <evidence dir> <name>...',
  );
  process.exit(2);
}

/** The share of pixels that differ inside a box (in the shot's pixels), in %. */
function differsIn(a, b, box) {
  const x = Math.max(0, Math.floor(box.x));
  const y = Math.max(0, Math.floor(box.y));
  const width = Math.min(a.width, Math.ceil(box.x + box.width)) - x;
  const height = Math.min(a.height, Math.ceil(box.y + box.height)) - y;
  if (width <= 0 || height <= 0) return 0;
  const cut = (png) => {
    const data = Buffer.alloc(width * height * 4);
    for (let row = 0; row < height; row++)
      png.data.copy(
        data,
        row * width * 4,
        ((y + row) * png.width + x) * 4,
        ((y + row) * png.width + x + width) * 4,
      );
    return data;
  };
  return (
    (pixelmatch(cut(a), cut(b), null, width, height, { threshold: 0.1 }) / (width * height)) * 100
  );
}

/** The share of pixels that differ, in %: the most in any box that shows a feature, else the whole screen. */
function differs(a, b) {
  if (a.png.width !== b.png.width || a.png.height !== b.png.height) return 100;
  const boxes = [...a.boxes, ...b.boxes];
  if (boxes.length === 0)
    return differsIn(a.png, b.png, { x: 0, y: 0, width: a.png.width, height: a.png.height });
  return Math.max(...boxes.map((box) => differsIn(a.png, b.png, box)));
}

/** A shot with the boxes evidence() saved beside it, scaled to the shot's pixels. */
function shot(device, name) {
  const png = PNG.sync.read(readFileSync(join(dir, device, `${name}.png`)));
  const saved = join(dir, device, `${name}.json`);
  const { viewport, boxes } = existsSync(saved)
    ? JSON.parse(readFileSync(saved, 'utf8'))
    : { boxes: [] };
  const scale = viewport ? png.width / viewport.width : 1;
  return {
    name,
    png,
    boxes: boxes.map((box) => ({
      x: box.x * scale,
      y: box.y * scale,
      width: box.width * scale,
      height: box.height * scale,
    })),
  };
}

// Per pair, the most its shots differ on any device: a shot that shows something new on one device keeps its place.
const most = new Map();
for (const device of readdirSync(dir).sort()) {
  const shots = names
    .filter((name) => existsSync(join(dir, device, `${name}.png`)))
    .map((name) => shot(device, name));
  for (let i = 0; i < shots.length; i++) {
    for (let j = i + 1; j < shots.length; j++) {
      const pair = `${shots[i].name} ~ ${shots[j].name}`;
      most.set(pair, Math.max(most.get(pair) ?? 0, differs(shots[i], shots[j])));
    }
  }
}

const alike = [...most].filter(([, share]) => share < limit).sort(([, a], [, b]) => a - b);
for (const [pair, share] of alike)
  console.log(`${pair}: at most ${share.toFixed(1)}% of pixels differ on any device`);
process.exit(!all && alike.length > 0 ? 1 : 0);
