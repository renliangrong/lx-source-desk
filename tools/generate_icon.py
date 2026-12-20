"""Generate the LxSourceDesk application icon (PNG + multi-size ICO)."""

from __future__ import annotations

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "assets"
SIZE = 1024
SS = 2
W = SIZE * SS


def s(value: float) -> int:
    return round(value * SS)


def make_gradient() -> Image.Image:
    """Midnight-blue to electric-blue to teal, with a soft glow behind the mark."""
    ys, xs = np.mgrid[0:W, 0:W].astype(np.float32)
    u = xs / (W - 1)
    v = ys / (W - 1)
    t = np.clip(0.46 * u + 0.54 * v, 0, 1)
    stops = [
        (0.00, (10, 20, 62)),
        (0.42, (24, 54, 174)),
        (0.74, (15, 126, 190)),
        (1.00, (10, 164, 167)),
    ]
    rgb = np.zeros((W, W, 3), dtype=np.float32)
    for (t0, c0), (t1, c1) in zip(stops, stops[1:]):
        mask = (t >= t0) & (t <= t1)
        local = (t[mask] - t0) / (t1 - t0)
        for channel in range(3):
            rgb[..., channel][mask] = c0[channel] + (c1[channel] - c0[channel]) * local
    rgb[..., 0][t > 1] = stops[-1][1][0]

    # Gentle light from the upper-left, a deeper vignette at the lower-right.
    light = np.exp(-(((u - 0.20) / 0.55) ** 2 + ((v - 0.12) / 0.48) ** 2))
    rgb += light[..., None] * np.array([16, 30, 56], dtype=np.float32)
    vignette = np.clip((u + v - 1.15) * 0.52, 0, 1)
    rgb *= (1 - vignette[..., None] * 0.16)
    rgb = np.clip(rgb, 0, 255).astype(np.uint8)
    image = Image.fromarray(rgb, "RGB").convert("RGBA")

    # Soft radial glow behind the ring/note.
    glow = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((s(235), s(215), s(790), s(770)), fill=(93, 224, 255, 64))
    glow = glow.filter(ImageFilter.GaussianBlur(s(74)))
    return Image.alpha_composite(image, glow)


def rotated_ellipse_points(
    cx: float, cy: float, rx: float, ry: float, angle_deg: float, count: int = 96
) -> list[tuple[int, int]]:
    angle = math.radians(angle_deg)
    ca, sa = math.cos(angle), math.sin(angle)
    points = []
    for i in range(count):
        a = 2 * math.pi * i / count
        x = rx * math.cos(a)
        y = ry * math.sin(a)
        points.append((s(cx + x * ca - y * sa), s(cy + x * sa + y * ca)))
    return points


