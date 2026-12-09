import { CurvePointDocument } from '../../api/models/curve-point-document';
import { NeedlessPartResponse } from '../../api/models/needless-part-response';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { FootprintDocument } from '../../api/models/footprint-document';
import { VolumeDocument } from '../../api/models/volume-document';
import {
  Area,
  areaAround,
  areaBetween,
  attachmentArrows,
  buildingBoxes,
  curveInArea,
  inArea,
  partsStandingIn,
  sampleCurve3d,
  toScene,
  tubeColour,
  volumeCorners,
} from './area-model';

const volume = (patch: Partial<VolumeDocument> = {}): VolumeDocument => ({
  minX: -400,
  minY: -500,
  minZ: 0,
  maxX: 400,
  maxY: 500,
  maxZ: 1000,
  rotationX: 0,
  rotationY: 0,
  rotationZ: 0,
  rotationW: 1,
  offsetX: 0,
  offsetY: 0,
  offsetZ: 0,
  ...patch,
});

const round = (points: { x: number; y: number; z: number }[]) =>
  points.map((p) => [Math.round(p.x), Math.round(p.y), Math.round(p.z)]);

describe('area model', () => {
  describe('the area of a rectangle drawn on the map', () => {
    it('is the same whichever corner the drawing starts from', () => {
      expect(areaBetween({ x: 500, y: -200, z: 0 }, { x: -100, y: 300, z: 0 })).toEqual({
        x0: -100,
        y0: -200,
        x1: 500,
        y1: 300,
      });
    });

    const area: Area = { x0: 0, y0: 0, x1: 1000, y1: 1000 };

    it('holds what stands inside it, at any height', () => {
      expect([
        inArea({ x: 500, y: 500, z: 99999 }, area),
        inArea({ x: 1500, y: 500, z: 0 }, area),
      ]).toEqual([true, false]);
    });

    it('holds a design risk whose piece stands inside it, its position given in metres (BR-A24)', () => {
      const risk = (x: number): DesignRiskResponse => ({
        kind: 'feedPipeBelowTheInput',
        piece: `pipe at ${x} m`,
        position: { x, y: 5, z: 0 },
        machines: [],
        unconnected: false,
        numbers: [],
        placement: null,
      });

      expect(partsStandingIn([risk(5), risk(15)], area).map((one) => one.piece)).toEqual([
        'pipe at 5 m',
      ]);
    });

    it('holds a needless part by the same rule (BR-A25)', () => {
      const part = (x: number): NeedlessPartResponse => ({
        kind: 'pumpThatLiftsNothing',
        piece: `pump at ${x} m`,
        position: { x, y: 5, z: 0 },
        machines: [],
        unconnected: false,
        numbers: [],
      });

      expect(partsStandingIn([part(5), part(15)], area).map((one) => one.piece)).toEqual([
        'pump at 5 m',
      ]);
    });

    it('holds a belt when any of its points lies inside', () => {
      const point = (x: number): CurvePointDocument => ({
        location: { x, y: 500, z: 0 },
        arriveTangent: { x: 1, y: 0, z: 0 },
        leaveTangent: { x: 1, y: 0, z: 0 },
      });

      expect([
        curveInArea([point(-500), point(500)], area),
        curveInArea([point(-900), point(-500)], area),
      ]).toEqual([true, false]);
    });
  });

  describe("the area around a factory's machines", () => {
    it('reaches a margin past the outermost ones on every side, below and above too', () => {
      expect(
        areaAround(
          [
            { x: 0, y: 500, z: 0 },
            { x: 1000, y: -500, z: 800 },
          ],
          100,
        ),
      ).toEqual({ x0: -100, y0: -600, x1: 1100, y1: 600, z0: -100, z1: 900 });
    });

    const factoryArea: Area = { x0: 0, y0: 0, x1: 1000, y1: 1000, z0: 0, z1: 1000 };

    it('leaves out what stands above or below it, such as a factory on the floor above', () => {
      expect([
        inArea({ x: 500, y: 500, z: 500 }, factoryArea),
        inArea({ x: 500, y: 500, z: 3000 }, factoryArea),
        inArea({ x: 500, y: 500, z: -10 }, factoryArea),
      ]).toEqual([true, false, false]);
    });

    it('holds a belt only when one of its points lies inside, height included', () => {
      const point = (z: number): CurvePointDocument => ({
        location: { x: 500, y: 500, z },
        arriveTangent: { x: 1, y: 0, z: 0 },
        leaveTangent: { x: 1, y: 0, z: 0 },
      });

      expect([
        curveInArea([point(2000), point(500)], factoryArea),
        curveInArea([point(2000), point(3000)], factoryArea),
      ]).toEqual([true, false]);
    });

    it('is nothing when none of its machines are in the snapshot', () => {
      expect(areaAround([], 100)).toBeNull();
    });
  });

  describe("a building's boxes in 3D", () => {
    it('takes a box as the game file has it when it is neither turned nor moved', () => {
      const corners = volumeCorners(volume());

      expect(round([corners[0], corners[7]])).toEqual([
        [-400, -500, 0],
        [400, 500, 1000],
      ]);
    });

    it('turns a box by its quaternion, then moves it by its offset', () => {
      const quarter = Math.SQRT1_2;
      const corners = volumeCorners(
        volume({ rotationZ: quarter, rotationW: quarter, offsetZ: 100 }),
      );

      expect(round([corners[0]])).toEqual([[500, -400, 100]]);
    });

    const footprint = (volumes: VolumeDocument[] | null): FootprintDocument => ({
      id: 'Build_ConstructorMk1_C',
      minX: -400,
      minY: -500,
      maxX: 400,
      maxY: 500,
      volumes,
    });

    it('turns a building by its yaw and places it where it stands', () => {
      const [box] = buildingBoxes(
        { className: 'Build_ConstructorMk1_C', position: { x: 10000, y: 0, z: 500 }, yaw: 90 },
        new Map([['Build_ConstructorMk1_C', footprint([volume()])]]),
      );

      expect(round([box[0]])).toEqual([[10500, -400, 500]]);
    });

    it('raises the flat footprint to 4 metres for a snapshot without volumes', () => {
      const [box] = buildingBoxes(
        { className: 'Build_ConstructorMk1_C', position: { x: 0, y: 0, z: 0 }, yaw: 0 },
        new Map([['Build_ConstructorMk1_C', footprint(null)]]),
      );

      expect(round([box[0], box[7]])).toEqual([
        [-400, -500, 0],
        [400, 500, 400],
      ]);
    });

    it('draws a 2 metre cube for a building without a footprint, such as a lift', () => {
      const [box] = buildingBoxes(
        { className: 'Build_ConveyorLiftMk1_C', position: { x: 0, y: 0, z: 0 }, yaw: 0 },
        new Map(),
      );

      expect(round([box[0], box[7]])).toEqual([
        [-100, -100, 0],
        [100, 100, 200],
      ]);
    });
  });

  it('puts game positions in a scene in metres, height up, around the middle of the area', () => {
    expect(toScene({ x: 1500, y: 2500, z: 300 }, { x: 1000, y: 2000 })).toEqual([5, 3, 5]);
  });

  it('samples a belt along its curve, heights included', () => {
    const points = sampleCurve3d([
      {
        location: { x: 0, y: 0, z: 0 },
        arriveTangent: { x: 0, y: 0, z: 0 },
        leaveTangent: { x: 1000, y: 0, z: 1000 },
      },
      {
        location: { x: 1000, y: 0, z: 1000 },
        arriveTangent: { x: 1000, y: 0, z: 1000 },
        leaveTangent: { x: 0, y: 0, z: 0 },
      },
    ]);

    expect(round([points[0], points[points.length - 1]])).toEqual([
      [0, 0, 0],
      [1000, 0, 1000],
    ]);
  });

  describe('the colour of a belt, lift or pipe in 3D (BR-A12, BR-A22)', () => {
    const belt = { id: 'belt', kind: 'belt' as const, looseEnds: 0 };

    it("is its kind's, when nothing is wrong with it", () => {
      expect([
        tubeColour(belt, new Set()),
        tubeColour({ ...belt, kind: 'pipe' }, new Set()),
      ]).toEqual(['#90a4ae', '#4dd0e1']);
    });

    it('is red for a bottleneck', () => {
      expect(tubeColour(belt, new Set(['belt']))).toBe('#ef5350');
    });

    it('is red for one with an end connected to nothing (asked 2026-11-23)', () => {
      expect(tubeColour({ ...belt, looseEnds: 1 }, new Set())).toBe('#ef5350');
    });

    it('is orange for a pipe short of head lift (BR-A22)', () => {
      expect(
        tubeColour(
          { ...belt, kind: 'pipe', headLift: { status: 'shortOfHeadLift', metres: 2 } },
          new Set(),
        ),
      ).toBe('#ffa726');
    });

    it("is a pipe's for a pipe near the limit, which its design risk marks", () => {
      expect(
        tubeColour(
          { ...belt, kind: 'pipe', headLift: { status: 'nearTheLimit', metres: 0.6 } },
          new Set(),
        ),
      ).toBe('#4dd0e1');
    });

    it("is a pipe's for a pipe within head lift", () => {
      expect(
        tubeColour(
          { ...belt, kind: 'pipe', headLift: { status: 'withinHeadLift', metres: 2 } },
          new Set(),
        ),
      ).toBe('#4dd0e1');
    });
  });

  describe("a splitter's or merger's ways in and out, as built (asked 2026-11-26)", () => {
    const belt = (from: [number, number], to: [number, number]) => {
      const along = { x: Math.sign(to[0] - from[0]), y: Math.sign(to[1] - from[1]), z: 0 };
      return {
        curve: [
          {
            location: { x: from[0], y: from[1], z: 100 },
            arriveTangent: along,
            leaveTangent: along,
          },
          { location: { x: to[0], y: to[1], z: 100 }, arriveTangent: along, leaveTangent: along },
        ],
      };
    };
    const splitter = { x: 0, y: 0, z: 100 };

    it('takes in a belt that ends at it, the arrow on the belt just outside it, pointing the way the belt runs', () => {
      expect(attachmentArrows(splitter, [belt([-2000, 0], [-100, 0])])).toEqual([
        { at: { x: -250, y: 0, z: 100 }, along: { x: 1, y: 0 }, way: 'in' },
      ]);
    });

    it('sends out on a belt that starts at it', () => {
      expect(attachmentArrows(splitter, [belt([0, 100], [0, 2000])])).toEqual([
        { at: { x: 0, y: 250, z: 100 }, along: { x: 0, y: 1 }, way: 'out' },
      ]);
    });

    it('leaves out a belt that only passes near it', () => {
      expect(attachmentArrows(splitter, [belt([-2000, 1000], [2000, 1000])])).toEqual([]);
    });

    it('leaves out a belt on another floor, above it', () => {
      const above = belt([-2000, 0], [-100, 0]);
      above.curve.forEach((point) => (point.location.z = 1100));
      expect(attachmentArrows(splitter, [above])).toEqual([]);
    });
  });
});
