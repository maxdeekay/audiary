// Generates the iOS launch images (apple-touch-startup-image) in public/splash/ from
// public/icon-512.png, and prints the <link> tags that index.html needs. Run: npm run splash
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { deflateSync, inflateSync } from "node:zlib";

const ICON = new URL("../public/icon-512.png", import.meta.url);
const OUT_DIR = new URL("../public/splash/", import.meta.url);

// The app's background (--background in src/index.css).
const BACKGROUND = [0x09, 0x09, 0x0b];
// Share of the screen width that the icon takes up.
const ICON_SCALE = 0.28;

// Portrait CSS size and pixel ratio of each iPhone screen size.
const DEVICES = [
  { width: 375, height: 667, ratio: 2 }, // SE 2nd/3rd gen, 8
  { width: 414, height: 736, ratio: 3 }, // 8 Plus
  { width: 375, height: 812, ratio: 3 }, // X, XS, 11 Pro, 12 mini, 13 mini
  { width: 414, height: 896, ratio: 2 }, // XR, 11
  { width: 414, height: 896, ratio: 3 }, // XS Max, 11 Pro Max
  { width: 390, height: 844, ratio: 3 }, // 12, 13, 14, 16e
  { width: 428, height: 926, ratio: 3 }, // 12 Pro Max, 13 Pro Max, 14 Plus
  { width: 393, height: 852, ratio: 3 }, // 14 Pro, 15, 15 Pro, 16
  { width: 430, height: 932, ratio: 3 }, // 14 Pro Max, 15 Plus, 15 Pro Max, 16 Plus
  { width: 402, height: 874, ratio: 3 }, // 16 Pro, 17, 17 Pro
  { width: 420, height: 912, ratio: 3 }, // Air
  { width: 440, height: 956, ratio: 3 }, // 16 Pro Max, 17 Pro Max
];

const SIGNATURE = Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]);

const CRC_TABLE = Array.from({ length: 256 }, (_, n) => {
  let c = n;
  for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
  return c >>> 0;
});

function crc32(buffer) {
  let c = 0xffffffff;
  for (const byte of buffer) c = CRC_TABLE[(c ^ byte) & 0xff] ^ (c >>> 8);
  return (c ^ 0xffffffff) >>> 0;
}

// Reads an 8-bit RGB, non-interlaced PNG into a flat RGB array.
function decodePng(file) {
  let offset = 8;
  let width, height;
  const idat = [];
  while (offset < file.length) {
    const length = file.readUInt32BE(offset);
    const type = file.toString("ascii", offset + 4, offset + 8);
    const data = file.subarray(offset + 8, offset + 8 + length);
    if (type === "IHDR") {
      width = data.readUInt32BE(0);
      height = data.readUInt32BE(4);
      if (data[8] !== 8 || data[9] !== 2 || data[12] !== 0) {
        throw new Error("Expected an 8-bit RGB, non-interlaced PNG");
      }
    } else if (type === "IDAT") {
      idat.push(data);
    }
    offset += length + 12;
  }

  const raw = inflateSync(Buffer.concat(idat));
  const stride = width * 3;
  const pixels = new Uint8Array(stride * height);
  for (let y = 0; y < height; y++) {
    const filter = raw[y * (stride + 1)];
    const row = y * stride;
    for (let x = 0; x < stride; x++) {
      const value = raw[y * (stride + 1) + 1 + x];
      const a = x >= 3 ? pixels[row + x - 3] : 0;
      const b = y > 0 ? pixels[row - stride + x] : 0;
      const c = x >= 3 && y > 0 ? pixels[row - stride + x - 3] : 0;
      let predictor = 0;
      if (filter === 1) predictor = a;
      else if (filter === 2) predictor = b;
      else if (filter === 3) predictor = (a + b) >> 1;
      else if (filter === 4) {
        const p = a + b - c;
        const pa = Math.abs(p - a);
        const pb = Math.abs(p - b);
        const pc = Math.abs(p - c);
        predictor = pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
      }
      pixels[row + x] = (value + predictor) & 0xff;
    }
  }
  return { width, height, pixels };
}

