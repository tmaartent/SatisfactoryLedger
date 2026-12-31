import * as L from 'leaflet';

import { BufferStopResponse } from '../../api/models/buffer-stop-response';
import { MapRails } from '../../api/models/map-rails';
import { MapTrack } from '../../api/models/map-track';
import { PlatformResponse } from '../../api/models/platform-response';
import { TrackSpanResponse } from '../../api/models/track-span-response';
import { SignalResponse } from '../../api/models/signal-response';
import { StationResponse } from '../../api/models/station-response';
import { SwitchResponse } from '../../api/models/switch-response';
import { TrainStandingResponse } from '../../api/models/train-standing-response';
import { Position } from '../../shared/display';
import { fromMetres, sampleCurve } from '../map/map-model';
import { RailPiece, RailPieceFacts, railPieceText } from './rail-piece-text';
import { LitPlace } from './rail-risk-choice';
import { Rails } from './rails';
import { StandingCar, carColours, standingCars, sticksOutText } from './standing-train';
import { spanLine } from './track-span';
import { TrackLooks, trackLooks } from './track-looks';
import { showFromZoom, tooltipOf, turnedMark } from '../marks-on-the-map';
import { pickedColour } from '../route-colours';
import { pickedOutline, routeOutline, routeStopMarker } from '../route-on-the-map';
import { TrainRoute } from './train-route';

export const signalColours = { block: '#fafafa', path: '#ffb300', inError: '#e53935' };

const signalShape = (kind: SignalResponse['kind'], fill: string): string =>
  `<polygon points="1,1 15,8 1,15" fill="${fill}" stroke="#000" stroke-width="1.5"/>` +
  (kind === 'path' ? '<circle cx="6" cy="8" r="2.4" fill="#000"/>' : '');

const signalIcon = (signal: SignalResponse, fill: string, className: string): L.DivIcon =>
  turnedMark({
    shape: signalShape(signal.kind, fill),
    size: SignalSize,
    towards: signal.towards,
    rightOfLine: SignalBesideTrack,
    className,
  });

export const markerColours = {
  station: '#ff7043',
  freight: '#a1887f',
  fluid: '#29b6f6',
  empty: '#9e9e9e',
  bufferStop: '#fafafa',
};

const Pane = 'rails';
const AboveBuildingsBelowMarkers = '450';
const StandingPane = 'rails-standing';
const AboveTheRails = '451';
const MarksPane = 'rail-marks';
const JustBelowTheMarkers = '599';
export const RailPanes = [Pane, StandingPane, MarksPane];
const Casing = '#111111';
const CasingWeight = 7;
const TrackWeight = 4;
const OtherNetworkDashes = '6 4';
const OtherNetworkCasing = '#e0e0e0';
const Hatching = '2 5';
const SignalSize = 18;
const SignalBesideTrack = 8;
const CloseUpFromZoom = -1;
const StationWeight = 17;
const PlatformWeight = 15;
const EmptyPlatformDashes = '3 2';
const BufferStopWeight = 5;
const BufferStopHalfWidthMetres = 6;
const SwitchRadius = 3.5;
const RouteOutlineWeight = 21;
const OffRoute = { casing: 0.5, track: 0.55 };

const CarWeight = 11;
const CarCasingWeight = 15;

const PickedWeight = 17;
const PickedRiskRadius = 22;

type CarOnTheMap = StandingCar & { readonly line: L.LatLngTuple[] };

function lineOfSpan({ tracks }: MapRails, span: TrackSpanResponse): L.LatLngTuple[] {
  const track = tracks.find(({ id }) => id === span.track);
  return track
    ? spanLine(sampleCurve(track.curve, fromMetres), track.lengthMetres, span.from, span.to).map(
        ([lat, lng]) => [lat, lng],
      )
    : [];
}

function piecesOfRisk(rails: MapRails, risk: LitPlace) {
  const [tracks, signals] = [new Set(risk.tracks), new Set(risk.signals)];
  const cars = risk.standing ? standingCars(risk.standing) : [];
  return {
    lines: rails.tracks
      .filter((track) => tracks.has(track.id))
      .map((track) => sampleCurve(track.curve, fromMetres)),
    signals: rails.signals.filter((signal) => signals.has(signal.id)),
    cars: cars.map((car): CarOnTheMap => ({ ...car, line: lineOfSpan(rails, car.span) })),
    at: risk.position ? fromMetres(risk.position) : null,
  };
}

