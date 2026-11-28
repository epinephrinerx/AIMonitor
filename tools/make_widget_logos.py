"""Turn the service logos in assets/ into the transparent PNGs the widget draws (R-025).

Usage: python tools/make_widget_logos.py
Needs Pillow. Same clean-up as the ESP32 firmware's tools/make_logos.py, so both screens show the same marks:

- claude: full colour, the white around the rounded square becomes transparent
- codex: black on white, kept as an alpha mask only; the widget fills it with the theme's text colour
- antigravity: JPEG on white, the white is separated out into alpha
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ASSETS = ROOT / "assets"
OUT = ROOT / "src" / "AIMonitor.Presentation.Wpf" / "Assets" / "Logos"
SIZE = 64


def load_rgba(path: Path, white_is_clear: bool) -> Image.Image:
    img = Image.open(path).convert("RGBA")
    if white_is_clear:
        px = img.load()
        for y in range(img.height):
            for x in range(img.width):
                r, g, b, a = px[x, y]
                # Distance from white is the opacity; undo the blend with the white background.
                alpha = min(255, (255 - min(r, g, b)) * 3)
                if alpha == 0:
                    px[x, y] = (0, 0, 0, 0)
                    continue
                k = alpha / 255
                un = [max(0, min(255, round((c - 255 * (1 - k)) / k))) for c in (r, g, b)]
                px[x, y] = (*un, min(a, alpha))
    return img


def clear_outer_white(img: Image.Image) -> Image.Image:
    """White connected to the image edge becomes transparent; white inside the icon stays."""
    px = img.load()
    w, h = img.size
    stack = [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)]
    seen = set()
    while stack:
        x, y = stack.pop()
        if (x, y) in seen or not (0 <= x < w and 0 <= y < h):
            continue
        seen.add((x, y))
        r, g, b, a = px[x, y]
        if min(r, g, b) < 200:
            px[x, y] = (r, g, b, min(a, max(0, (255 - min(r, g, b)) * 4)))
            continue
        px[x, y] = (0, 0, 0, 0)
        stack += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    return img


def crop_square(img: Image.Image) -> Image.Image:
    box = img.getchannel("A").getbbox() or (0, 0, img.width, img.height)
    l, t, r, b = box
    side = max(r - l, b - t)
    cx, cy = (l + r) // 2, (t + b) // 2
    return img.crop((cx - side // 2, cy - side // 2, cx - side // 2 + side, cy - side // 2 + side))


def mask_from_dark(path: Path) -> Image.Image:
    img = Image.open(path).convert("RGBA")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            dark = 255 - (r + g + b) // 3
            px[x, y] = (0, 0, 0, a * dark // 255)
    return img


def save(name: str, img: Image.Image) -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    img.resize((SIZE, SIZE), Image.LANCZOS).save(OUT / f"{name}.png", optimize=True)


def main() -> None:
    save("claude", crop_square(clear_outer_white(load_rgba(ASSETS / "claude Icon.png", False))))
    save("codex", crop_square(mask_from_dark(ASSETS / "codex.png")))
    save("agy", crop_square(load_rgba(ASSETS / "antigravity.jpeg", True)))
    print(f"wrote {OUT}")


if __name__ == "__main__":
    main()
