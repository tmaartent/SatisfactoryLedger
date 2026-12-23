import { place } from './place';

describe("a risk's place", () => {
  it('names its site and where it is, in whole metres', () => {
    expect(place('Stretch', { x: 2830.4, y: -1896.2, z: 5 }, 'on no track')).toBe(
      'Stretch at 2,830, -1,896',
    );
  });

  it('says why a risk has no known place', () => {
    expect(place('Signal', null, 'on no track')).toBe('Signal, place not known (on no track)');
  });
});