export class RailLayer {
  private readonly tracks = L.layerGroup();
  private readonly closeUp = L.layerGroup();
  private readonly picked = L.layerGroup();
  private readonly routeOutlines = L.layerGroup();
  private readonly pickedTrack = L.layerGroup();
  private pickedTrackId: string | null = null;
  private map?: L.Map;
  private facts: RailPieceFacts = {
    tracks: [],
    looks: trackLooks([], { state: 'pending' }),
    signalErrors: new Map(),
  };
  private renderer?: L.Renderer;
  private standingRenderer?: L.Renderer;

  attach(map: L.Map): void {
    const pane = map.createPane(Pane);
    pane.style.zIndex = AboveBuildingsBelowMarkers;
    pane.style.pointerEvents = 'none';
    this.renderer = L.svg({ pane: Pane }) ?? undefined;
    const standing = map.createPane(StandingPane);
    standing.style.zIndex = AboveTheRails;
    standing.style.pointerEvents = 'none';
    this.standingRenderer = L.svg({ pane: StandingPane }) ?? undefined;
    map.createPane(MarksPane).style.zIndex = JustBelowTheMarkers;
    this.map = map;
    map.on('zoomend', () => this.showCloseUpWhenZoomedIn());
    map.on('preclick', () => this.pickTrack(null));
    this.picked.addTo(map);
    this.routeOutlines.addTo(map);
    this.pickedTrack.addTo(map);
  }

  routeBounds(shapes: MapRails | undefined, route: TrainRoute | null): L.LatLngBounds | null {
    const points = (shapes?.tracks ?? [])
      .filter((track) => route?.tracks.has(track.id))
      .flatMap((track) => sampleCurve(track.curve, fromMetres));
    return points.length > 0 ? L.latLngBounds(points) : null;
  }

  boundsOfRisk(rails: MapRails | undefined, risk: LitPlace | null): L.LatLngBounds | null {
    if (!rails || !risk) return null;
    const { lines, signals, cars, at } = piecesOfRisk(rails, risk);
    const marked = [
      ...lines.flat(),
      ...cars.flatMap(({ line }) => line),
      ...signals.map((signal) => fromMetres(signal.at)),
      ...(at ? [at] : []),
    ];
    return marked.length > 0 ? L.latLngBounds(marked) : null;
  }

  drawRisk(rails: MapRails | undefined, risk: LitPlace | null): void {
    this.picked.clearLayers();
    if (!rails || !risk) return;
    const { lines, signals, cars, at } = piecesOfRisk(rails, risk);
    for (const line of lines) this.drawPicked(line, 'picked-risk', this.picked);
    for (const signal of signals)
      L.marker(fromMetres(signal.at), {
        icon: signalIcon(signal, pickedColour, 'picked-signal'),
        interactive: false,
        zIndexOffset: 1000,
      }).addTo(this.picked);
    if (risk.standing) this.drawStandingTrain(rails, risk.standing, cars);
    if (!at) return;
    L.circleMarker(at, {
      pane: Pane,
      renderer: this.renderer,
      radius: PickedRiskRadius,
      color: pickedColour,
      weight: 3,
      fill: false,
      interactive: false,
      className: 'picked-risk-place',
    }).addTo(this.picked);
  }

  private drawStandingTrain(
    rails: MapRails,
    standing: TrainStandingResponse,
    pieces: readonly CarOnTheMap[],
  ): void {
    for (const casing of [true, false])
      for (const piece of pieces)
        L.polyline(piece.line, {
          pane: StandingPane,
          renderer: this.standingRenderer,
          color: casing ? Casing : carColours[piece.kind],
          weight: casing ? CarCasingWeight : CarWeight,
          lineCap: 'butt',
          opacity: 1,
          interactive: false,
          className: casing ? 'standing-car-casing' : `standing-car ${piece.kind}`,
        }).addTo(this.picked);
    const rearmost = standing.tail.at(-1);
    if (rearmost)
      L.tooltip({ permanent: true, direction: 'top', className: 'standing-train-label' })
        .setLatLng(lineOfSpan(rails, rearmost)[0])
        .setContent(sticksOutText(standing))
        .addTo(this.picked);
  }

