import * as L from 'leaflet';

import { BufferStopResponse } from '../../api/models/buffer-stop-response';
import { PlatformResponse } from '../../api/models/platform-response';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailsResponse } from '../../api/models/rails-response';
import { TrackSpanResponse } from '../../api/models/track-span-response';
import { SignalResponse } from '../../api/models/signal-response';
import { StationResponse } from '../../api/models/station-response';
import { SwitchResponse } from '../../api/models/switch-response';
import { TrackResponse } from '../../api/models/track-response';
import { TrainResponse } from '../../api/models/train-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { Position } from '../../shared/display';
import { escapeHtml, sampleCurve } from '../map/map-model';
import { carPieces, frontEnds } from './standing-train';
import { spanLine } from './track-span';
import { trainName } from './train-name';

export const blockColours = [
  '#42a5f5',
  '#66bb6a',
  '#ffa726',
  '#ec407a',
  '#26c6da',
  '#ab47bc',
  '#ffee58',
  '#8d6e63',
];

export const blockColour = (block: number): string => blockColours[block % blockColours.length];

export const trainColours = ['#26c6da', '#ffca28', '#9ccc65', '#f06292', '#9575cd', '#ff8a65'];

export const trainColour = (train: number): string => trainColours[train % trainColours.length];

const signalFills = { block: '#fafafa', path: '#ffb300' };

const SignalInErrorFill = '#e53935';

const signalShape = (kind: SignalResponse['kind'], fill: string): string =>
  `<polygon points="1,1 15,8 1,15" fill="${fill}" stroke="#000" stroke-width="1.5"/>` +
  (kind === 'path' ? '<circle cx="6" cy="8" r="2.4" fill="#000"/>' : '');

function signalIcon(signal: SignalResponse, fill: string, className: string): L.DivIcon {
  const length = Math.hypot(signal.towards.x, signal.towards.y) || 1;
  const [dx, dy] = [signal.towards.x / length, signal.towards.y / length];
  const angle = Math.round((Math.atan2(dy, dx) * 180) / Math.PI);
  const [right, down] = [-dy * SignalBesideTrack, dx * SignalBesideTrack];
  return L.divIcon({
    className,
    html:
      `<svg width="${SignalSize}" height="${SignalSize}" viewBox="0 0 16 16" ` +
      `style="transform: rotate(${angle}deg); display: block">${signalShape(signal.kind, fill)}</svg>`,
    iconSize: [SignalSize, SignalSize],
    iconAnchor: [SignalSize / 2 - right, SignalSize / 2 - down],
  });
}

const signalNames = { block: 'Block signal', path: 'Path signal' };

export const markerColours = {
  station: '#ff7043',
  freight: '#a1887f',
  fluid: '#29b6f6',
  empty: '#9e9e9e',
  bufferStop: '#fafafa',
};

const platformNames = {
  freight: 'Freight platform',
  fluid: 'Fluid platform',
  empty: 'Empty platform',
};

const Pane = 'rails';
const AboveBuildingsBelowMarkers = '450';
const StandingPane = 'rails-standing';
const AboveTheRails = '451';
const Casing = '#111111';
const CasingWeight = 7;
const TrackWeight = 4;
const LargestRailNetwork = 0;
const OtherNetworkDashes = '6 4';
const OtherNetworkCasing = '#e0e0e0';
const Hatching = '2 5';
const SignalSize = 18;
const SignalBesideTrack = 8;
export const CloseUpFromZoom = -1;
const StationWeight = 17;
const PlatformWeight = 15;
const EmptyPlatformDashes = '3 2';
const BufferStopWeight = 5;
const BufferStopHalfWidthMetres = 6;
const SwitchRadius = 3.5;
const RouteOutlineWeight = 21;
const OffRoute = { casing: 0.5, track: 0.55 };
const RouteStopSize = 22;
const StandsColour = '#ffffff';
const TailColour = '#e53935';
export type PickedRisk = Pick<RailDesignRiskResponse, 'tracks' | 'signals' | 'position'> & {
  standing?: StandingTrain;
};

export interface StandingTrain {
  spans: TrackSpanResponse[];
  room: number;
  vehicles: VehicleResponse[];
  colour: string;
}

const CarMetres = 16;
const CarWeight = 11;
const CarCasingWeight = 15;
const WagonColour = '#cfd8dc';

const PickedRiskColour = '#ffeb3b';
const PickedRiskWeight = 17;
const PickedRiskRadius = 22;

const fromMetres = (position: Position): [number, number] => [-position.y, position.x];

export class RailLayer {
  private readonly tracks = L.layerGroup();
  private readonly closeUp = L.layerGroup();
  private readonly picked = L.layerGroup();
  private map?: L.Map;
  private renderer?: L.Renderer;
  private standingRenderer?: L.Renderer;

