import { Locator, Page } from '@playwright/test';

const ColourTolerance = 12;

export interface Lit {
  count: number;
  inside: { x: number; y: number } | null;
  middle: { x: number; y: number } | null;
}

export async function lit(
  page: Page,
  colour: number[],
  mask: Locator[] = [],
  reach = 2,
  of = page.locator('.stage canvas'),
): Promise<Lit> {
  const shot = (await of.screenshot({ mask })).toString('base64');
  return page.evaluate(
    async ({ shot, colour: [red, green, blue], tolerance, reach }) => {
      const image = new Image();
      image.src = `data:image/png;base64,${shot}`;
      await image.decode();
      const canvas = Object.assign(document.createElement('canvas'), {
        width: image.width,
        height: image.height,
      });
      const context = canvas.getContext('2d')!;
      context.drawImage(image, 0, 0);
      const { data } = context.getImageData(0, 0, image.width, image.height);
      const litAt = (x: number, y: number) => {
        const at = (y * image.width + x) * 4;
        return (
          Math.max(
            Math.abs(data[at] - red),
            Math.abs(data[at + 1] - green),
            Math.abs(data[at + 2] - blue),
          ) <= tolerance
        );
      };
      let count = 0;
      const sum = { x: 0, y: 0 };
      let inside: { x: number; y: number } | null = null;
      for (let y = 0; y < image.height; y++)
        for (let x = 0; x < image.width; x++) {
          if (!litAt(x, y)) continue;
          count++;
          sum.x += x;
          sum.y += y;
          const steps = [-reach, 0, reach];
          const around = steps.flatMap((dy) => steps.map((dx) => [x + dx, y + dy]));
          if (
            !inside &&
            around.every(
              ([ax, ay]) => ax >= 0 && ay >= 0 && ax < image.width && ay < image.height,
            ) &&
            around.every(([ax, ay]) => litAt(ax, ay))
          )
            inside = { x: x / devicePixelRatio, y: y / devicePixelRatio };
        }
      const middle =
        count > 0
          ? { x: sum.x / count / devicePixelRatio, y: sum.y / count / devicePixelRatio }
          : null;
      return { count, inside, middle };
    },
    { shot, colour, tolerance: ColourTolerance, reach },
  );
}