  draw(
    shapes: MapRails | undefined,
    rails: Rails | undefined,
    looks: TrackLooks,
    shown: boolean,
    route: TrainRoute | null = null,
    signalErrors: ReadonlyMap<string, readonly string[]> = new Map(),
  ): void {
    if (!this.map) return;
    this.facts = { tracks: shapes?.tracks ?? [], looks, signalErrors };

    this.tracks.clearLayers();
    this.closeUp.clearLayers();
    this.routeOutlines.clearLayers();
    this.pickedTrack.clearLayers();
    if (!shown || !shapes?.tracks.length) {
      this.tracks.remove();
      this.closeUp.remove();
      return;
    }
    if (route) {
      for (const track of shapes.tracks.filter((track) => route.tracks.has(track.id)))
        this.drawRouteOutline(track, route.colour);
      for (const track of shapes.tracks.filter((track) => route.waitCycleTracks.has(track.id)))
        this.drawPicked(sampleCurve(track.curve, fromMetres), 'wait-cycle', this.tracks);
    }
    for (const station of shapes.stations) this.drawStation(station);
    for (const track of shapes.tracks)
      this.drawTrack(track, looks, !route || route.tracks.has(track.id));
    for (const stop of shapes.bufferStops) this.drawBufferStop(stop);
    for (const junction of rails?.switches ?? []) this.drawSwitch(junction);
    for (const signal of shapes.signals) this.drawSignal(signal);
    if (route) this.drawRouteStops(route, shapes.stations);
    this.tracks.addTo(this.map);
    this.outlinePickedTrack();
    this.showCloseUpWhenZoomedIn();
  }

  private showCloseUpWhenZoomedIn(): void {
    showFromZoom(this.map, this.closeUp, this.tracks, CloseUpFromZoom);
  }

  private drawPicked(line: L.LatLngExpression[], className: string, group: L.LayerGroup): void {
    pickedOutline(line, pickedColour, className, {
      pane: Pane,
      renderer: this.renderer,
      weight: PickedWeight,
    }).addTo(group);
  }

  private pickTrack(id: string | null): void {
    this.pickedTrackId = id;
    this.outlinePickedTrack();
  }

  private outlinePickedTrack(): void {
    this.pickedTrack.clearLayers();
    const track = this.facts.tracks.find((track) => track.id === this.pickedTrackId);
    if (!track || !this.map?.hasLayer(this.tracks)) return;
    this.drawPicked(sampleCurve(track.curve, fromMetres), 'picked-track', this.pickedTrack);
    this.pickedTrack.invoke('bringToBack');
    this.routeOutlines.invoke('bringToBack');
  }

  private drawRouteOutline(track: MapTrack, colour: string): void {
    routeOutline(sampleCurve(track.curve, fromMetres), colour, {
      pane: Pane,
      renderer: this.renderer,
      weight: RouteOutlineWeight,
    }).addTo(this.routeOutlines);
  }

  private drawRouteStops(route: TrainRoute, stations: StationResponse[]): void {
    for (const station of stations) {
      const stops = route.stops.get(station.id);
      if (!stops) continue;
      const middle: Position = {
        x: (station.from.x + station.to.x) / 2,
        y: (station.from.y + station.to.y) / 2,
        z: station.from.z,
      };
      routeStopMarker(
        {
          at: fromMetres(middle),
          numbers: stops,
          station: station.name,
          route: route.name,
          colour: route.colour,
        },
        { pane: MarksPane, keyboard: true },
      ).addTo(this.tracks);
    }
  }