  constructor(private readonly routeTrackClicked: (track: string) => void = () => undefined) {}

  attach(map: L.Map): void {
    const pane = map.createPane(Pane);
    pane.style.zIndex = AboveBuildingsBelowMarkers;
    pane.style.pointerEvents = 'none';
    this.renderer = L.svg({ pane: Pane }) ?? undefined;
    const standing = map.createPane(StandingPane);
    standing.style.zIndex = AboveTheRails;
    standing.style.pointerEvents = 'none';
    this.standingRenderer = L.svg({ pane: StandingPane }) ?? undefined;
    this.map = map;
    map.on('zoomend', () => this.showCloseUpWhenZoomedIn());
    this.picked.addTo(map);
  }

  highlight(rails: RailsResponse | undefined, risk: PickedRisk | null): L.LatLngBounds | null {
    this.picked.clearLayers();
    if (!this.map || !rails || !risk) return null;

    const highlighted = new Set(risk.tracks);
    const lines = rails.tracks
      .filter((track) => highlighted.has(track.id))
      .map((track) => sampleCurve(track.curve, fromMetres));
    for (const line of lines) this.drawPicked(line, 'picked-risk', this.picked);
    const picked = new Set(risk.signals);
    const signals = rails.signals.filter((signal) => picked.has(signal.id));
    for (const signal of signals)
      L.marker(fromMetres(signal.at), {
        icon: signalIcon(signal, PickedRiskColour, 'picked-signal'),
        interactive: false,
        zIndexOffset: 1000,
      }).addTo(this.picked);
    const cars = risk.standing ? this.drawStandingTrain(rails, risk.standing) : [];
    const marked = [...lines.flat(), ...cars, ...signals.map((signal) => fromMetres(signal.at))];
    if (!risk.position) return marked.length > 0 ? L.latLngBounds(marked) : null;
    const at = fromMetres(risk.position);
    L.circleMarker(at, {
      pane: Pane,
      renderer: this.renderer,
      radius: PickedRiskRadius,
      color: PickedRiskColour,
      weight: 3,
      fill: false,
      interactive: false,
      className: 'picked-risk-place',
    }).addTo(this.picked);
    return L.latLngBounds([at, ...marked]);
  }

  private drawStandingTrain(rails: RailsResponse, standing: StandingTrain): L.LatLngTuple[] {
    const byId = new Map(rails.tracks.map((track) => [track.id, track]));
    const lineOf = (id: string) => {
      const track = byId.get(id);
      return track ? { track, line: sampleCurve(track.curve, fromMetres) } : undefined;
    };
    const pointAt = (id: string, metres: number): [number, number] => {
      const found = lineOf(id);
      if (!found) return [0, 0];
      return spanLine(found.line, found.track.lengthMetres, metres, metres)[0];
    };
    const fronts = frontEnds(standing.spans, pointAt);
    const pieces = carPieces(
      standing.spans,
      fronts,
      standing.vehicles.length,
      CarMetres,
      standing.room,
    );
    const drawn: L.LatLngTuple[] = [];
    for (const casing of [true, false])
      for (const piece of pieces) {
        const found = lineOf(piece.span.track);
        if (!found) continue;
        const line = spanLine(found.line, found.track.lengthMetres, piece.span.from, piece.span.to);
        drawn.push(...line);
        const locomotive = standing.vehicles[piece.car]?.kind === 'locomotive';
        L.polyline(line, {
          pane: StandingPane,
          renderer: this.standingRenderer,
          color: casing
            ? Casing
            : piece.outside
              ? TailColour
              : locomotive
                ? standing.colour
                : WagonColour,
          weight: casing ? CarCasingWeight : CarWeight,
          lineCap: 'butt',
          opacity: 1,
          interactive: false,
          className: casing
            ? 'standing-car-casing'
            : piece.outside
              ? 'standing-car-outside'
              : 'standing-car',
        }).addTo(this.picked);
      }
    const outside = pieces.filter((piece) => piece.outside);
    const outsideMetres = outside.reduce((sum, piece) => sum + piece.span.to - piece.span.from, 0);
    const last = outside[outside.length - 1];
    const found = last && lineOf(last.span.track);
    if (found)
      L.tooltip({ permanent: true, direction: 'top', className: 'standing-train-label' })
        .setLatLng(spanLine(found.line, found.track.lengthMetres, last.span.from, last.span.to)[0])
        .setContent(`${Math.round(outsideMetres)} m of the train sticks out`)
        .addTo(this.picked);
    return drawn;
  }

