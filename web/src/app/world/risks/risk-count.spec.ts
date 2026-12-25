import { TestBed } from '@angular/core/testing';

import { RiskCount } from './risk-count';

describe('RiskCount', () => {
  const shownFor = (count: number): HTMLElement => {
    const fixture = TestBed.createComponent(RiskCount);
    fixture.componentRef.setInput('count', count);
    fixture.detectChanges();
    return fixture.nativeElement;
  };

  it.each([
    [0, '0 risks', true],
    [1, '1 risk', false],
    [3, '3 risks', false],
  ])('shows %i, reads as "%s" and stands out only with risks', (count, readAs, plain) => {
    const element = shownFor(count);

    expect(element.textContent?.trim()).toBe(`${count}`);
    expect(element.getAttribute('aria-label')).toBe(readAs);
    expect(element.classList.contains('none')).toBe(plain);
  });
});
