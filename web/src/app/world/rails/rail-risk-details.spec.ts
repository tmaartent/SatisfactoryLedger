import { TestBed } from '@angular/core/testing';

import { DesignRiskDetails } from '../risks/design-listing';
import { RailRiskDetails } from './rail-risk-details';
import { TrainRiskDetails } from './train-risk-details';

const aDeadEnd: DesignRiskDetails = {
  order: 'Stops trains',
  title: 'Dead end',
  summary: 'A track ends with no buffer stop.',
  place: 'Track end at 10, 20 m',
};

const aTailInTheJunction: TrainRiskDetails = {
  ...aDeadEnd,
  title: "Doesn't fit after a path signal",
  sticksOut: '12 m sticks out',
  trains: [
    { name: 'Coal Express', colour: '#ff0000', heldUp: false },
    { name: 'Ore Run', colour: '#00ff00', heldUp: true },
  ],
};

function render(details: DesignRiskDetails | TrainRiskDetails): HTMLElement {
  const fixture = TestBed.createComponent(RailRiskDetails);
  fixture.componentRef.setInput('details', details);
  fixture.detectChanges();
  return fixture.nativeElement;
}

describe('RailRiskDetails: a chosen rail risk, said one way in its tab and on the card', () => {
  it('says a rail design risk by its order, title, summary and place, with no trains', () => {
    const element = render(aDeadEnd);

    expect(element.querySelector('h3')?.textContent).toBe('Dead end');
    expect([...element.querySelectorAll('p')].map((p) => p.textContent?.trim())).toEqual([
      'Stops trains',
      'A track ends with no buffer stop.',
      'Track end at 10, 20 m',
    ]);
    expect(element.querySelector('[aria-label="Its trains"]')).toBeNull();
  });

  it('adds what sticks out and its trains, saying which are held up', () => {
    const element = render(aTailInTheJunction);

    expect(element.textContent).toContain('12 m sticks out');
    const trains = [...element.querySelectorAll('[aria-label="Its trains"] li')];
    expect(trains.map((train) => train.textContent?.replace(/\s+/g, ' ').trim())).toEqual([
      'Coal Express',
      'Ore Run held up',
    ]);
    expect(trains[0].querySelector<HTMLElement>('.swatch')?.style.background).toBe(
      'rgb(255, 0, 0)',
    );
  });
});