function chunk(type, data) {
  const body = Buffer.concat([Buffer.from(type, "ascii"), data]);
  const length = Buffer.alloc(4);
  length.writeUInt32BE(data.length);
  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(body));
  return Buffer.concat([length, body, crc]);
}

function encodePng(width, height, pixels) {
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header[8] = 8;
  header[9] = 2;
  const stride = width * 3;
  const raw = Buffer.alloc((stride + 1) * height);
  for (let y = 0; y < height; y++) {
    raw.set(pixels.subarray(y * stride, (y + 1) * stride), y * (stride + 1) + 1);
  }
  return Buffer.concat([
    SIGNATURE,
    chunk("IHDR", header),
    chunk("IDAT", deflateSync(raw, { level: 9 })),
    chunk("IEND", Buffer.alloc(0)),
  ]);
}

// Box-filter downscale of a square RGB image, weighting partly covered source pixels.
function downscale(source, size, target) {
  const scale = size / target;
  const out = new Uint8Array(target * target * 3);
  for (let ty = 0; ty < target; ty++) {
    for (let tx = 0; tx < target; tx++) {
      const sum = [0, 0, 0];
      let total = 0;
      for (let sy = Math.floor(ty * scale); sy < Math.ceil((ty + 1) * scale); sy++) {
        const wy = Math.min(sy + 1, (ty + 1) * scale) - Math.max(sy, ty * scale);
        for (let sx = Math.floor(tx * scale); sx < Math.ceil((tx + 1) * scale); sx++) {
          const wx = Math.min(sx + 1, (tx + 1) * scale) - Math.max(sx, tx * scale);
          const i = (sy * size + sx) * 3;
          for (let c = 0; c < 3; c++) sum[c] += source[i + c] * wx * wy;
          total += wx * wy;
        }
      }
      for (let c = 0; c < 3; c++) out[(ty * target + tx) * 3 + c] = Math.round(sum[c] / total);
    }
  }
  return out;
}

const icon = decodePng(readFileSync(ICON));

// The icon has its own, slightly lighter background; swap it for the app's so no square shows.
const iconBackground = icon.pixels.subarray(0, 3);
const mark = new Uint8Array(icon.pixels);
for (let i = 0; i < mark.length; i += 3) {
  const distance = Math.max(
    ...[0, 1, 2].map((c) => Math.abs(mark[i + c] - iconBackground[c])),
  );
  if (distance <= 8) mark.set(BACKGROUND, i);
}

mkdirSync(OUT_DIR, { recursive: true });
const links = [];
for (const { width, height, ratio } of DEVICES) {
  const pixelWidth = width * ratio;
  const pixelHeight = height * ratio;
  const iconSize = Math.round(pixelWidth * ICON_SCALE);
  const scaled = downscale(mark, icon.width, iconSize);

  const pixels = new Uint8Array(pixelWidth * pixelHeight * 3);
  for (let i = 0; i < pixels.length; i += 3) pixels.set(BACKGROUND, i);
  const left = Math.round((pixelWidth - iconSize) / 2);
  const top = Math.round((pixelHeight - iconSize) / 2);
  for (let y = 0; y < iconSize; y++) {
    pixels.set(
      scaled.subarray(y * iconSize * 3, (y + 1) * iconSize * 3),
      ((top + y) * pixelWidth + left) * 3,
    );
  }

  const name = `splash-${pixelWidth}x${pixelHeight}.png`;
  writeFileSync(new URL(name, OUT_DIR), encodePng(pixelWidth, pixelHeight, pixels));
  links.push(
    `<link rel="apple-touch-startup-image" href="/splash/${name}" media="(device-width: ${width}px) and (device-height: ${height}px) and (-webkit-device-pixel-ratio: ${ratio}) and (orientation: portrait)" />`,
  );
}

console.log(links.join("\n"));
