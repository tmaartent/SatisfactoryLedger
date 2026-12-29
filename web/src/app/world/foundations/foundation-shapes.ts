import { CatalogFoundationShape } from '../../api/models/catalog-foundation-shape';

export type AcrossTheBox = readonly [number, number];

export interface FoundationShape {
  readonly rim: readonly AcrossTheBox[];
  readonly hollow: boolean;
  readonly flatTop: boolean;
  top(a: number, b: number): number;
  bottom(a: number, b: number): number;
}

const StepsPerQuarterCircle = 8;

const quarterCircle = (around: AcrossTheBox, radius: number, from: number): AcrossTheBox[] =>
  Array.from({ length: StepsPerQuarterCircle + 1 }, (_, step) => {
    const angle = from + (step / StepsPerQuarterCircle) * (Math.PI / 2);
    return [around[0] + radius * Math.cos(angle), around[1] + radius * Math.sin(angle)];
  });

const wholeBox: readonly AcrossTheBox[] = [
  [1, 1],
  [-1, 1],
  [-1, -1],
  [1, -1],
];

const roundCorner: readonly AcrossTheBox[] = [[-1, -1], ...quarterCircle([-1, -1], 2, 0)];

const withoutARoundCorner: readonly AcrossTheBox[] = [
  [-1, 1],
  [-1, -1],
  [1, -1],
  ...quarterCircle([1, 1], 1, Math.PI).reverse(),
];

const flat: FoundationShape = {
  rim: wholeBox,
  hollow: false,
  flatTop: true,
  top: () => 1,
  bottom: () => -1,
};

const sloped = (top: FoundationShape['top']): FoundationShape => ({ ...flat, flatTop: false, top });

const slopedUnderneath = (bottom: FoundationShape['bottom']): FoundationShape => ({
  ...flat,
  bottom,
});

const downTowardsX = sloped((a) => -a);
const boxAroundAQuarterPipe: FoundationShape = { ...flat, flatTop: false };
const roundQuarterPipe: FoundationShape = { ...boxAroundAQuarterPipe, rim: roundCorner };

export const foundationShapes: Record<CatalogFoundationShape, FoundationShape> = {
  flat,
  ramp: downTowardsX,
  doubleRamp: downTowardsX,
  stairs: downTowardsX,
  upCornerRamp: sloped((a, b) => Math.min(-a, b)),
  downCornerRamp: sloped((a, b) => Math.max(a, b)),
  invertedRamp: slopedUnderneath((a) => -a),
  invertedUpCornerRamp: slopedUnderneath((a, b) => Math.max(a, b)),
  invertedDownCornerRamp: slopedUnderneath((a, b) => Math.min(-a, b)),
  outerCornerExtension: { ...flat, rim: roundCorner },
  innerCornerExtension: { ...flat, rim: withoutARoundCorner, hollow: true },
  quarterPipe: boxAroundAQuarterPipe,
  innerCornerQuarterPipe: boxAroundAQuarterPipe,
  outerCornerQuarterPipe: roundQuarterPipe,
  invertedQuarterPipe: boxAroundAQuarterPipe,
  invertedInnerCornerQuarterPipe: boxAroundAQuarterPipe,
  invertedOuterCornerQuarterPipe: roundQuarterPipe,
};
