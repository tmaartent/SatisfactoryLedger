import { Page } from '@playwright/test';

import { FactoryPreview } from '../src/app/api/models/factory-preview';
import { FactoryTrace } from '../src/app/api/models/factory-trace';
import { FoundationsResponse } from '../src/app/api/models/foundations-response';
import { MapConveyor } from '../src/app/api/models/map-conveyor';
import { WorldMapResponse } from '../src/app/api/models/world-map-response';
import { factory, snapshot } from './api';
import { misfitsWithTheApi } from './contract';
import recorded from './fixtures/api.json' with { type: 'json' };
import { expect } from './test';

const GroundFloor = 4100;
const Side = 800;
const Thickness = 100;
const columns = [0, 1, 2, 3, 4, 5, 6, 7].map((column) => 249_200 + column * Side);
const rows = [0, 1, 2, 3, 4].map((row) => -199_600 + row * Side);

const inTheSnapshot = `/api/v1/world/snapshots/${snapshot}`;

const answers: Record<string, { body: unknown }> = recorded.answers;

function copyOf<T>(path: string): T {
  return JSON.parse(JSON.stringify(answers[`GET ${inTheSnapshot}${path}`].body));
}

export const onFloor = (id: string, floor: number) => (floor === 1 ? id : `${id}0${floor}`);

export interface HandMadeFactory {
  floors: number;
  metresApart: number;
  foundationsAside?: number;
}

function handMade({ floors, metresApart, foundationsAside = 0 }: HandMadeFactory) {
  const world = copyOf<WorldMapResponse>('/map');
  const foundations = copyOf<FoundationsResponse>('/foundations');
  const factories = copyOf<FactoryTrace[]>('/factories');
  const traced = factories.find(({ factoryId }) => factoryId === factory)!;
  const machines = world.machines.filter(({ id }) => traced.machines.some((one) => one.id === id));
  const own = new Set(traced.ownLogistics);
  const logistics = world.logistics.filter(({ id }) => own.has(id));
  const belts = world.conveyors.filter(
    ({ id, curve }) => own.has(id) && curve.every(({ location }) => location.z > GroundFloor),
  );
  const heightOf = (floor: number) => GroundFloor + (floor - 1) * metresApart * 100;

  const thin = foundations.shapes.push({ ...foundations.shapes[0], height: Thickness }) - 1;
  const asideOf = (floor: number) => (floor - 1) * foundationsAside * Side;
  const deckAt = (height: number, aside: number) => {
    const slab = foundations.slabTops.push(height) - 1;
    for (const x of columns)
      for (const y of rows)
        foundations.pieces.push({
          ...foundations.pieces[0],
          shape: thin,
          x: x + aside,
          y,
          z: height - Thickness / 2,
          slab,
        });
    return slab;
  };
  const groundSlab = foundations.slabTops.indexOf(GroundFloor);

  traced.floors = [];
  for (let floor = 1; floor <= floors; floor++) {
    const up = heightOf(floor) - GroundFloor;
    const aside = asideOf(floor);
    const raised = <
      T extends { id: string; position: WorldMapResponse['machines'][0]['position'] },
    >(
      building: T,
    ): T => ({
      ...building,
      id: onFloor(building.id, floor),
      position: {
        ...building.position,
        x: building.position.x + aside,
        z: building.position.z + up,
      },
    });
    if (floor > 1) {
      world.machines.push(...machines.map(raised));
      world.logistics.push(...logistics.map(raised));
      world.conveyors.push(
        ...belts.map((belt): MapConveyor => ({
          ...belt,
          id: onFloor(belt.id, floor),
          curve: belt.curve.map((point) => ({
            ...point,
            location: {
              ...point.location,
              x: point.location.x + aside,
              z: point.location.z + up,
            },
          })),
        })),
      );
      traced.machines.push(
        ...machines.map(({ id, className, recipe }) => ({
          id: onFloor(id, floor),
          className,
          recipe: recipe ?? null,
          owner: factory,
        })),
      );
      traced.ownLogistics.push(...[...logistics, ...belts].map(({ id }) => onFloor(id, floor)));
    }
    traced.floors.push({
      number: floor,
      height: heightOf(floor),
      underside: heightOf(floor) - (floor === 1 ? foundations.shapes[0].height : Thickness),
      slabs: [floor === 1 ? groundSlab : deckAt(heightOf(floor), aside)],
      buildings: [...machines, ...logistics].map(({ id }) => onFloor(id, floor)),
    });
  }
  const roof = heightOf(floors + 1);
  traced.roof = {
    height: roof,
    underside: roof - Thickness,
    slabs: [deckAt(roof, asideOf(floors))],
  };
  traced.slabs = [...traced.floors.slice(1).flatMap(({ slabs }) => slabs), ...traced.roof.slabs];

  const throughAllFloors: MapConveyor = {
    ...belts[0],
    id: 'Persistent_Level:PersistentLevel.Build_ConveyorLiftMk1_C_555',
    className: 'Build_ConveyorLiftMk1_C',
    looseEnds: 1,
    curve: [GroundFloor + 100, heightOf(floors) + 100].map((z) => ({
      location: { x: 252_000, y: -196_600, z },
      arriveTangent: { x: 0, y: 0, z: roof - GroundFloor },
      leaveTangent: { x: 0, y: 0, z: roof - GroundFloor },
    })),
  };
  world.conveyors.push(throughAllFloors);
  traced.ownLogistics.push(throughAllFloors.id);

  const preview: FactoryPreview = {
    arriving: [],
    leaving: [],
    inputs: [],
    outputs: [],
    supplies: [],
    logistics: traced.ownLogistics,
    connected: [...traced.machines.map(({ id }) => id), ...traced.ownLogistics],
  };
  return { world, foundations, factories, preview };
}

export async function answerWithFloors(page: Page, how: HandMadeFactory): Promise<void> {
  const { world, foundations, factories, preview } = handMade(how);
  const answer = async (method: string, path: string, body: unknown) => {
    const url = `${inTheSnapshot}${path}`;
    expect(misfitsWithTheApi(method, url, { status: 200, body }), `${method} ${path}`).toEqual([]);
    await page.route(`**${url}`, (route) =>
      route.request().method() === method ? route.fulfill({ json: body }) : route.fallback(),
    );
  };
  await answer('GET', '/map', world);
  await answer('GET', '/foundations', foundations);
  await answer('GET', '/factories', factories);
  await answer('POST', '/factory-preview', preview);
}
