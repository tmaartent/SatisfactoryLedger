import { CatalogFoundationShape } from '../../api/models/catalog-foundation-shape';

export type AcrossTheBox = readonly [number, number];

export interface Corner {
  readonly a: number;
  readonly b: number;
  readonly top: number;
  readonly bottom: number;
}

export type Block = readonly Corner[];

export interface FoundationShape {
  readonly blocks: readonly Block[];
  readonly hollowRim?: readonly AcrossTheBox[];
}

type HeightAt = (a: number, b: number) => number;
type Plan = readonly (readonly AcrossTheBox[])[];

const StepsPerQuarterCircle = 8;
const StepsPerStairs = 16;

const quarterCircle = (around: AcrossTheBox, radius: number, from: number): AcrossTheBox[] =>
  Array.from({ length: StepsPerQuarterCircle + 1 }, (_, step) => {
    const angle = from + (step / StepsPerQuarterCircle) * (Math.PI / 2);
    return [around[0] + radius * Math.cos(angle), around[1] + radius * Math.sin(angle)];
  });

const nextTo = <T>(places: readonly T[]) =>
  places.slice(1).map((place, before): [T, T] => [places[before], place]);

const inOnePiece: Plan = [
  [
    [1, 1],
    [-1, 1],
    [-1, -1],
    [1, -1],
  ],
];

const foldedFromHighToLow: Plan = [
  [
    [1, 1],
    [-1, 1],
    [1, -1],
  ],
  [
    [-1, 1],
    [-1, -1],
    [1, -1],
  ],
];

const foldedThroughTheFoot: Plan = [
  [
    [1, 1],
    [-1, 1],
    [-1, -1],
  ],
  [
    [-1, -1],
    [1, -1],
    [1, 1],
  ],
];

const roundCorner: Plan = [[[-1, -1], ...quarterCircle([-1, -1], 2, 0)]];

const withoutARoundCornerRim: readonly AcrossTheBox[] = [
  [-1, 1],
  [-1, -1],
  [1, -1],
  ...quarterCircle([1, 1], 1, Math.PI).reverse(),
];

const withoutARoundCorner: Plan = nextTo([
  ...withoutARoundCornerRim.slice(2),
  withoutARoundCornerRim[0],
]).map(([from, to]) => [[-1, -1], from, to]);

const alongTheCurve = Array.from(
  { length: StepsPerQuarterCircle + 1 },
  (_, step) => 1 - Math.cos((step / StepsPerQuarterCircle) * (Math.PI / 2)),
);

const leftOfTheCurve = (along: number) =>
  1 - Math.sqrt(1 - (1 - Math.min(1, Math.max(0, along))) ** 2);

const ringAround = (corner: AcrossTheBox, from: number, radii: readonly number[]): Plan =>
  nextTo(radii).flatMap(([inner, outer]) => {
    const [near, far] = [inner, outer].map((radius) => quarterCircle(corner, radius, from));
    return nextTo(near).map(([start, end], step) => [
      ...(inner === 0 ? [corner] : [end, start]),
      far[step],
      far[step + 1],
    ]);
  });

const straightPipe: Plan = nextTo([-1, ...alongTheCurve]).map(([from, to]) => [
  [1, to],
  [-1, to],
  [-1, from],
  [1, from],
]);

const pipeAroundAPillar: Plan = [
  [[-1, -1], ...quarterCircle([-1, -1], 1, 0)],
  ...ringAround(
    [-1, -1],
    0,
    alongTheCurve.map((along) => 1 + along),
  ),
];

const pipeInAnInnerCorner: Plan = [
  ...withoutARoundCorner,
  ...ringAround([1, 1], Math.PI, alongTheCurve.map((along) => 1 - along).reverse()),
];

const alongAStraightPipe: HeightAt = (_, b) => leftOfTheCurve(b);
const aroundAPillar: HeightAt = (a, b) => leftOfTheCurve(Math.hypot(a + 1, b + 1) - 1);
const inAnInnerCorner: HeightAt = (a, b) => leftOfTheCurve(1 - Math.hypot(1 - a, 1 - b));

const flatOnTop: HeightAt = () => 1;
const flatUnderneath: HeightAt = () => -1;

const shaped = (
  plan: Plan,
  { top = flatOnTop, bottom = flatUnderneath }: { top?: HeightAt; bottom?: HeightAt } = {},
): FoundationShape => ({
  blocks: plan.map((block) =>
    block.map(([a, b]) => ({ a, b, top: top(a, b), bottom: bottom(a, b) })),
  ),
});

const standing = (plan: Plan, left: HeightAt) =>
  shaped(plan, { top: (a, b) => 2 * left(a, b) - 1 });

const hanging = (plan: Plan, left: HeightAt) =>
  shaped(plan, { bottom: (a, b) => 1 - 2 * left(a, b) });

const downTowardsX = shaped(inOnePiece, { top: (a) => -a });

const stepsDownTowardsX: FoundationShape = {
  blocks: Array.from({ length: StepsPerStairs }, (_, step): Block => {
    const from = (2 * step) / StepsPerStairs - 1;
    const to = from + 2 / StepsPerStairs;
    const top = -from;
    return [
      { a: to, b: 1, top, bottom: -1 },
      { a: from, b: 1, top, bottom: -1 },
      { a: from, b: -1, top, bottom: -1 },
      { a: to, b: -1, top, bottom: -1 },
    ];
  }),
};

export const foundationShapes: Record<CatalogFoundationShape, FoundationShape> = {
  flat: shaped(inOnePiece),
  ramp: downTowardsX,
  doubleRamp: downTowardsX,
  stairs: stepsDownTowardsX,
  upCornerRamp: shaped(foldedFromHighToLow, { top: (a, b) => Math.min(-a, b) }),
  downCornerRamp: shaped(foldedThroughTheFoot, { top: (a, b) => Math.max(a, b) }),
  invertedRamp: shaped(inOnePiece, { bottom: (a) => -a }),
  invertedUpCornerRamp: shaped(foldedThroughTheFoot, { bottom: (a, b) => Math.max(a, b) }),
  invertedDownCornerRamp: shaped(foldedFromHighToLow, { bottom: (a, b) => Math.min(-a, b) }),
  outerCornerExtension: shaped(roundCorner),
  innerCornerExtension: { ...shaped(withoutARoundCorner), hollowRim: withoutARoundCornerRim },
  quarterPipe: standing(straightPipe, alongAStraightPipe),
  innerCornerQuarterPipe: standing(pipeInAnInnerCorner, inAnInnerCorner),
  outerCornerQuarterPipe: standing(pipeAroundAPillar, aroundAPillar),
  invertedQuarterPipe: hanging(straightPipe, alongAStraightPipe),
  invertedInnerCornerQuarterPipe: hanging(pipeInAnInnerCorner, inAnInnerCorner),
  invertedOuterCornerQuarterPipe: hanging(pipeAroundAPillar, aroundAPillar),
};