  draw(
    rails: RailsResponse | undefined,
    shown: boolean,
    chosenTrain: string | null = null,
    signalsInError: ReadonlySet<string> = new Set(),
  ): void {
    if (!this.map) return;

    this.tracks.clearLayers();
    this.closeUp.clearLayers();
    if (!shown || !rails?.holdsRails) {
      this.tracks.remove();
      this.closeUp.remove();
      return;
    }
    const networks = Math.max(0, ...rails.tracks.map((track) => track.railNetwork + 1));
    const chosen = rails.trains.findIndex((train) => train.id === chosenTrain);
    const train = chosen >= 0 ? rails.trains[chosen] : undefined;
    const onRoute = new Set(train?.legs.flatMap((leg) => leg.tracks) ?? []);
    if (train) {
      for (const track of rails.tracks.filter((track) => onRoute.has(track.id)))
        this.drawRouteOutline(track, trainColour(chosen));
      const byId = new Map(rails.tracks.map((track) => [track.id, track]));
      const inWaitCycles = new Set(
        train.risks.filter((risk) => risk.kind === 'waitCycle').flatMap((risk) => risk.tracks),
      );
      for (const track of rails.tracks.filter((track) => inWaitCycles.has(track.id)))
        this.drawPicked(sampleCurve(track.curve, fromMetres), 'wait-cycle', this.tracks);
      for (const standing of train.afterPathBlocks) {
        this.drawSpans(byId, standing.stands, StandsColour, 'route-stands');
        this.drawSpans(byId, standing.tail, TailColour, 'route-tail');
      }
    }
    for (const station of rails.stations) this.drawStation(station);
    for (const track of rails.tracks)
      this.drawTrack(
        track,
        networks,
        !train || onRoute.has(track.id),
        !!train && onRoute.has(track.id),
      );
    for (const stop of rails.bufferStops) this.drawBufferStop(stop);
    for (const junction of rails.switches) this.drawSwitch(junction);
    for (const signal of rails.signals) this.drawSignal(signal, signalsInError.has(signal.id));
    if (train) this.drawRouteStops(train, rails.stations, trainColour(chosen));
    this.tracks.addTo(this.map);
    this.showCloseUpWhenZoomedIn();
  }

  private showCloseUpWhenZoomedIn(): void {
    if (!this.map || !this.map.hasLayer(this.tracks)) return;
    if (this.map.getZoom() >= CloseUpFromZoom) this.closeUp.addTo(this.map);
    else this.closeUp.remove();
  }

  private drawPicked(line: L.LatLngExpression[], className: string, group: L.LayerGroup): void {
    L.polyline(line, {
      pane: Pane,
      renderer: this.renderer,
      color: PickedRiskColour,
      weight: PickedRiskWeight,
      opacity: 0.8,
      interactive: false,
      className,
    }).addTo(group);
  }

  private drawRouteOutline(track: TrackResponse, colour: string): void {
    L.polyline(sampleCurve(track.curve, fromMetres), {
      pane: Pane,
      renderer: this.renderer,
      color: colour,
      weight: RouteOutlineWeight,
      opacity: 0.95,
      interactive: false,
      className: 'route-outline',
    }).addTo(this.tracks);
  }

  private drawSpans(
    tracks: ReadonlyMap<string, TrackResponse>,
    spans: TrackSpanResponse[],
    colour: string,
    className: string,
  ): void {
    for (const span of spans) {
      const track = tracks.get(span.track);
      if (!track) continue;
      const line = sampleCurve(track.curve, fromMetres);
      L.polyline(spanLine(line, track.lengthMetres, span.from, span.to), {
        pane: Pane,
        renderer: this.renderer,
        color: colour,
        weight: RouteOutlineWeight,
        opacity: 0.95,
        interactive: false,
        className,
      }).addTo(this.tracks);
    }
  }

  private drawRouteStops(train: TrainResponse, stations: StationResponse[], colour: string): void {
    const numbers = new Map<string, number[]>();
    train.stops.forEach(({ trainStation }, i) => {
      if (trainStation)
        numbers.set(trainStation.station, [...(numbers.get(trainStation.station) ?? []), i + 1]);
    });
    for (const station of stations) {
      const stops = numbers.get(station.id);
      if (!stops) continue;
      const middle: Position = {
        x: (station.from.x + station.to.x) / 2,
        y: (station.from.y + station.to.y) / 2,
        z: station.from.z,
      };
      const title = `Stop ${stops.join(', ')}: ${station.name}`;
      L.marker(fromMetres(middle), {
        icon: L.divIcon({
          className: 'route-stop',
          html:
            `<span style="display: flex; align-items: center; justify-content: center; ` +
            `width: ${RouteStopSize}px; height: ${RouteStopSize}px; border-radius: 50%; ` +
            `background: ${colour}; border: 2px solid #000; box-sizing: border-box; ` +
            `color: #000; font: bold 12px/1 sans-serif">${stops.join(' · ')}</span>`,
          iconSize: [RouteStopSize, RouteStopSize],
          iconAnchor: [RouteStopSize / 2, RouteStopSize / 2],
        }),
        title,
        alt: title,
      })
        .bindTooltip(
          `<b>Stop ${stops.join(', ')}</b> of ${escapeHtml(trainName(train.name))}<br>${escapeHtml(station.name)}`,
        )
        .addTo(this.tracks);
    }
  }

