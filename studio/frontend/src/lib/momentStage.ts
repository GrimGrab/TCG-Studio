// Shows hit moments on a canvas. The mod's own C# drawing (Runtime/HitMoments/Drawing), built for the browser by studio/moments,
// makes the shapes of a frame; this only puts them on the screen, as FxLayer and MomentPlayer do in the game.
import { MOMENTS, momentInfo, type MomentId } from './hitMoments';

export interface MomentScene {
  card: HTMLImageElement | null;
  back: HTMLImageElement | null;
  price: number;    // the card's value, 0 = not shown
  strength: number; // 1 = as designed
  calm: boolean;    // reduce flashing: no white flash, no shake
}

export interface MomentStage {
  draw(id: MomentId, time: number, scene: MomentScene): void;
  close(): void;
}

interface Drawing { // studio/moments/Page.cs
  Know(id: string, kind: string, hit: number, main: string, light: string, beats: number[], quiet: number, still: boolean): void;
  Layers(): string;
  Picture(picture: number): Uint8Array;
  PictureWidth(picture: number): number;
  Start(kind: string): void;
  Draw(time: number, strength: number, calm: boolean): void;
  CornersAt(): number;
  CountsAt(): number;
  CardAt(): number;
}
interface Runtime { drawing: Drawing; floats(): Float32Array; ints(): Int32Array }

const VIEW_H = 1204;         // card units from top to bottom
const CARD_W = 568, CARD_H = 790;
const PER_CORNER = 8;        // x, y, u, v, r, g, b, a
const CARD_PICTURE = 1;      // a white card with round corners
const TEXT = 2;              // the canvas the value is written on: pixels per card unit
const TEXT_W = 520, TEXT_H = 260, TEXT_X = 680, TEXT_Y = 30;

let runtime: Promise<Runtime> | undefined;

/** One for the whole app: it stays loaded once the page was opened. */
function load(): Promise<Runtime> {
  runtime ??= start();
  runtime.catch(() => (runtime = undefined)); // try again next time
  return runtime;
}

async function start(): Promise<Runtime> {
  const { dotnet } = await import(/* @vite-ignore */ new URL('/moments/dotnet.js', location.href).href);
  const net = await dotnet.create();
  const drawing: Drawing = (await net.getAssemblyExports('Moments.dll')).TCGCustomCards.Runtime.HitMoments.Page;
  for (const m of MOMENTS) drawing.Know(m.id, m.kind, m.hit, m.main, m.light, m.beats ?? [], m.quiet ?? 0, m.still ?? false);
  return { drawing, floats: () => net.localHeapViewF32(), ints: () => net.localHeapViewI32() };
}

const VERTEX = `#version 300 es
in vec2 at; in vec2 uv; in vec4 color;
uniform vec2 view, moved;
out vec2 vUv; out vec4 vColor;
void main() { vUv = uv; vColor = clamp(color, 0., 1.); gl_Position = vec4((at + moved) / view, 0., 1.); }`;
// shape: only its alpha counts; picture: a picture cut out by the shape; text: a picture with its own alpha
const FRAGMENT = `#version 300 es
precision highp float;
in vec2 vUv; in vec4 vColor;
uniform sampler2D shape, picture;
uniform int kind; uniform float adds;
out vec4 result;
void main() {
  vec4 c = vColor;
  if (kind == 1) c.rgb *= texture(picture, vUv).rgb;
  if (kind == 2) c *= texture(picture, vUv); else c.a *= texture(shape, vUv).r;
  result = vec4(c.rgb * c.a, c.a * (1. - adds));
}`;

export async function openStage(canvas: HTMLCanvasElement): Promise<MomentStage> {
  const net = await load();
  const layers = net.drawing.Layers().split('|')[0].split(';').map((l) => { const [adds, picture] = l.split(',').map(Number); return { adds, picture }; });
  const behind = +net.drawing.Layers().split('|')[1];
  const g = canvas.getContext('webgl2', { alpha: false, antialias: true })!;
  if (!g) throw new Error('this computer\'s graphics driver offers no WebGL');
  let screen = prepare(g, net.drawing);
  const lost = (e: Event) => e.preventDefault(), back = () => { screen = prepare(g, net.drawing); };
  canvas.addEventListener('webglcontextlost', lost);
  canvas.addEventListener('webglcontextrestored', back);

  let playing: MomentId | undefined;
  return {
    draw(id, time, scene) {
      if (g.isContextLost()) return;
      if (id !== playing) net.drawing.Start(momentInfo(id).kind);
      playing = id;
      net.drawing.Draw(time, scene.strength, scene.calm);
      const floats = net.floats(), first = net.drawing.CornersAt() >> 2, counts = net.drawing.CountsAt() >> 2;
      const corners = net.ints().slice(counts, counts + layers.length);
      const at = net.drawing.CardAt() >> 2;
      const [x, y, scale, turn, tilt, shakeX, shakeY, part, size, covered] = floats.slice(at, at + 10);
      screen.begin(floats.subarray(first, first + corners.reduce((a, n) => a + n, 0) * PER_CORNER));
      let from = 0;
      layers.forEach((l, i) => {
        if (i === behind) screen.card(scene, x, y, scale, (turn * Math.PI) / 180, (tilt * Math.PI) / 180, covered === 1);
        screen.shapes(l.picture, l.adds, from, corners[i], shakeX, shakeY);
        from += corners[i];
      });
      if (scene.price > 0) screen.value('$' + (scene.price * part).toFixed(2), size);
    },
    close() {
      canvas.removeEventListener('webglcontextlost', lost);
      canvas.removeEventListener('webglcontextrestored', back);
      g.getExtension('WEBGL_lose_context')?.loseContext();
    },
  };
}

