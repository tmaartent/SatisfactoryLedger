import { RiskKind } from './risk-kind';
import { risksFirst } from './risks-first';

const kind = (name: string): RiskKind => ({
  kind: name,
  title: name,
  summary: '',
  source: '',
  sourceUrl: '',
  order: '',
  count: 0,
  notCheckedBecause: null,
});

const kinds = [kind('stops'), kind('locks'), kind('delays')];

const row = (name: string, risks: string[] = [], error: string | null = null) => ({
  name,
  risks: risks.map((kind) => ({ kind })),
  error,
});

const namesOf = (rows: ReturnType<typeof row>[]) => risksFirst(rows, kinds).map(({ name }) => name);

describe('risksFirst: the order of the trains, vehicles and drones on their tabs', () => {
  it('puts one risk that stops a train above several that only delay it, and the rows without a risk last', () => {
    expect(
      namesOf([row('A'), row('B', ['delays', 'delays', 'delays']), row('C', ['stops'])]),
    ).toEqual(['C', 'B', 'A']);
  });

  it('goes by the first risk in the order of the kinds', () => {
    expect(namesOf([row('A', ['locks']), row('B', ['stops', 'delays'])])).toEqual(['B', 'A']);
  });

  it('orders the rows with the same kind of first risk by name, and so the rows without a risk', () => {
    expect(
      namesOf([row('D'), row('C'), row('B', ['locks', 'delays']), row('A', ['locks'])]),
    ).toEqual(['A', 'B', 'C', 'D']);
  });

  it('puts a row without a name last of its group', () => {
    expect(namesOf([row(''), row('B'), row('', ['stops']), row('A', ['stops'])])).toEqual([
      'A',
      '',
      'B',
      '',
    ]);
  });

  it('puts a saved error without a risk below every risk and above the other rows', () => {
    expect(
      namesOf([
        row('A'),
        row('C', [], 'Out of fuel'),
        row('B', [], 'Not on path'),
        row('E', ['delays']),
        row('D', ['delays'], 'Out of fuel'),
      ]),
    ).toEqual(['D', 'E', 'B', 'C', 'A']);
  });
});
