import { TestBed } from '@angular/core/testing';

import { DesignRiskDetails } from './design-listing';
import { RiskDetails, ShownRisk } from './risk-details';

const aDeadEnd: DesignRiskDetails = {
  order: 'Stops trains',
  title: 'Dead end',
  summary: 'A track ends with no buffer stop.',
  place: 'Track end at 10, 20 m',
};

const aTailInTheJunction: ShownRisk = {
  ...aDeadEnd,
  title: "Doesn't fit after a path signal",
  sticksOut: '12 m sticks out',
  concerned: {
    label: 'Its trains',
    those: [
      { name: 'Coal Express', colour: '#ff0000', heldUp: false },
      { name: 'Ore Run', colour: '#00ff00', heldUp: true },
    ],
  },
};

function render(details: ShownRisk): HTMLElement {
  const fixture = TestBed.createComponent(RiskDetails);
  fixture.componentRef.setInput('details', details);
  fixture.detectChanges();
  return fixture.nativeElement;
}

describe('RiskDetails: a chosen risk, said one way in its tab and on the card', () => {
  it('says a design risk by its order, title, summary and place, with nothing it concerns', () => {
    const element = render(aDeadEnd);

    expect(element.querySelector('h3')?.textContent).toBe('Dead end');
    expect([...element.querySelectorAll('p')].map((p) => p.textContent?.trim())).toEqual([
      'Stops trains',
      'A track ends with no buffer stop.',
      'Track end at 10, 20 m',
    ]);
    expect(element.querySelector('ul')).toBeNull();
  });

  it('says after the place what it is about, and lists the vehicles it concerns', () => {
    const element = render({
      ...aDeadEnd,
      about: 'Ore in → Water out',
      concerned: {
        label: 'Vehicles it concerns',
        those: [{ name: 'B1 WRONG LOOP 2', colour: '#0000ff' }],
      },
    });

    expect(element.textContent?.replace(/\s+/g, ' ')).toContain(
      'Track end at 10, 20 m · Ore in → Water out',
    );
    const vehicles = element.querySelector('[aria-label="Vehicles it concerns"]');
    expect(vehicles?.textContent?.trim()).toBe('B1 WRONG LOOP 2');
  });

  it('leaves out an order or summary the risk has none of, and says each of its numbers on a line', () => {
    const element = render({
      order: '',
      title: 'A pump without power',
      summary: '',
      place: 'Pump 1',
      about: 'Blender ×2',
      numbers: ['3 pipes only unpowered pumps lift', '12 m of head short'],
    });

    expect([...element.querySelectorAll('p')].map((p) => p.textContent?.trim())).toEqual([
      'Pump 1 · Blender ×2',
      '3 pipes only unpowered pumps lift',
      '12 m of head short',
    ]);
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
