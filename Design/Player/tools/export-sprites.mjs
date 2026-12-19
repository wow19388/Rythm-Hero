import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const playerDir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(import.meta.url);
const { WIDTH, HEIGHT, animations, directions, drawSprite } = require('../assets/character.js');

function rasterContext(image) {
  let color = '#000000';
  let transform = { sx: 1, sy: 1, tx: 0, ty: 0 };
  const stack = [];
  return {
    get fillStyle() { return color; },
    set fillStyle(value) { color = value; },
    save() { stack.push({ ...transform, color }); },
    restore() { const previous = stack.pop(); if (previous) { transform = previous; color = previous.color; } },
    translate(x, y) { transform.tx += transform.sx * x; transform.ty += transform.sy * y; },
    scale(x, y) { transform.sx *= x; transform.sy *= y; },
    fillRect(x, y, width, height) {
      const channels = color.match(/^#([\da-f]{2})([\da-f]{2})([\da-f]{2})$/i);
      if (!channels) return;
      const rgba = [parseInt(channels[1], 16), parseInt(channels[2], 16), parseInt(channels[3], 16), 255];
      for (let py = 0; py < height; py++) for (let px = 0; px < width; px++) {
        const destX = Math.floor(transform.tx + transform.sx * (x + px + 0.5));
        const destY = Math.floor(transform.ty + transform.sy * (y + py + 0.5));
        if (destX < 0 || destX >= image.width || destY < 0 || destY >= image.height) continue;
        image.data.set(rgba, (destY * image.width + destX) * 4);
      }
    },
  };
}

function renderFrame(kind, frame, direction) {
  const image = { width: WIDTH, height: HEIGHT, data: new Uint8Array(WIDTH * HEIGHT * 4) };
  drawSprite(rasterContext(image), kind, frame, direction);
  return image;
}

const crcTable = new Uint32Array(256);
for (let n = 0; n < 256; n++) {
  let c = n;
  for (let k = 0; k < 8; k++) c = (c & 1) ? (0xedb88320 ^ (c >>> 1)) : (c >>> 1);
  crcTable[n] = c >>> 0;
}
function crc32(data) {
  let crc = 0xffffffff;
  for (const byte of data) crc = crcTable[(crc ^ byte) & 0xff] ^ (crc >>> 8);
  return (crc ^ 0xffffffff) >>> 0;
}
function pngChunk(type, data) {
  const name = Buffer.from(type, 'ascii');
  const length = Buffer.alloc(4); length.writeUInt32BE(data.length);
  const checksum = Buffer.alloc(4); checksum.writeUInt32BE(crc32(Buffer.concat([name, data])));
  return Buffer.concat([length, name, data, checksum]);
}
function writePng(filename, image) {
  const scanlines = Buffer.alloc((image.width * 4 + 1) * image.height);
  for (let y = 0; y < image.height; y++) {
    const row = y * (image.width * 4 + 1);
    scanlines[row] = 0;
    Buffer.from(image.data.buffer, image.data.byteOffset + y * image.width * 4, image.width * 4).copy(scanlines, row + 1);
  }
  const header = Buffer.alloc(13);
  header.writeUInt32BE(image.width, 0); header.writeUInt32BE(image.height, 4);
  header[8] = 8; header[9] = 6;
  fs.mkdirSync(path.dirname(filename), { recursive: true });
  fs.writeFileSync(filename, Buffer.concat([
    Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), pngChunk('IHDR', header),
    pngChunk('IDAT', zlib.deflateSync(scanlines)), pngChunk('IEND', Buffer.alloc(0)),
  ]));
}
function renderSheet(kind, direction) {
  const { frames } = animations[kind];
  const sheet = { width: WIDTH * frames, height: HEIGHT, data: new Uint8Array(WIDTH * frames * HEIGHT * 4) };
  for (let frame = 0; frame < frames; frame++) {
    const image = renderFrame(kind, frame, direction.id);
    for (let y = 0; y < HEIGHT; y++) {
      const sourceStart = y * WIDTH * 4;
      const targetStart = (y * sheet.width + frame * WIDTH) * 4;
      sheet.data.set(image.data.subarray(sourceStart, sourceStart + WIDTH * 4), targetStart);
    }
  }
  return sheet;
}

writePng(path.join(playerDir, 'assets', 'character', 'rio.png'), renderFrame('idle', 0, 'down'));
for (const [kind] of Object.entries(animations)) {
  for (const direction of directions) {
    writePng(path.join(playerDir, 'assets', 'animations', `${kind}-${direction.view}.png`), renderSheet(kind, direction));
  }
}
const manifest = {
  name: 'Rio',
  style: '16×16 neon pixel runner',
  frame: { width: WIDTH, height: HEIGHT, transparentBackground: true, layout: 'horizontal spritesheet' },
  directions,
  animations: Object.fromEntries(Object.entries(animations).map(([kind, spec]) => [kind, {
    label: spec.label, fps: spec.fps, frameCount: spec.frames,
    sheets: Object.fromEntries(directions.map(direction => [direction.id, `assets/animations/${kind}-${direction.view}.png`])),
  }])),
};
fs.writeFileSync(path.join(playerDir, 'animation-manifest.json'), `${JSON.stringify(manifest, null, 2)}\n`, 'utf8');
console.log(`Generated ${Object.keys(animations).length * directions.length} 16×16 animation sheets and Rio's character PNG.`);
