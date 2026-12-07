export interface Position {
  x: number;
  y: number;
  z: number;
}

export function classNameAsWords(className: string): string {
  return className
    .replace(/^(Build|Desc|Recipe|BP)_/, '')
    .replace(/_C$/, '')
    .replace(/_/g, ' ')
    .replace(/([a-z])([A-Z0-9])/g, '$1 $2')
    .replace(/([A-Z])([A-Z][a-z])/g, '$1 $2')
    .replace(/(\d)\s+(?=\d)/g, '$1')
    .replace(/Mk (\d)/g, 'Mk$1');
}

export function positionInMetres(position: Position | null | undefined): string {
  if (!position) return '—';
  const metres = (centimetres: number) => String(Math.round(centimetres / 100)).replace('-', '−');
  return `${metres(position.x)}, ${metres(position.y)}, ${metres(position.z)} m`;
}

export function percent(fraction: number): string {
  const whole = Math.round(fraction * 100);
  if (whole < 100 || fraction >= 1) return `${whole}%`;
  return `${Math.floor(fraction * 1000) / 10}%`;
}

export function megawatts(power: number): string {
  return `${power.toLocaleString('en-US', { maximumFractionDigits: 1 })} MW`;
}

export function perMinute(rate: number): string {
  return `${Number(rate.toFixed(2))}/min`;
}
