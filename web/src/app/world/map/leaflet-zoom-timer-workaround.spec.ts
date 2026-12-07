import * as L from 'leaflet';
import { removeMapWorkingAroundLeafletZoomTimer } from './leaflet-zoom-timer-workaround';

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

    removeMapWorkingAroundLeafletZoomTimer(map);

    expect(() => vi.advanceTimersByTime(1000)).not.toThrow();
  });
});
