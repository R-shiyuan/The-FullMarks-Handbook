"""Extract Student animation frames from the supplied sheets (Pillow required).
Run from the repository root. Originals are copied once, never modified.
Cleaning keeps the main opaque component plus a 2px antialiased edge;
all source rectangles, alignment anchors and scales are recorded in Sources/frames.json.
"""
from pathlib import Path
from collections import deque
import json
import shutil
import sys
from PIL import Image, ImageFilter, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Assets/Art/Characters/Student'
SOURCE = Path(sys.argv[1]) if len(sys.argv) > 1 else None
SHEETS = {'WalkSheet.png': '走路.png', 'ActionSheet.png': '跑步跳跃受击爬梯.png', 'TopDownSheet.png': '俯视.png'}


def clean(frame):
    alpha = frame.getchannel('A')
    w, h = frame.size
    values = bytes(alpha.get_flattened_data())
    seen = bytearray(w * h)
    largest = []
    for pos, value in enumerate(values):
        if value < 32 or seen[pos]:
            continue
        seen[pos] = 1
        queue = deque([pos])
        component = []
        while queue:
            p = queue.popleft()
            component.append(p)
            x, y = p % w, p // w
            for n in (p - 1 if x else -1, p + 1 if x + 1 < w else -1,
                      p - w if y else -1, p + w if y + 1 < h else -1):
                if n >= 0 and not seen[n] and values[n] >= 32:
                    seen[n] = 1
                    queue.append(n)
        if len(component) > len(largest):
            largest = component
    if not largest:
        raise ValueError('No character component')
    mask = Image.new('L', frame.size)
    data = bytearray(w * h)
    for p in largest:
        data[p] = 255
    mask.frombytes(bytes(data))
    # Keep original antialiasing, not a thresholded cutout.
    mask = mask.filter(ImageFilter.MaxFilter(5))
    original = frame.copy()
    original.putalpha(Image.composite(alpha, Image.new('L', frame.size), mask))
    return original, mask.getbbox(), len(largest)


if SOURCE:
    (OUT / 'Sources').mkdir(parents=True, exist_ok=True)
    for dest, name in SHEETS.items():
        target = OUT / 'Sources' / dest
        if not target.exists():
            shutil.copyfile(SOURCE / name, target)
for name in SHEETS:
    if not (OUT / 'Sources' / name).exists():
        raise SystemExit('Pass the source artwork directory on first run.')
(OUT / 'Sprites').mkdir(parents=True, exist_ok=True)
frames = []
# Rectangles are explicit: the sheets are not uniform cell grids.
walk_cols = [(100, 370), (405, 685), (715, 985)]
walk_rows = [(0, 375, 'Front'), (375, 730, 'Back'), (730, 1100, 'Left')]
for y0, y1, direction in walk_rows:
    for i, (x0, x1) in enumerate(walk_cols):
        frames.append((f'{direction}_Walk_{i}', 'WalkSheet.png', (x0, y0, x1, y1), 1.0, None))
run_cols = [(90, 260), (260, 440), (450, 615), (620, 800)]
for i in range(4):
    x0, x1 = run_cols[i]
    direction = 'Front' if i < 2 else 'Back'
    frames.append((f'{direction}_Run_{i % 2}', 'ActionSheet.png', (x0, 0, x1, 237), 1.5, None))
for i, (x0, x1) in enumerate([(90, 275), (275, 445)]):
    frames.append((f'Left_Run_{i}', 'ActionSheet.png', (x0, 237, x1, 470), 1.5, None))
# Top-down frames share head-center alignment, not a feet/bottom pivot.
for i, (rect, anchor) in enumerate([
    ((100, 45, 670, 700), (400, 330)),
    ((780, 45, 1310, 700), (1075, 330)),
    ((1475, 45, 2040, 700), (1760, 330)),
]):
    frames.append((f'TopDown_Walk_{i}', 'TopDownSheet.png', rect, .55, anchor))

manifest = {'canvas': [448, 448], 'pixelsPerUnit': 100, 'sidePivot': [224, 16],
            'topDownPivot': [224, 224], 'frames': [],
            'unverifiedActions': ['Jump', 'Hit', 'Climb'],
            'notes': 'Right-facing animations mirror Left via SpriteRenderer.flipX. Top-down has one authored orientation only.'}
thumbs = []
for name, source, rect, scale, anchor in frames:
    image = Image.open(OUT / 'Sources' / source).convert('RGBA')
    frame, bbox, area = clean(image.crop(rect))
    if not bbox:
        raise ValueError(name)
    # Use the high-alpha character silhouette for alignment, not isolated low-alpha dust.
    silhouette = frame.getchannel('A').point(lambda a: 255 if a >= 32 else 0).getbbox()
    if anchor is None:
        local_anchor = ((silhouette[0] + silhouette[2]) / 2, silhouette[3])
        dest_anchor = (224, 432)
    else:
        local_anchor = (anchor[0] - rect[0], anchor[1] - rect[1])
        dest_anchor = (224, 224)
    frame = frame.crop(bbox)
    local_anchor = (local_anchor[0] - bbox[0], local_anchor[1] - bbox[1])
    resized = frame.resize((round(frame.width * scale), round(frame.height * scale)), Image.Resampling.LANCZOS)
    position = (round(dest_anchor[0] - local_anchor[0] * scale), round(dest_anchor[1] - local_anchor[1] * scale))
    if position[0] < 0 or position[1] < 0 or position[0] + resized.width > 448 or position[1] + resized.height > 448:
        raise ValueError(f'Frame canvas clipping: {name} {position} {resized.size}')
    canvas = Image.new('RGBA', (448, 448))
    canvas.alpha_composite(resized, position)
    canvas.save(OUT / 'Sprites' / (name + '.png'))
    manifest['frames'].append({'name': name, 'source': source, 'rectTopLeft': rect, 'scale': scale,
                               'cleanBoundsInCrop': bbox, 'anchorInCleanBounds': local_anchor,
                               'destinationAnchorTopLeft': dest_anchor,
                               'opaqueComponentPixels': area})
    thumb = Image.new('RGB', (180, 210), '#d6dbe4')
    preview = canvas.resize((180, 180), Image.Resampling.LANCZOS)
    thumb.paste(preview, (0, 0), preview)
    ImageDraw.Draw(thumb).text((5, 187), name, fill='black')
    thumbs.append(thumb)
    print(name, silhouette, area)
(OUT / 'Sources' / 'frames.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
contact = Image.new('RGB', (180 * 6, 210 * 3), '#f0f0f0')
for i, thumb in enumerate(thumbs):
    contact.paste(thumb, ((i % 6) * 180, (i // 6) * 210))
temp = ROOT / 'Library/Locus/tmp/student-animation'
temp.mkdir(parents=True, exist_ok=True)
contact.save(temp / 'frames-contact.png')
print('Wrote', len(frames), 'frames and source manifest.')
