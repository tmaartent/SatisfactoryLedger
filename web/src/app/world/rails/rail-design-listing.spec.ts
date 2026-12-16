import { RailRiskKindResponseOfRailDesignRiskKindAndRailDesignRiskOrder as RailDesignRiskKindResponse } from '../../api/models/rail-risk-kind-response-of-rail-design-risk-kind-and-rail-design-risk-order';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { railDesignListing } from './rail-design-listing';

const deadEnd: RailDesignRiskKindResponse = {
  kind: 'deadEnd',
  title: 'A dead end',
  summary: 'A track end joined to nothing.',
  source: 'Satisfactory Wiki, Buffer Stop',
  sourceUrl: 'https://satisfactory.wiki.gg/wiki/Buffer_Stop',
  order: 'stopsTrains',
  count: 2,
};
const notJoined: RailDesignRiskKindResponse = {
  ...deadEnd,
  kind: 'trackEndsNotJoined',
  title: 'Track ends not joined',
  count: 0,
};
const deadEndStation: RailDesignRiskKindResponse = {
  ...deadEnd,
  kind: 'deadEndStation',
  title: 'Dead-end station',
  order: 'canLockOrCollide',
  count: 1,
};
const risk = (more: Partial<RailDesignRiskResponse>): RailDesignRiskResponse => ({
  kind: 'deadEnd',
  site: 'trackEnd',
  sitsAt: 'side',
  tracks: ['side'],
  signalsInError: [],
  position: { x: 120, y: -8, z: 0 },
  numbers: [],
  unused: false,
  trains: [],
  signals: [],
  ...more,
});
const used = risk({});
const lonely = risk({ sitsAt: 'lonely', tracks: ['lonely'], unused: true });
const station = risk({ kind: 'deadEndStation', site: 'station', sitsAt: 'copper hill' });
const report: RailDesignRisksResponse = {
  risks: [used, lonely, station],
  kinds: [deadEnd, notJoined, deadEndStation],
  notCheckedBecause: null,
};

describe('the Rail design listing (BR-A26)', () => {
  it('lists the risks on used rail networks only, and counts the unused ones it leaves out', () => {
    const listing = railDesignListing(report, false);

    expect(listing.listed).toEqual([used, station]);
    expect(listing.unused).toBe(1);
  });

  it('lists the risks on unused rail networks too when asked for, still counting them', () => {
    const listing = railDesignListing(report, true);

    expect(listing.listed).toEqual([used, lonely, station]);
    expect(listing.unused).toBe(1);
  });

  it('groups the kinds under their order, in the order the report gives them, each with its listed risks', () => {
    const listing = railDesignListing(report, false);

    expect(
      listing.orders.map((order) => ({
        title: order.title,
        kinds: order.kinds.map((group) => `${group.kind.title}: ${group.risks.length}`),
      })),
    ).toEqual([
      { title: 'Stops trains', kinds: ['A dead end: 1', 'Track ends not joined: 0'] },
      { title: 'Can lock or collide', kinds: ['Dead-end station: 1'] },
    ]);
  });
});
