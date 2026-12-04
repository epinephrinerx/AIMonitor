"""Generate the MSIX tile and logo PNGs from assets/icon.ico (R-030, S6/G2).

Usage: python tools/make_msix_assets.py
Needs Pillow. Output goes to installer/msix/Assets and is committed; run it again only when the icon changes.
Backgrounds are transparent. The icon is centred and never stretched.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
ICON = ROOT / "assets" / "icon.ico"
OUT = ROOT / "installer" / "msix" / "Assets"

# file name -> (width, height); square files draw the icon edge to edge, wide ones centre it.
FILES = {
    "StoreLogo.png": (50, 50),
    "Square44x44Logo.png": (44, 44),
    "Square150x150Logo.png": (150, 150),
    "Wide310x150Logo.png": (310, 150),
    "Square310x310Logo.png": (310, 310),
}
for size in (16, 24, 32, 48, 256):
    FILES[f"Square44x44Logo.targetsize-{size}_altform-unplated.png"] = (size, size)


def largest_icon() -> Image.Image:
    with Image.open(ICON) as ico:
        biggest = max(ico.ico.sizes())
        return ico.ico.getimage(biggest).convert("RGBA")


def render(source: Image.Image, width: int, height: int) -> Image.Image:
    side = min(width, height)
    glyph = source.resize((side, side), Image.LANCZOS)
    canvas = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    canvas.paste(glyph, ((width - side) // 2, (height - side) // 2), glyph)
    return canvas


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    source = largest_icon()
    for name, (width, height) in FILES.items():
        render(source, width, height).save(OUT / name, optimize=True)
        print(f"{name} {width}x{height}")


if __name__ == "__main__":
    main()
