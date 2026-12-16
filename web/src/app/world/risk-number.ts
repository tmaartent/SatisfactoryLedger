import { DesignRiskNumber } from '../api/models/design-risk-number';

export function numberText(number: DesignRiskNumber): string {
  const value = number.value.toLocaleString('en-US', { maximumFractionDigits: 1 });
  return number.unit === null
    ? `${value} ${number.name}`
    : `${number.name}: ${value} ${number.unit}`;
}
