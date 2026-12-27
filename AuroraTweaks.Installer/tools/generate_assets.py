#!/usr/bin/env python3
"""Generate Aurora Tweaks installer artwork (monochrome only, standard library only).

Creates:
  Assets/wizard.bmp        164x314 24-bit BMP (left wizard panel)
  Assets/wizard-small.bmp  55x55   24-bit BMP (top-right wizard panel)
  Assets/setup.ico         multi-size 32-bit ICO (16, 32, 48, 64, 256)

Usage: python3 tools/generate_assets.py [--preview DIR]
"""
from __future__ import annotations

import argparse
import math
import struct
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "Assets"

# Palette (grayscale values; the app uses the same monochrome design).
BG_DEEP = 10       # #0A0A0A
BG_PANEL = 20      # #141414
BORDER = 42        # #2A2A2A
MUTED = 110        # #6E6E6E
SECONDARY = 160    # #A0A0A0
WHITE = 255

# 5x7 bitmap glyphs. '#' = foreground, '.' = background.
FONT = {
    "A": [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
    "B": ["####.", "#...#", "#...#", "####.", "#...#", "#...#", "####."],
    "C": [".####", "#....", "#....", "#....", "#....", "#....", ".####"],
    "D": ["####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####."],
    "E": ["#####", "#....", "#....", "####.", "#....", "#....", "#####"],
    "F": ["#####", "#....", "#....", "####.", "#....", "#....", "#...."],
    "G": [".####", "#....", "#....", "#.###", "#...#", "#...#", ".###."],
    "H": ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
    "I": ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####"],
    "J": ["..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.."],
    "K": ["#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#"],
    "L": ["#....", "#....", "#....", "#....", "#....", "#....", "#####"],
    "M": ["#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#"],
    "N": ["#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#"],
    "O": [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
    "P": ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."],
    "Q": [".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#"],
    "R": ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"],
    "S": [".####", "#....", "#....", ".###.", "....#", "....#", "####."],
    "T": ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
    "U": ["#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
    "V": ["#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.."],
    "W": ["#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#"],
    "X": ["#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#"],
    "Y": ["#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.."],
    "Z": ["#####", "....#", "...#.", "..#..", ".#...", "#....", "#####"],
    "0": [".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###."],
    "1": ["..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###."],
    "2": [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"],
    "3": ["####.", "....#", "....#", ".###.", "....#", "....#", "####."],
    "4": ["...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#."],
    "5": ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."],
    "6": [".###.", "#....", "#....", "####.", "#...#", "#...#", ".###."],
    "7": ["#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..."],
    "8": [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."],
    "9": [".###.", "#...#", "#...#", ".####", "....#", "....#", ".###."],
    ".": [".....", ".....", ".....", ".....", ".....", ".##..", ".##.."],
    ",": [".....", ".....", ".....", ".....", ".##..", ".##..", ".#..."],
    "-": [".....", ".....", ".....", "#####", ".....", ".....", "....."],
    " ": [".....", ".....", ".....", ".....", ".....", ".....", "....."],
}


class GrayCanvas:
    """Supersampled grayscale canvas. Shapes use logical pixel coordinates."""

    def __init__(self, width: int, height: int, background: int = BG_DEEP, scale: int = 4):
        self.width = width
        self.height = height
        self.s = scale
        self.W = width * scale
        self.H = height * scale
        self.data = bytearray([background]) * (self.W * self.H)

    # -- pixel access -------------------------------------------------------
    def _paint(self, ix: int, iy: int, value: int, alpha: float = 1.0) -> None:
        if ix < 0 or iy < 0 or ix >= self.W or iy >= self.H or alpha <= 0:
            return
        idx = iy * self.W + ix
        if alpha >= 1.0:
            self.data[idx] = max(0, min(255, int(value)))
        else:
            a = min(1.0, alpha)
            self.data[idx] = max(0, min(255, int(round(self.data[idx] * (1 - a) + value * a))))

    # -- primitives ---------------------------------------------------------
    def fill_rect(self, x: float, y: float, w: float, h: float, value: int, alpha: float = 1.0) -> None:
        s = self.s
        x0, y0 = max(0, int(math.floor(x * s))), max(0, int(math.floor(y * s)))
        x1, y1 = min(self.W, int(math.ceil((x + w) * s))), min(self.H, int(math.ceil((y + h) * s)))
        if alpha >= 1.0:
            row = bytes([value]) * max(0, x1 - x0)
            for iy in range(y0, y1):
                start = iy * self.W + x0
                self.data[start:start + (x1 - x0)] = row
        else:
            for iy in range(y0, y1):
                base = iy * self.W
                for ix in range(x0, x1):
                    self._paint(ix, iy, value, alpha)

    def circle(self, cx: float, cy: float, radius: float, value: int, thickness: float | None = None,
               alpha: float = 1.0, a0: float | None = None, a1: float | None = None) -> None:
        """Filled circle, or a ring when thickness is set. Angles in degrees, clockwise from +x."""
        s = self.s
        hx, hy, hr = cx * s, cy * s, radius * s
        inner = 0.0 if thickness is None else max(0.0, hr - thickness * s)
        x0, x1 = max(0, int(math.floor(hx - hr - 1))), min(self.W - 1, int(math.ceil(hx + hr + 1)))
        y0, y1 = max(0, int(math.floor(hy - hr - 1))), min(self.H - 1, int(math.ceil(hy + hr + 1)))
        use_arc = a0 is not None and a1 is not None
        for iy in range(y0, y1 + 1):
            dy = iy + 0.5 - hy
            for ix in range(x0, x1 + 1):
                dx = ix + 0.5 - hx
                d = math.hypot(dx, dy)
                if d > hr or d < inner:
                    continue
                if use_arc:
                    ang = math.degrees(math.atan2(dy, dx)) % 360.0
                    start, end = a0 % 360.0, a1 % 360.0
                    inside = (start <= ang <= end) if start <= end else (ang >= start or ang <= end)
                    if not inside:
                        continue
                self._paint(ix, iy, value, alpha)

    def line(self, x0: float, y0: float, x1: float, y1: float, width: float, value: int, alpha: float = 1.0) -> None:
        s = self.s
        ax, ay, bx, by = x0 * s, y0 * s, x1 * s, y1 * s
        half = width * s / 2.0
        minx, maxx = int(math.floor(min(ax, bx) - half - 1)), int(math.ceil(max(ax, bx) + half + 1))
        miny, maxy = int(math.floor(min(ay, by) - half - 1)), int(math.ceil(max(ay, by) + half + 1))
        dx, dy = bx - ax, by - ay
        length_sq = dx * dx + dy * dy
        for iy in range(max(0, miny), min(self.H, maxy + 1)):
            py = iy + 0.5
            for ix in range(max(0, minx), min(self.W, maxx + 1)):
                px = ix + 0.5
                if length_sq == 0:
                    dist = math.hypot(px - ax, py - ay)
                else:
                    t = max(0.0, min(1.0, ((px - ax) * dx + (py - ay) * dy) / length_sq))
                    dist = math.hypot(px - (ax + t * dx), py - (ay + t * dy))
                if dist <= half:
                    self._paint(ix, iy, value, alpha)

    def polygon(self, points: list[tuple[float, float]], value: int, alpha: float = 1.0) -> None:
        s = self.s
        pts = [(x * s, y * s) for x, y in points]
        miny = max(0, int(math.floor(min(y for _, y in pts))))
        maxy = min(self.H - 1, int(math.ceil(max(y for _, y in pts))))
        n = len(pts)
        for iy in range(miny, maxy + 1):
            y = iy + 0.5
            xs = []
            for i in range(n):
                x1, y1 = pts[i]
                x2, y2 = pts[(i + 1) % n]
                if (y1 <= y < y2) or (y2 <= y < y1):
                    xs.append(x1 + (y - y1) * (x2 - x1) / (y2 - y1))
            xs.sort()
            for i in range(0, len(xs) - 1, 2):
                for ix in range(max(0, int(math.ceil(xs[i] - 0.5))), min(self.W, int(math.floor(xs[i + 1] - 0.5)) + 1)):
                    self._paint(ix, iy, value, alpha)

    def text(self, text: str, y: float, scale: float, value: int, spacing: float = 1.0,
             align: str = "center", x: float | None = None, width: float | None = None) -> None:
        text = text.upper()
        glyph_w = 5 * scale
        advance = glyph_w + spacing * scale
        total_w = len(text) * advance - spacing * scale
        if align == "center":
            left = x if x is not None else ((width if width is not None else self.width) - total_w) / 2.0
        elif align == "right":
            left = (x if x is not None else 0) - total_w
        else:
            left = x if x is not None else 0
        for ci, ch in enumerate(text):
            glyph = FONT.get(ch, FONT[" "])
            gx = left + ci * advance
            for row, line in enumerate(glyph):
                for col, pixel in enumerate(line):
                    if pixel == "#":
                        self.fill_rect(gx + col * scale, y + row * scale, scale, scale, value)

    # -- output -------------------------------------------------------------
    def downsample(self, width: int | None = None, height: int | None = None) -> list[list[int]]:
        s = self.s
        out_w, out_h = width or self.width, height or self.height
        result: list[list[int]] = []
        area = s * s
        for oy in range(out_h):
            row = []
            for ox in range(out_w):
                total = 0
                base_x, base_y = ox * s, oy * s
                for sy in range(s):
                    start = (base_y + sy) * self.W + base_x
                    total += sum(self.data[start:start + s])
                row.append(int(round(total / area)))
            result.append(row)
        return result


def write_bmp24(path: Path, pixels: list[list[int]]) -> None:
    height = len(pixels)
    width = len(pixels[0])
    row_padding = (4 - (width * 3) % 4) % 4
    row_size = width * 3 + row_padding
    image_size = row_size * height
    file_size = 54 + image_size
    header = struct.pack("<2sIHHI", b"BM", file_size, 0, 0, 54)
    dib = struct.pack("<IiiHHIIiiII", 40, width, height, 1, 24, 0, image_size, 2835, 2835, 0, 0)
    body = bytearray()
    for row in reversed(pixels):
        for value in row:
            body += bytes((value, value, value))
        body += b"\x00" * row_padding
    path.write_bytes(header + dib + bytes(body))


def write_png(path: Path, pixels: list[list[int]]) -> None:
    """Small PNG writer for previews only."""
    height, width = len(pixels), len(pixels[0])

    def chunk(tag: bytes, data: bytes) -> bytes:
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    raw = bytearray()
    for row in pixels:
        raw.append(0)
        for value in row:
            raw += bytes((value, value, value))
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0))
    png += chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + chunk(b"IEND", b"")
    path.write_bytes(png)


# --------------------------------------------------------------------------- artwork

def aurora_ribbon(canvas: GrayCanvas, y_mid: float, amplitude: float, frequency: float, phase: float,
                  thickness: float, value: int, strength: float) -> None:
    """Soft horizontal aurora band made from vertical translucent columns."""
    step = 0.25
    x = 0.0
    while x <= canvas.width:
        center = y_mid + amplitude * math.sin((x / canvas.width) * math.tau * frequency + phase) \
                 + amplitude * 0.35 * math.sin((x / canvas.width) * math.tau * frequency * 2.3 + phase * 1.7)
        half = thickness * (0.72 + 0.28 * math.sin(x * 0.07 + phase))
        canvas.fill_rect(x, center - half, step, half * 2, value, strength)
        x += step


def render_wizard() -> list[list[int]]:
    canvas = GrayCanvas(164, 314, BG_DEEP, scale=4)

    # Subtle dark frame and inner panel glow.
    canvas.fill_rect(0, 0, 164, 1, BORDER)
    canvas.fill_rect(0, 0, 1, 314, BORDER)
    canvas.fill_rect(163, 0, 1, 314, BORDER)
    canvas.fill_rect(0, 313, 164, 1, BORDER)
    canvas.fill_rect(12, 12, 140, 290, BG_PANEL, 0.55)

    # Aurora bands behind the emblem.
    aurora_ribbon(canvas, 128, 15, 1.05, 0.4, 13, 125, 0.16)
    aurora_ribbon(canvas, 156, 21, 0.80, 2.1, 17, 165, 0.13)
    aurora_ribbon(canvas, 190, 14, 1.35, 4.0, 12, 90, 0.11)

    # Header wordmark.
    canvas.text("AURORA", 34, 3.0, WHITE, spacing=1.6, width=164)
    canvas.text("TWEAKS", 64, 1.7, SECONDARY, spacing=3.2, width=164)

    # Thin dividers.
    canvas.fill_rect(24, 86, 116, 0.6, BORDER)
    canvas.fill_rect(63, 88, 38, 0.6, MUTED)

    # Emblem: ring, orbit arcs, and a geometric A.
    cx, cy = 82.0, 166.0
    canvas.circle(cx, cy, 55, 54, thickness=0.8, alpha=0.9)
    canvas.circle(cx, cy, 49, WHITE, thickness=1.6)
    canvas.circle(cx, cy, 42, 88, thickness=0.9, a0=205, a1=330)
    canvas.circle(cx, cy, 42, 88, thickness=0.9, a0=25, a1=150)
    canvas.circle(cx, cy, 57, 120, thickness=1.0, a0=250, a1=292)
    canvas.circle(cx, cy, 57, 120, thickness=1.0, a0=70, a1=112)

    # Big A: two legs and a crossbar, kept inside the ring.
    apex = (cx, cy - 34)
    canvas.line(apex[0], apex[1], cx - 26, cy + 33, 9.0, WHITE)
    canvas.line(apex[0], apex[1], cx + 26, cy + 33, 9.0, WHITE)
    canvas.line(cx - 16.5, cy + 15, cx + 16.5, cy + 15, 6.5, WHITE)
    # Apex cap and feet trim.
    canvas.circle(apex[0], apex[1], 4.5, WHITE)
    canvas.fill_rect(cx - 31, cy + 33, 11, 2.0, SECONDARY)
    canvas.fill_rect(cx + 20, cy + 33, 11, 2.0, SECONDARY)

    # Lower section: brand tagline.
    canvas.fill_rect(24, 240, 116, 0.6, BORDER)
    canvas.text("TUNE. DEBLOAT.", 252, 1.8, SECONDARY, spacing=1.0, width=164)
    canvas.text("DOMINATE.", 274, 1.8, WHITE, spacing=2.0, width=164)
    canvas.fill_rect(66, 297, 32, 0.7, MUTED)

    return canvas.downsample()


def render_small() -> list[list[int]]:
    canvas = GrayCanvas(55, 55, BG_DEEP, scale=8)
    cx = cy = 27.5
    canvas.circle(cx, cy, 25.5, 38, thickness=0.8)
    canvas.circle(cx, cy, 21.5, WHITE, thickness=1.7)
    canvas.circle(cx, cy, 18.0, 120, thickness=0.8, a0=200, a1=340)
    canvas.line(cx, cy - 13, cx - 11.5, cy + 15, 4.2, WHITE)
    canvas.line(cx, cy - 13, cx + 11.5, cy + 15, 4.2, WHITE)
    canvas.line(cx - 7.5, cy + 7, cx + 7.5, cy + 7, 3.1, WHITE)
    canvas.circle(cx, cy - 13, 2.1, WHITE)
    return canvas.downsample()


def render_icon_rgba(size: int) -> tuple[list[list[int]], list[list[int]]]:
    """Returns (gray, alpha) arrays for a transparent circular icon."""
    scale = max(8, 256 // size)
    canvas = GrayCanvas(size, size, BG_DEEP, scale=scale)
    mask = GrayCanvas(size, size, 0, scale=scale)
    c = size / 2.0
    outer = size * 0.48
    mask.circle(c, c, outer, 255)
    canvas.circle(c, c, outer, BG_DEEP)
    canvas.circle(c, c, size * 0.36, WHITE, thickness=max(0.065 * size, 1.15))
    canvas.circle(c, c, size * 0.30, 150, thickness=max(0.022 * size, 0.6), a0=205, a1=335)
    stroke = max(0.105 * size, 1.5)
    apex = (c, c - size * 0.20)
    canvas.line(apex[0], apex[1], c - size * 0.16, c + size * 0.21, stroke, WHITE)
    canvas.line(apex[0], apex[1], c + size * 0.16, c + size * 0.21, stroke, WHITE)
    canvas.line(c - size * 0.10, c + size * 0.08, c + size * 0.10, c + size * 0.08, stroke * 0.74, WHITE)
    canvas.circle(apex[0], apex[1], stroke * 0.55, WHITE)
    return canvas.downsample(), mask.downsample()


def write_ico(path: Path, sizes: tuple[int, ...] = (16, 32, 48, 64, 256)) -> None:
    images: list[tuple[int, bytes]] = []
    for size in sizes:
        gray, alpha = render_icon_rgba(size)
        # BITMAPINFOHEADER with height doubled for XOR + AND mask.
        header = struct.pack("<IiiHHIIiiII", 40, size, size * 2, 1, 32, 0, 0, 0, 0, 0, 0)
        xor = bytearray()
        for y in range(size - 1, -1, -1):
            for x in range(size):
                v = gray[y][x]
                a = alpha[y][x]
                if a < 16:
                    v, a = 0, 0
                xor += bytes((v, v, v, a))  # B, G, R, A
        and_row_bytes = ((size + 31) // 32) * 4
        and_mask = bytearray()
        for y in range(size - 1, -1, -1):
            row = bytearray(and_row_bytes)
            for x in range(size):
                if alpha[y][x] < 128:
                    row[x // 8] |= 0x80 >> (x % 8)
            and_mask += row
        images.append((size, header + bytes(xor) + bytes(and_mask)))

    out = bytearray(struct.pack("<HHH", 0, 1, len(images)))
    offset = 6 + 16 * len(images)
    for size, data in images:
        wh = 0 if size >= 256 else size
        out += struct.pack("<BBBBHHII", wh, wh, 0, 0, 1, 32, len(data), offset)
        offset += len(data)
    for _, data in images:
        out += data
    path.write_bytes(out)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", type=Path, default=None, help="Write PNG previews to this folder")
    args = parser.parse_args()

    ASSETS.mkdir(parents=True, exist_ok=True)
    wizard = render_wizard()
    small = render_small()
    write_bmp24(ASSETS / "wizard.bmp", wizard)
    write_bmp24(ASSETS / "wizard-small.bmp", small)
    write_ico(ASSETS / "setup.ico")

    if args.preview:
        args.preview.mkdir(parents=True, exist_ok=True)
        write_png(args.preview / "wizard.png", wizard)
        write_png(args.preview / "wizard-small.png", small)
        gray, alpha = render_icon_rgba(256)
        icon_preview = [[int(gray[y][x] * (alpha[y][x] / 255.0) + 245 * (1 - alpha[y][x] / 255.0)) for x in range(256)] for y in range(256)]
        write_png(args.preview / "setup-icon.png", icon_preview)

    for name, expected in (("wizard.bmp", (164, 314)), ("wizard-small.bmp", (55, 55))):
        data = (ASSETS / name).read_bytes()
        width, height, planes, bits = struct.unpack_from("<iiHH", data, 18)
        assert data[:2] == b"BM" and (width, height) == expected and bits == 24 and planes == 1, name
        print(f"{name}: {width}x{height}, {bits}-bit, {len(data)} bytes")
    ico = (ASSETS / "setup.ico").read_bytes()
    reserved, kind, count = struct.unpack_from("<HHH", ico, 0)
    assert reserved == 0 and kind == 1 and count >= 4
    print(f"setup.ico: {count} images, {len(ico)} bytes")


if __name__ == "__main__":
    main()
