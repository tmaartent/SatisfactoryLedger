export type SheetHeight = 'half' | 'full';

const leastSwipePixels = 40;

export function afterSwipe(height: SheetHeight, pixelsDown: number): SheetHeight | 'closed' {
  if (pixelsDown <= -leastSwipePixels) return 'full';
  if (pixelsDown >= leastSwipePixels) return height === 'full' ? 'half' : 'closed';
  return height === 'full' ? 'half' : 'full';
}
