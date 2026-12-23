import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { SeeIn3dLink } from '../area/see-in-3d';
import { ChosenRisk } from './chosen-risk';

function render(seeIn3d: SeeIn3dLink | null = null) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(ChosenRisk);
  fixture.componentRef.setInput('kind', 'rail design risk');
  fixture.componentRef.setInput('details', {
    order: 'Stops trains',
    title: 'Dead end',
    summary: 'A track ends with no buffer stop.',
    place: 'Track end at 10, 20 m',
  });
  fixture.componentRef.setInput('seeIn3d', seeIn3d);
  fixture.detectChanges();
  const element: HTMLElement = fixture.nativeElement;
  return { element, chosenRisk: fixture.componentInstance };
}

describe('ChosenRisk', () => {
  it('says the risk in a region named after what was chosen', () => {
    const { element } = render();

    const region = element.querySelector('section[aria-label="Chosen rail design risk"]');
    expect(region?.querySelector('h3')?.textContent).toBe('Dead end');
  });

  it('offers no See in 3D without a link', () => {
    expect(render().element.querySelector('a')).toBeNull();
  });

  it('links to the risk in 3D', () => {
    const { element } = render({ route: ['/snapshots', 's1', 'area'], query: { x0: '1' } });

    expect(element.querySelector('a')?.getAttribute('href')).toBe('/snapshots/s1/area?x0=1');
  });

  it('asks to let go of the risk on Clear', () => {
    const { element, chosenRisk } = render();
    const cleared = vi.fn();
    chosenRisk.cleared.subscribe(cleared);

    element.querySelector('button')?.click();

    expect(cleared).toHaveBeenCalledOnce();
  });
});
