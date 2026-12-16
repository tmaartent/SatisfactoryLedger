import { DesignRiskPosition } from '../../api/models/design-risk-position';

export function place(siteTitle: string, position: DesignRiskPosition | null): string {
  if (!position) return `${siteTitle}, place not known (on no track the save still holds)`;
  const at = (metres: number) => Math.round(metres).toLocaleString('en-US');
  return `${siteTitle} at ${at(position.x)}, ${at(position.y)}`;
}
