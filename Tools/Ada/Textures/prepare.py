"""Assemble Ada texture inputs from the two user-supplied Ardashir packages.

Run from the Unity project root with Python + Pillow. Pass --check to audit only.
No original package is rewritten. Untracked changes in target files cause a stop.
"""
import argparse
import hashlib
from pathlib import Path
import re
import shutil
import uuid

from PIL import Image, ImageChops

PROJECT = Path(__file__).resolve().parents[3]
ROOT = PROJECT / "Assets/Char/Ada/Textures"
LIB = PROJECT / "Assets/Char/LiNuo/Textures"
PATH = Path(r"E:\model\BlenderFile\模之屋")
FIRST = PATH / "阿达希尔_by_茶叶味香皂"
SECOND = PATH / "阿达希尔_by_杏子酱Kyouko_a51cc693cfc3531425f6e93322557f07" / "阿达希尔"


def inputs(first, second):
    """Rows are (input, output filename, sRGB transfer)."""
    for suffix in ("body_01_D body_01_N cloth_01_D cloth_01_N cloth_01_P cloth_01_ST "
                   "cloth_02_D cloth_02_N cloth_02_P face_01_D hair_01_D hair_01_HN "
                   "hair_01_P hair_01_ST hair_01_sw_M iris_01_D").split():
        name = "T_npc_major_ardashir_" + suffix + ".png"
        src = first / "textures" / name
        if suffix in {"face_01_D", "iris_01_D", "hair_01_D", "cloth_01_D"}:
            alt = second / "其他" / name
            with Image.open(src) as ref, Image.open(alt) as other:
                if ImageChops.difference(ref.convert("RGB"), other.convert("RGB")).getbbox():
                    raise ValueError(f"RGB differs across packages: {name}")
                if ref.getextrema()[3] != (255,255) or other.getextrema()[3][0] == 255:
                    raise ValueError(f"Unexpected alpha range: {name}")
            src = alt
        yield src, name, suffix.endswith("_D")
    for suffix in ("eyeshadow_02_M face_01_hl_M hair_03_RD hair_15_RS hairline_03_M "
                   "hairshadow_01_M hairst_01_ST male_face_01_cm_M male_face_01_ST "
                   "male_face_03_SDF matcap_09_D").split():
        name = "T_actor_common_" + suffix + ".png"
        yield first / "textures" / name, name, suffix.endswith(("_D", "_RD", "_RS"))
    # The added MMD sphere maps control reflected intensity in this linear-light workflow.
    for orig, label in [("发", "Hair"), ("金属+", "Metal"), ("目", "Eye")]:
        yield second / "spa" / (orig + ".bmp"), f"Kyouko_{label}_Sphere.bmp", False
    # Original textures retained, including the 50% alpha used by the duplicate MMD submesh.
    for idx, orig in enumerate(("衣金属+（50％）", "衣2金属+（50％）"), 1):
        yield second / "tex" / (orig + ".png"), f"Kyouko_Cloth{idx:02}_SpecMask.png", False


def guid(dest):
    return uuid.uuid5(uuid.NAMESPACE_URL, "charproject/" + dest.relative_to(PROJECT).as_posix()).hex


def config(dest, srgb):
    # Preserve packed alpha and tangent vectors. Do not use the Unity normal-map repacker.
    template = (LIB / "T_actor_liino_hair_01_HN.png.meta").read_text(encoding="utf-8-sig")
    text = re.sub(r"(?m)^guid: [a-f0-9]+$", "guid: " + guid(dest), template)
    text = re.sub(r"sRGBTexture: \d+", f"sRGBTexture: {int(srgb)}", text)
    text = text.replace("nPOTScale: 1", "nPOTScale: 0")
    if dest.stem.endswith(("_RD", "_RS")):
        text = text.replace("enableMipMap: 1", "enableMipMap: 0").replace("filterMode: 2", "filterMode: 1")
    return text


def identical(src, dest):
    return hashlib.sha256(src.read_bytes()).digest() == hashlib.sha256(dest.read_bytes()).digest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--first", type=Path, default=FIRST)
    parser.add_argument("--second", type=Path, default=SECOND)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    sources = list(inputs(args.first, args.second))
    if not args.check:
        ROOT.mkdir(parents=True, exist_ok=True)
        folder = ROOT.with_suffix(".meta")
        if not folder.exists():
            text = re.sub(r"(?m)^guid: [a-f0-9]+$", "guid: " + guid(ROOT),
                          LIB.with_suffix(".meta").read_text(encoding="utf-8-sig"))
            folder.write_text(text, encoding="utf-8")
    for src, name, color in sources:
        dst = ROOT / name
        meta = ROOT / (name + ".meta")
        if not src.is_file():
            raise FileNotFoundError(src)
        if not args.check:
            if not meta.exists():
                meta.write_text(config(dst, color), encoding="utf-8")
            if not dst.exists():
                shutil.copyfile(src, dst)
        if not identical(src, dst):
            raise ValueError(f"Texture modified: {dst}")
        text = meta.read_text(encoding="utf-8-sig")
        checks = [f"guid: {guid(dst)}", f"sRGBTexture: {int(color)}", "alphaUsage: 1",
                  "textureType: 0", "alphaIsTransparency: 0", "textureCompression: 0", "nPOTScale: 0"]
        if any(k not in text for k in checks):
            raise ValueError(f"Importer changed: {meta}")
        print("sRGB" if color else "data", name)
    print(f"Verified {len(sources)} Ada textures")


if __name__ == "__main__":
    main()