  private drawTrack(
    track: TrackResponse,
    networks: number,
    onRoute: boolean,
    ofTheChosenRoute: boolean,
  ): void {
    const line = sampleCurve(track.curve, fromMetres);
    const look: L.PolylineOptions = { pane: Pane, renderer: this.renderer, lineCap: 'butt' };
    L.polyline(line, {
      ...look,
      color: Casing,
      weight: CasingWeight,
      opacity: onRoute ? 0.9 : OffRoute.casing,
      interactive: false,
      ...(track.railNetwork === LargestRailNetwork
        ? { className: 'track-casing' }
        : {
            className: 'track-casing other-rail-network',
            color: OtherNetworkCasing,
            dashArray: OtherNetworkDashes,
          }),
    }).addTo(this.tracks);
    const drawn = L.polyline(line, {
      ...look,
      color: blockColour(track.blockColour),
      weight: TrackWeight,
      opacity: onRoute ? 1 : OffRoute.track,
      className: `track block-${track.block}${onRoute ? '' : ' off-route'}`,
    });
    if (ofTheChosenRoute) drawn.on('click', () => this.routeTrackClicked(track.id));
    drawn
      .bindTooltip(
        `<b>Track</b> · ${Math.round(track.lengthMetres)} m<br>` +
          `${track.pathBlock ? 'Path block' : 'Block'} ${track.block + 1}<br>` +
          `Rail network ${track.railNetwork + 1} of ${networks}`,
        { sticky: true },
      )
      .addTo(this.tracks);
    if (track.pathBlock) {
      L.polyline(line, {
        ...look,
        color: Casing,
        weight: TrackWeight,
        dashArray: Hatching,
        interactive: false,
        className: 'path-block-hatching',
      }).addTo(this.tracks);
    }
  }

  private drawStation(station: StationResponse): void {
    const kinds = station.platforms.map((platform) => platform.kind).join(', ');
    L.polyline([fromMetres(station.from), fromMetres(station.to)], {
      pane: Pane,
      renderer: this.renderer,
      color: markerColours.station,
      weight: StationWeight,
      lineCap: 'butt',
      className: 'train-station',
    })
      .bindTooltip(
        `<b>Train station</b> ${escapeHtml(station.name)}<br>` +
          (kinds ? `Platforms in their row: ${kinds}` : 'No platforms'),
        { sticky: true },
      )
      .addTo(this.tracks);
    station.platforms.forEach((platform, i) => this.drawPlatform(station, platform, i));
  }

  private drawPlatform(station: StationResponse, platform: PlatformResponse, i: number): void {
    L.polyline([fromMetres(platform.from), fromMetres(platform.to)], {
      pane: Pane,
      renderer: this.renderer,
      color: markerColours[platform.kind],
      weight: PlatformWeight,
      lineCap: 'butt',
      dashArray: platform.kind === 'empty' ? EmptyPlatformDashes : undefined,
      className: `platform ${platform.kind}-platform${platform.turnedRound ? ' turned-round' : ''}`,
    })
      .bindTooltip(
        `<b>${platformNames[platform.kind]}</b> ${i + 1} of ${station.platforms.length} ` +
          `of ${escapeHtml(station.name)}` +
          (platform.turnedRound
            ? '<br>Built turned round, facing the other way to its station'
            : ''),
        { sticky: true },
      )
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
      .bindTooltip('<b>Buffer stop</b><br>Closes this track end')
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
      .bindTooltip(`<b>Switch</b><br>Leads to ${junction.tracks} tracks`)
      .addTo(this.closeUp);
  }

  private drawSignal(signal: SignalResponse, inError: boolean): void {
    const name = signalNames[signal.kind];
    L.marker(fromMetres(signal.at), {
      icon: signalIcon(
        signal,
        inError ? SignalInErrorFill : signalFills[signal.kind],
        `signal ${signal.kind}-signal${inError ? ' in-error' : ''}`,
      ),
      title: name,
      alt: name,
    })
      .bindTooltip(
        `<b>${name}</b>${signal.twoWay ? '<br>One of a two-way pair' : ''}` +
          (inError ? '<br>A signal error: see Rail design' : ''),
      )
      .addTo(this.closeUp);
  }
}
