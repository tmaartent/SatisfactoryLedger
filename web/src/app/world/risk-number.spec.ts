import { numberText } from './risk-number';

describe("a risk's number", () => {
  it('reads count first when it is a count, the name already in its number', () => {
    expect(numberText({ name: 'buffers before it', value: 3, unit: null })).toBe(
      '3 buffers before it',
    );
    expect(numberText({ name: 'branch without', value: 1, unit: null })).toBe('1 branch without');
  });

  it('reads name, value and unit when it is a measure, to one decimal', () => {
    expect(numberText({ name: 'gap', value: 2.46, unit: 'm' })).toBe('gap: 2.5 m');
    expect(numberText({ name: 'length', value: 1200, unit: 'm' })).toBe('length: 1,200 m');
  });
});
