import { place } from './place';

describe("a rail risk's place", () => {
  it('names its site and where it is, in whole metres', () => {
    expect(place('Stretch', { x: 2830.4, y: -1896.2, z: 5 })).toBe('Stretch at 2,830, -1,896');
  });

  it('says a risk on no track has no known place', () => {
    expect(place('Signal', null)).toBe(
      'Signal, place not known (on no track the save still holds)',
    );
  });
});
