import * as THREE from 'three';

import { everything, HeightRange } from '../shown/what-is-shown';

const MostRanges = 64;
const BeyondTheWorldMetres = 1e6;

const inMetres = (centimetres: number) =>
  THREE.MathUtils.clamp(centimetres / 100, -BeyondTheWorldMetres, BeyondTheWorldMetres);

export class HeightCut {
  private readonly ranges = {
    value: Array.from({ length: MostRanges }, () => new THREE.Vector2()),
  };
  private readonly count = { value: 0 };

  constructor(private readonly around: THREE.Plane[] = []) {
    this.to(everything.ranges);
  }

  to(ranges: readonly HeightRange[]): void {
    this.count.value = ranges.length;
    ranges.forEach(({ from, to }, index) =>
      this.ranges.value[index].set(inMetres(from), inMetres(to)),
    );
  }

  keepsVisible(metresUp: number): boolean {
    return this.ranges.value
      .slice(0, this.count.value)
      .some(({ x: from, y: to }) => from <= metresUp && metresUp <= to);
  }

  applyTo<T extends THREE.Material>(material: T): T {
    material.clippingPlanes = this.around;
    const { onBeforeCompile } = material;
    material.onBeforeCompile = (shader, renderer) => {
      onBeforeCompile.call(material, shader, renderer);
      Object.assign(shader.uniforms, { shownRanges: this.ranges, shownRangeCount: this.count });
      shader.vertexShader = after(
        '#include <project_vertex>',
        `varying float vMetresUp;\n${shader.vertexShader}`,
        'vMetresUp = (modelMatrix * vec4(transformed, 1.0)).y;',
      );
      shader.fragmentShader = after(
        '#include <clipping_planes_fragment>',
        `${declared}\n${shader.fragmentShader}`,
        discardOutsideTheRanges,
      );
    };
    material.customProgramCacheKey = () => `${onBeforeCompile} cut to ranges of height`;
    return material;
  }
}

const declared = `varying float vMetresUp;
uniform vec2 shownRanges[${MostRanges}];
uniform int shownRangeCount;`;

const discardOutsideTheRanges = `bool isShown = false;
for (int i = 0; i < shownRangeCount; i++)
  if (vMetresUp >= shownRanges[i].x && vMetresUp <= shownRanges[i].y) isShown = true;
if (!isShown) discard;`;

function after(chunk: string, shader: string, added: string): string {
  if (!shader.includes(chunk)) throw new Error(`The shader has no ${chunk}`);
  return shader.replace(chunk, `${chunk}\n${added}`);
}
