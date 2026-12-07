const siteSurfaceGrey = '#1b1f24';

export function sceneBackground(computed: string): string {
  const colour = computed.trim();
  if (/^rgb\(/.test(colour) || /^#[0-9a-f]{3,8}$/i.test(colour)) return colour;
  return siteSurfaceGrey;
}
