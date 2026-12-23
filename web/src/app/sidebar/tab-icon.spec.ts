import { TestBed } from '@angular/core/testing';

import { TabIcon } from './tab-icon';

describe('the icon of a sidebar tab', () => {
  const iconNamed = (name: string): HTMLElement => {
    const fixture = TestBed.createComponent(TabIcon);
    fixture.componentRef.setInput('name', name);
    fixture.detectChanges();
    return fixture.nativeElement;
  };

  it('draws the rail track, which the icon font does not have', () => {
    const icon = iconNamed('rail_track');

    expect(icon.querySelector('svg')).not.toBeNull();
    expect(icon.textContent?.trim()).toBe('');
  });

  it('leaves any other icon to the font, by its name', () => {
    const icon = iconNamed('road');

    expect(icon.querySelector('svg')).toBeNull();
    expect(icon.textContent?.trim()).toBe('road');
  });
});