def draw_glyph() -> Image.Image:
    """Two beamed notes inside two refresh arrows, drawn on a transparent 2x layer."""
    layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    white = (247, 252, 255, 255)
    aqua = (159, 246, 255, 255)
    aqua_soft = (191, 250, 255, 255)

    # Two clockwise refresh arcs.
    cx = cy = 512
    radius = 303
    stroke = 38
    bbox = (s(cx - radius), s(cy - radius), s(cx + radius), s(cy + radius))
    d.arc(bbox, start=198, end=315, fill=aqua, width=s(stroke))
    d.arc(bbox, start=18, end=135, fill=aqua_soft, width=s(stroke))

    # Rounded start caps.
    for theta in (198, 18):
        a = math.radians(theta)
        px = cx + radius * math.cos(a)
        py = cy + radius * math.sin(a)
        r = stroke / 2
        d.ellipse((s(px - r), s(py - r), s(px + r), s(py + r)), fill=aqua if theta == 198 else aqua_soft)

    # Arrowheads at the clockwise end of each arc.
    for theta, color in ((315, aqua), (135, aqua_soft)):
        a = math.radians(theta)
        px = cx + radius * math.cos(a)
        py = cy + radius * math.sin(a)
        tx, ty = -math.sin(a), math.cos(a)  # clockwise tangent
        nx, ny = math.cos(a), math.sin(a)
        tip = (px + tx * 47, py + ty * 47)
        base1 = (px - tx * 8 + nx * 34, py - ty * 8 + ny * 34)
        base2 = (px - tx * 8 - nx * 34, py - ty * 8 - ny * 34)
        d.polygon([(s(tip[0]), s(tip[1])), (s(base1[0]), s(base1[1])), (s(base2[0]), s(base2[1]))], fill=color)

    # Shadow for the notes.
    note = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    nd = ImageDraw.Draw(note)
    nd.polygon(rotated_ellipse_points(410, 618, 61, 45, -20), fill=white)
    nd.polygon(rotated_ellipse_points(600, 583, 61, 45, -20), fill=white)
    nd.rounded_rectangle((s(461), s(356), s(485), s(619)), radius=s(12), fill=white)
    nd.rounded_rectangle((s(651), s(320), s(675), s(584)), radius=s(12), fill=white)
    nd.polygon(
        [(s(470), s(356)), (s(666), s(318)), (s(666), s(374)), (s(470), s(414))],
        fill=white,
    )
    # Round the beam ends a little.
    nd.ellipse((s(450), s(351), s(490), s(391)), fill=white)
    nd.ellipse((s(646), s(313), s(686), s(353)), fill=white)

    alpha = note.getchannel("A")
    shadow_alpha = alpha.filter(ImageFilter.GaussianBlur(s(12)))
    shadow = Image.new("RGBA", (W, W), (3, 14, 45, 0))
    shadow.putalpha(shadow_alpha.point(lambda p: round(p * 0.46)))
    shadow = shadow.transform(shadow.size, Image.Transform.AFFINE, (1, 0, 0, 0, 1, -s(12)))
    layer = Image.alpha_composite(layer, shadow)
    layer = Image.alpha_composite(layer, note)
    return layer


def build_master() -> Image.Image:
    gradient = make_gradient()
    margin = 28
    radius = 224
    mask = Image.new("L", (W, W), 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle((s(margin), s(margin), s(SIZE - margin), s(SIZE - margin)), radius=s(radius), fill=255)

    tile = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    tile.paste(gradient, (0, 0), mask)

    # Subtle inner rim for depth.
    rim = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    rd = ImageDraw.Draw(rim)
    rd.rounded_rectangle(
        (s(margin + 3), s(margin + 3), s(SIZE - margin - 3), s(SIZE - margin - 3)),
        radius=s(radius - 3),
        outline=(255, 255, 255, 44),
        width=s(3),
    )
    tile = Image.alpha_composite(tile, rim)
    tile = Image.alpha_composite(tile, draw_glyph())
    return tile.resize((SIZE, SIZE), Image.Resampling.LANCZOS)


def main() -> None:
    ASSETS.mkdir(parents=True, exist_ok=True)
    master = build_master()
    master.save(ASSETS / "icon.png", optimize=True)
    ico_sizes = [16, 24, 32, 48, 64, 128, 256]
    master.save(ASSETS / "app.ico", format="ICO", sizes=[(n, n) for n in ico_sizes])

    # Small preview sheet for checking legibility at taskbar/list sizes.
    preview = Image.new("RGBA", (720, 180), (246, 247, 249, 255))
    x = 20
    for size in (128, 64, 48, 32, 24, 16):
        icon_small = master.resize((size, size), Image.Resampling.LANCZOS)
        preview.alpha_composite(icon_small, (x, 26 + (128 - size) // 2))
        x += size + 22
    preview.save(ASSETS / "icon-preview.png")
    print("wrote", ASSETS / "icon.png")
    print("wrote", ASSETS / "app.ico")
    print("wrote", ASSETS / "icon-preview.png")


if __name__ == "__main__":
    main()
