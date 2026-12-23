import {
  designListing,
  DesignReport,
  DesignRisk,
  DesignRiskFamily,
  designRiskDetails,
} from './design-listing';
import { RiskKind } from './risk-kind';

type Order = 'stops' | 'slows';
interface PathRisk extends DesignRisk {
  readonly kind: 'gap' | 'steep' | 'narrow';
}

const family: DesignRiskFamily<PathRisk, Order> = {
  orderTitles: { stops: 'Stops trucks', slows: 'Slows trucks' },
  colours: { gap: 'red', steep: 'orange', narrow: 'grey' },
  named: 'path risks',
  noneText: 'No path risks.',
  unusedText: (count) => `${count} on unused paths`,
  placeOf: (risk) => `Path ${risk.sitsAt}`,
  concernsOf: () => null,
};

const kind = (
  kind: PathRisk['kind'],
  title: string,
  order: Order,
): RiskKind<PathRisk['kind'], Order> => ({
  kind,
  title,
  summary: `${title}, explained.`,
  source: 'Satisfactory Wiki',
  sourceUrl: 'https://satisfactory.wiki.gg',
  order,
  count: 0,
  notCheckedBecause: null,
});
const risk = (kind: PathRisk['kind'], sitsAt: string, unused = false): PathRisk => ({
  kind,
  sitsAt,
  unused,
  numbers: [],
});
const used = risk('gap', 'north');
const lonely = risk('gap', 'lonely', true);
const narrow = risk('narrow', 'south');
const report: DesignReport<PathRisk, Order> = {
  risks: [used, lonely, narrow],
  kinds: [
    kind('gap', 'Gap', 'stops'),
    kind('steep', 'Steep', 'stops'),
    kind('narrow', 'Narrow', 'slows'),
  ],
  notCheckedBecause: null,
};

describe('the design listing of any family', () => {
  it('leaves the unused risks out, and counts them', () => {
    const listing = designListing(family, report, false);

    expect(listing.listed).toEqual([used, narrow]);
    expect(listing.unused).toBe(1);
  });

  it('lists the unused risks too when asked for, still counting them', () => {
    const listing = designListing(family, report, true);

    expect(listing.listed).toEqual([used, lonely, narrow]);
    expect(listing.unused).toBe(1);
  });

  it('groups the kinds under their order, in the order the report gives them, each with its listed risks', () => {
    const listing = designListing(family, report, false);

    expect(
      listing.orders.map((order) => ({
        title: order.title,
        kinds: order.kinds.map((group) => `${group.kind.title}: ${group.risks.length}`),
      })),
    ).toEqual([
      { title: 'Stops trucks', kinds: ['Gap: 1', 'Steep: 0'] },
      { title: 'Slows trucks', kinds: ['Narrow: 1'] },
    ]);
  });

  it("says a risk by its order, its kind's texts and its place", () => {
    expect(designRiskDetails(family, report, narrow)).toEqual({
      order: 'Slows trucks',
      title: 'Narrow',
      summary: 'Narrow, explained.',
      place: 'Path south',
    });
  });
});