  private drawTrack(track: MapTrack, looks: TrackLooks, onRoute: boolean): void {
    const look = looks.of(track.id);
    const network = looks.network(track.id);
    const line = sampleCurve(track.curve, fromMetres);
    const lineStyle: L.PolylineOptions = { pane: Pane, renderer: this.renderer, lineCap: 'butt' };
    L.polyline(line, {
      ...lineStyle,
      color: Casing,
      weight: CasingWeight,
      opacity: onRoute ? 0.9 : OffRoute.casing,
      interactive: false,
      ...(!network.offLargest
        ? { className: 'track-casing' }
        : {
            className: 'track-casing other-rail-network',
            color: OtherNetworkCasing,
            dashArray: OtherNetworkDashes,
          }),
    }).addTo(this.tracks);
    const drawn = L.polyline(line, {
      ...lineStyle,
      color: look.colour,
      weight: TrackWeight,
      opacity: onRoute ? 1 : OffRoute.track,
      className:
        `track${look.block === null ? ' neutral' : ` block-${look.block}`}` +
        `${track.unused ? ' unused' : ''}${onRoute ? '' : ' off-route'}`,
    });
    drawn
      .bindTooltip(this.tooltip({ kind: 'track', track }), { sticky: true })
      .on('click', () => this.pickTrack(track.id))
      .addTo(this.tracks);
    if (look.pathBlock) {
      L.polyline(line, {
        ...lineStyle,
        color: Casing,
        weight: TrackWeight,
        dashArray: Hatching,
        interactive: false,
        className: 'path-block-hatching',
      }).addTo(this.tracks);
    }
  }

  private drawStation(station: StationResponse): void {
    L.polyline([fromMetres(station.from), fromMetres(station.to)], {
      pane: Pane,
      renderer: this.renderer,
      color: markerColours.station,
      weight: StationWeight,
      lineCap: 'butt',
      className: 'train-station',
    })
      .bindTooltip(this.tooltip({ kind: 'station', station }), { sticky: true })
      .addTo(this.tracks);
    station.platforms.forEach((platform) => this.drawPlatform(station, platform));
  }

  private drawPlatform(station: StationResponse, platform: PlatformResponse): void {
    L.polyline([fromMetres(platform.from), fromMetres(platform.to)], {
      pane: Pane,
      renderer: this.renderer,
      color: markerColours[platform.kind],
      weight: PlatformWeight,
      lineCap: 'butt',
      dashArray: platform.kind === 'empty' ? EmptyPlatformDashes : undefined,
      className: `platform ${platform.kind}-platform${platform.turnedRound ? ' turned-round' : ''}`,
    })
      .bindTooltip(this.tooltip({ kind: 'platform', station, platform }), { sticky: true })
      .addTo(this.tracks);
  }

  private drawBufferStop(stop: BufferStopResponse): void {
    const [dx, dy] = [stop.towards.x, stop.towards.y];
    const across = (side: number): Position => ({
      x: stop.at.x - dy * BufferStopHalfWidthMetres * side,
      y: stop.at.y + dx * BufferStopHalfWidthMetres * side,
      z: stop.at.z,
    });
    L.polyline([fromMetres(across(1)), fromMetres(across(-1))], {
      pane: Pane,
      renderer: this.renderer,
      color: markerColours.bufferStop,
      weight: BufferStopWeight,
      lineCap: 'butt',
      className: 'buffer-stop',
    })
      .bindTooltip(this.tooltip({ kind: 'bufferStop', stop }))
      .addTo(this.tracks);
  }

  private drawSwitch(junction: SwitchResponse): void {
    L.circleMarker(fromMetres(junction.at), {
      pane: Pane,
      renderer: this.renderer,
      radius: SwitchRadius,
      color: '#000',
      weight: 1.5,
      fillColor: '#fff',
      fillOpacity: 1,
      className: 'switch',
    })
      .bindTooltip(this.tooltip({ kind: 'switch', junction }))
      .addTo(this.closeUp);
  }

  private tooltip(piece: RailPiece): string {
    return tooltipOf(railPieceText(piece, this.facts));
  }

  private drawSignal(signal: SignalResponse): void {
    const inError = this.facts.signalErrors.has(signal.id);
    const text = railPieceText({ kind: 'signal', signal }, this.facts);
    L.marker(fromMetres(signal.at), {
      pane: MarksPane,
      icon: signalIcon(
        signal,
        inError ? signalColours.inError : signalColours[signal.kind],
        `signal ${signal.kind}-signal${inError ? ' in-error' : ''}`,
      ),
      title: text.title,
      alt: text.title,
    })
      .bindTooltip(tooltipOf(text))
      .addTo(this.closeUp);
  }
}