/** Everything that lives on the graphics card. */
function prepare(g: WebGL2RenderingContext, drawing: Drawing) {
  const program = g.createProgram()!;
  for (const [type, source] of [[g.VERTEX_SHADER, VERTEX], [g.FRAGMENT_SHADER, FRAGMENT]] as const) {
    const s = g.createShader(type)!;
    g.shaderSource(s, source);
    g.compileShader(s);
    g.attachShader(program, s);
  }
  ['at', 'uv', 'color'].forEach((name, i) => g.bindAttribLocation(program, i, name));
  g.linkProgram(program);
  if (!g.getProgramParameter(program, g.LINK_STATUS) && !g.isContextLost()) throw new Error(g.getProgramInfoLog(program) ?? 'shader');
  g.useProgram(program);
  const uniform = (name: string) => g.getUniformLocation(program, name);
  const at = { view: uniform('view'), moved: uniform('moved'), kind: uniform('kind'), adds: uniform('adds') };
  g.uniform1i(uniform('shape'), 0);
  g.uniform1i(uniform('picture'), 1);
  g.enable(g.BLEND);
  g.pixelStorei(g.UNPACK_ALIGNMENT, 1);

  const texture = (unit: number, small: number) => {
    const t = g.createTexture()!;
    g.activeTexture(unit);
    g.bindTexture(g.TEXTURE_2D, t);
    g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_S, g.CLAMP_TO_EDGE);
    g.texParameteri(g.TEXTURE_2D, g.TEXTURE_WRAP_T, g.CLAMP_TO_EDGE);
    g.texParameteri(g.TEXTURE_2D, g.TEXTURE_MIN_FILTER, small);
    return t;
  };
  const pictures = [0, 1, 2].map((p) => {
    const t = texture(g.TEXTURE0, g.LINEAR), px = drawing.Picture(p), w = drawing.PictureWidth(p);
    g.texImage2D(g.TEXTURE_2D, 0, g.R8, w, px.length / w, 0, g.RED, g.UNSIGNED_BYTE, px);
    return t;
  });
  const images = new Map<HTMLImageElement, WebGLTexture>();
  const imageOf = (image: HTMLImageElement, keep: (HTMLImageElement | null)[]) => {
    for (const [i, t] of images) if (!keep.includes(i)) { g.deleteTexture(t); images.delete(i); }
    let t = images.get(image);
    if (!t) {
      images.set(image, (t = texture(g.TEXTURE1, g.LINEAR_MIPMAP_LINEAR)));
      g.pixelStorei(g.UNPACK_FLIP_Y_WEBGL, true);
      g.texImage2D(g.TEXTURE_2D, 0, g.RGBA, g.RGBA, g.UNSIGNED_BYTE, image);
      g.pixelStorei(g.UNPACK_FLIP_Y_WEBGL, false);
      g.generateMipmap(g.TEXTURE_2D);
    }
    return t;
  };

  // Shapes come four corners each: two triangles.
  const shapes = g.createVertexArray(), own = g.createVertexArray();
  const corners = g.createBuffer(), ownCorners = g.createBuffer(), order = g.createBuffer();
  for (const [array, buffer] of [[shapes, corners], [own, ownCorners]]) {
    g.bindVertexArray(array);
    g.bindBuffer(g.ARRAY_BUFFER, buffer);
    [2, 2, 4].forEach((n, i) => { g.enableVertexAttribArray(i); g.vertexAttribPointer(i, n, g.FLOAT, false, PER_CORNER * 4, [0, 8, 16][i]); });
    g.bindBuffer(g.ELEMENT_ARRAY_BUFFER, order);
  }
  let ordered = 0;
  const orderFor = (quads: number) => {
    if (quads <= ordered) return;
    ordered = Math.max(quads, ordered * 2, 4096);
    const o = new Uint32Array(ordered * 6);
    for (let i = 0; i < ordered; i++) o.set([0, 1, 2, 0, 2, 3].map((k) => i * 4 + k), i * 6);
    g.bufferData(g.ELEMENT_ARRAY_BUFFER, o, g.STATIC_DRAW);
  };

  const mode = (kind: number, adds: number) => {
    g.uniform1i(at.kind, kind);
    g.uniform1f(at.adds, adds);
    g.blendFunc(g.ONE, g.ONE_MINUS_SRC_ALPHA);
  };
  const bind = (unit: number, t: WebGLTexture) => { g.activeTexture(unit); g.bindTexture(g.TEXTURE_2D, t); };
  const quad = (points: number[][], mirrored: boolean, [r, gr, b, a]: number[]) => {
    const uv = [[0, 0], [0, 1], [1, 1], [1, 0]];
    g.bindVertexArray(own);
    g.bindBuffer(g.ARRAY_BUFFER, ownCorners);
    g.bufferData(g.ARRAY_BUFFER, new Float32Array(points.flatMap((p, i) => [...p, mirrored ? 1 - uv[i][0] : uv[i][0], uv[i][1], r, gr, b, a])), g.STREAM_DRAW);
    orderFor(1);
    g.uniform2f(at.moved, 0, 0);
    g.drawElements(g.TRIANGLES, 6, g.UNSIGNED_INT, 0);
  };

  const written = document.createElement('canvas');
  written.width = TEXT_W * TEXT;
  written.height = TEXT_H * TEXT;
  const pen = written.getContext('2d')!, writtenPicture = texture(g.TEXTURE1, g.LINEAR);
  let last = '';

  return {
    begin(data: Float32Array) {
      const { width, height } = g.canvas;
      g.viewport(0, 0, width, height);
      g.uniform2f(at.view, (VIEW_H * width) / height / 2, VIEW_H / 2);
      g.clearColor(6 / 255, 6 / 255, 8 / 255, 1);
      g.clear(g.COLOR_BUFFER_BIT);
      g.bindVertexArray(shapes);
      g.bindBuffer(g.ARRAY_BUFFER, corners);
      g.bufferData(g.ARRAY_BUFFER, data, g.STREAM_DRAW);
      orderFor(data.length / PER_CORNER / 4);
    },

    shapes(picture: number, adds: number, from: number, count: number, shakeX: number, shakeY: number) {
      if (!count) return;
      g.bindVertexArray(shapes);
      bind(g.TEXTURE0, pictures[picture]);
      mode(0, adds);
      g.uniform2f(at.moved, shakeX, shakeY);
      g.drawElements(g.TRIANGLES, (count / 4) * 6, g.UNSIGNED_INT, from * 6); // from corners = from/4 shapes × 6 × 4 bytes
    },

    /** The card, turned about its upright middle, then tilted; its back faces the player when it lies face down. */
    card(s: MomentScene, x: number, y: number, scale: number, turn: number, tilt: number, covered: boolean) {
      const faceDown = Math.cos(turn) < 0, image = faceDown ? s.back : s.card;
      const points = (size: number) => [[-1, -1], [-1, 1], [1, 1], [1, -1]].map(([h, v]) => {
        const px = (h * CARD_W * size * Math.cos(turn)) / 2, py = (v * CARD_H * size) / 2;
        return [x + px * Math.cos(tilt) - py * Math.sin(tilt), y + px * Math.sin(tilt) + py * Math.cos(tilt)];
      });
      bind(g.TEXTURE0, pictures[CARD_PICTURE]);
      if (image) bind(g.TEXTURE1, imageOf(image, [s.card, s.back]));
      mode(image ? 1 : 0, 0);
      quad(points(scale), faceDown, image ? [1, 1, 1, 1] : [0.15, 0.2, 0.29, 1]);
      if (covered) { mode(0, 0); quad(points(scale * 1.03), false, [4 / 255, 2 / 255, 10 / 255, 1]); }
    },

    /** "Card value" beside the card, and the value once it shows (size 0 = not yet). */
    value(text: string, size: number) {
      const now = size > 0 ? text + size.toFixed(3) : '';
      bind(g.TEXTURE1, writtenPicture);
      if (now !== last || !now) {
        last = now;
        pen.setTransform(TEXT, 0, 0, TEXT, (TEXT_W / 2) * TEXT, (TEXT_H / 2) * TEXT);
        pen.clearRect(-TEXT_W / 2, -TEXT_H / 2, TEXT_W, TEXT_H);
        pen.textAlign = 'center';
        pen.textBaseline = 'middle';
        pen.fillStyle = '#fff';
        pen.font = '600 48px "Segoe UI", sans-serif';
        pen.fillText('Card value', 0, -40);
        if (size > 0) {
          pen.translate(0, 40);
          pen.scale(size, size);
          pen.font = '900 84px "Segoe UI", sans-serif';
          pen.fillText(text, 0, 0);
        }
        g.pixelStorei(g.UNPACK_FLIP_Y_WEBGL, true);
        g.texImage2D(g.TEXTURE_2D, 0, g.RGBA, g.RGBA, g.UNSIGNED_BYTE, written);
        g.pixelStorei(g.UNPACK_FLIP_Y_WEBGL, false);
      }
      mode(2, 0);
      const l = TEXT_X - TEXT_W / 2, b = TEXT_Y - TEXT_H / 2;
      quad([[l, b], [l, b + TEXT_H], [l + TEXT_W, b + TEXT_H], [l + TEXT_W, b]], false, [1, 1, 1, 1]);
    },
  };
}
