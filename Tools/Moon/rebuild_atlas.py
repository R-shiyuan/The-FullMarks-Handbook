"""Repack the checked-in Moon v5 PNG layers without browser/network dependencies.

Python 3 + Pillow. Default: read-only pixel comparison with the checked-in atlas.
--manifest-only writes Tools/Moon/atlas.json; --write also replaces MoonAtlas.png.
After --write, use Unity's Moon atlas refresh menu to import PNG and UV metadata.
Does not delete/recreate Unity assets or .meta files. Does not export source art.
"""
import argparse
import json
from pathlib import Path
from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Assets/Art/Moon/PrototypeV5"
MANIFEST = Path(__file__).with_name("atlas.json")
OFFSETS = {
    "City": (0, 160), "LampDoor-Done": (278, 164), "LampDoor": (304, 164),
    "Prop-0": (394, 88), "Prop-1": (754, 256), "Prop-2": (223, 360),
    "Roof": (103, 103), "Telescope-0": (449, 204),
    "Telescope-1": (836, 389), "Telescope-2": (311, 453),
}
for index in range(12):
    OFFSETS[f"Player-{index}"] = ({2: 451, 3: 450, 4: 451}.get(index, 453), 68)


def build():
    files = sorted(p for p in SOURCE.glob("*.png") if p.name != "MoonAtlas.png")
    if len(files) != 54:
        raise RuntimeError(f"Expected 54 source layers, found {len(files)}")
    entries = []
    for path in files:
        with Image.open(path) as image:
            entries.append((path, image.convert("RGBA")))
    entries.sort(key=lambda pair: pair[1].height, reverse=True)
    atlas = Image.new("RGBA", (4096, 4096))
    x = y = row = 0
    layers = []
    for path, image in entries:
        w, h = image.size
        if x + w + 2 > 4096:
            x = 0
            y += row + 2
            row = 0
        if y + h + 2 > 4096:
            raise RuntimeError("Atlas overflow")
        atlas.paste(image, (x, y))
        left, top = OFFSETS.get(path.stem, (0, 0))
        layers.append({"Name": path.stem, "X": left, "Y": top,
                       "Width": w, "Height": h,
                       "UV": {"x": x / 4096, "y": 1 - (y + h) / 4096,
                              "width": w / 4096, "height": h / 4096}})
        x += w + 2
        row = max(row, h)
    return atlas, {"Layers": layers}, y + row


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--manifest-only", action="store_true")
    modes.add_argument("--write", action="store_true")
    args = parser.parse_args()
    atlas, manifest, used = build()
    existing = SOURCE / "MoonAtlas.png"
    if not args.write:
        with Image.open(existing) as old:
            if old.size != atlas.size or ImageChops.difference(old.convert("RGBA"), atlas).getbbox(alpha_only=False):
                raise RuntimeError("Checked-in atlas differs from source PNG repack; no files changed")
    if args.write:
        atlas.save(existing)
    if args.write or args.manifest_only:
        MANIFEST.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    elif MANIFEST.exists():
        if json.loads(MANIFEST.read_text(encoding="utf-8")) != manifest:
            raise RuntimeError("Manifest differs; no files changed")
    print(f"54 layers; atlas 4096x4096; used height {used}; pixel comparison {'written' if args.write else 'passed'}")


if __name__ == "__main__":
    main()
