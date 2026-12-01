"""Rebuild Yuzu's two running rows from transparent right-facing PNGs.

From the repo root, with Pillow installed:
    python scripts/build_rabbit_poses.py build/yuzu-new.petpack
"""

import argparse
from io import BytesIO
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile

from PIL import Image, ImageOps, PngImagePlugin


EXAMPLES = Path(__file__).resolve().parents[1] / "examples"
POSES = ("01-crouch.png", "02-push.png", "03-flight.png", "04-land.png")
COLUMNS = (0, 0, 1, 2, 2, 3, 3, 0)
CELL = (192, 208)
FLOOR = 193


def pose_cell(path):
    with Image.open(path) as source:
        image = source.convert("RGBA")
    size = tuple(round(length * 0.32) for length in image.size)
    if not (0 < size[0] <= CELL[0] and 0 < size[1] <= FLOOR):
        raise ValueError(f"Pose no longer fits the atlas cell: {path}")
    pose = image.resize(size, Image.Resampling.LANCZOS)
    cell = Image.new("RGBA", CELL)
    cell.paste(pose, ((CELL[0] - pose.width) // 2, FLOOR - pose.height))
    return cell


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path, help="New .petpack file")
    args = parser.parse_args()
    with ZipFile(EXAMPLES / "yuzu.petpack") as template:
        manifest = template.read("pet.json")
        with Image.open(BytesIO(template.read("spritesheet.png"))) as sheet:
            atlas = sheet.convert("RGBA")
    cells = [pose_cell(EXAMPLES / "yuzu-poses" / pose) for pose in POSES]
    for column, pose in enumerate(COLUMNS):
        cell = cells[pose]
        x = column * CELL[0]
        atlas.paste(cell, (x, CELL[1]))
        atlas.paste(ImageOps.mirror(cell), (x, 2 * CELL[1]))
    png = BytesIO()
    metadata = PngImagePlugin.PngInfo()
    metadata.add_text("PetGait", "bound-v1")
    atlas.save(png, format="PNG", pnginfo=metadata, optimize=True)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(args.output, "x", compression=ZIP_DEFLATED) as bundle:
        bundle.writestr("pet.json", manifest)
        bundle.writestr("spritesheet.png", png.getvalue())
    print(args.output.resolve())


if __name__ == "__main__":
    main()
