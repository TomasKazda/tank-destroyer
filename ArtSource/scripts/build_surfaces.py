"""Colour, normals and mask (metallic, occlusion, height, smoothness) of the stage 7 surfaces.
python -I build_surfaces.py <polyhaven folder> <Assets/Art/Environment/Textures>"""
import shutil, sys
import numpy as np
from PIL import Image
SRC, OUT = sys.argv[1:3]
for asset, name in (("cracked_concrete_wall", "Concrete"), ("clay_roof_tiles_02", "RoofTiles"), ("weathered_brown_planks", "Planks"),
                    ("corrugated_iron_02", "Iron"), ("brown_mud_dry", "DryMud"), ("hessian_230", "Hessian")):
    p = f"{SRC}/{asset}/{asset}_"
    color, arm = Image.open(p + "diff_2k.jpg").convert("RGB"), Image.open(p + "arm_2k.jpg").convert("RGB").resize((1024, 1024), Image.LANCZOS)
    small = np.asarray(color.resize((1024, 1024), Image.LANCZOS), np.float32).mean(2)
    low, high = np.percentile(small, (2, 98))
    a = np.asarray(arm)
    height = np.clip((small - low) / (high - low) * 255, 0, 255).astype(np.uint8)
    Image.fromarray(np.dstack([a[:, :, 2], a[:, :, 0], height, 255 - a[:, :, 1]]), "RGBA").save(f"{OUT}/{name}_Mask.png")
    shutil.copy(p + "diff_2k.jpg", f"{OUT}/{name}_BaseColor.jpg")
    shutil.copy(p + "nor_gl_2k.jpg", f"{OUT}/{name}_Normal.jpg")
    print(name, np.asarray(color).mean((0, 1)).round())
