import * as L from 'leaflet';
import { removeMapWorkingAroundLeafletAnimations } from './leaflet-animations-workaround';

describe("taking a map down while it zooms, around Leaflet's zoom timer", () => {
  const any3d = L.Browser.any3d;

  beforeEach(() => {
    vi.useFakeTimers();
    Object.assign(L.Browser, { any3d: true });
  });

  afterEach(() => {
    Object.assign(L.Browser, { any3d });
    vi.useRealTimers();
  });

  function zoomingMap(): L.Map {
    const container = document.createElement('div');
    document.body.append(container);
    const map = L.map(container, { crs: L.CRS.Simple }).setView([0, 0], 0);
    L.polyline([
      [0, 0],
      [10, 10],
    ]).addTo(map);
    map.setZoom(2, { animate: true });
    vi.advanceTimersToNextFrame();
    return map;
  }

  it('leaves nothing for the zoom timer to trip over', () => {
    const map = zoomingMap();

    removeMapWorkingAroundLeafletAnimations(map);

    expect(() => vi.advanceTimersByTime(1000)).not.toThrow();
  });
});

describe('taking a map down while it pans back to its extent', () => {
  beforeEach(() => {
    const width = vi.spyOn(Element.prototype, 'clientWidth', 'get').mockReturnValue(800);
    const height = vi.spyOn(Element.prototype, 'clientHeight', 'get').mockReturnValue(600);
    onTestFinished(() => {
      width.mockRestore();
      height.mockRestore();
    });
  });

  it('leaves no second pan running that Leaflet has lost track of', async () => {
    const errors: string[] = [];
    const note = (event: ErrorEvent) => {
      errors.push(event.message);
      event.preventDefault();
    };
    window.addEventListener('error', note);
    onTestFinished(() => window.removeEventListener('error', note));
    const container = document.createElement('div');
    document.body.append(container);
    const map = L.map(container, { crs: L.CRS.Simple }).setView([0, 300], 0);
    map.setMaxBounds([
      [-500, -500],
      [500, 500],
    ]);
    map.panTo([0, 0]);

    removeMapWorkingAroundLeafletAnimations(map);
    await new Promise((done) => setTimeout(done, 500));

    expect(errors).toEqual([]);
  });
});
