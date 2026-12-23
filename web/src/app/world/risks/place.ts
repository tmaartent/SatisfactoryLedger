import { DesignRiskPosition } from '../../api/models/design-risk-position';

export function place(
  siteTitle: string,
  position: DesignRiskPosition | null,
  whyNotKnown: string,
): string {
  if (!position) return `${siteTitle}, place not known (${whyNotKnown})`;
  const at = (metres: number) => Math.round(metres).toLocaleString('en-US');
  return `${siteTitle} at ${at(position.x)}, ${at(position.y)}`;
}
