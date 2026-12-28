"""Slat cages for the sides and the rear of the hull. Writes Assets/Art/Tank/Slats.fbx.
blender --background --factory-startup --python ArtSource/scripts/slats.py
In the coordinates of the tank: it faces -Y, its left side is +X, the ground is z = 0."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

BARS = 9


def side(name, s):
    start()
    for y0, y1 in ((-2.55, -.8), (-.74, 1.0), (1.06, 2.8)):  # three panels, so that a wheel can be reached
        for i in range(BARS):
            z = .6 + i * .1
            box(*sorted((s * 2.07, s * 2.082)), y0, y1, z - .022, z + .022, "Paint", .003, 1)
        for y in (y0 + .02, (y0 + y1) / 2, y1 - .02):
            box(*sorted((s * 2.05, s * 2.072)), y - .02, y + .02, .56, 1.43, "Paint", .004, 1)
        for y in (y0 + .3, y1 - .3):
            for z in (.95, 1.36):
                tube([(s * 1.79, y, z), (s * 2.06, y, z)], .017)
                box(*sorted((s * 1.8, s * 1.82)), y - .05, y + .05, z - .05, z + .05, "Paint", .005, 1)
    finish_object(name, ("TankBody",))


def rear():
    start()
    for x0, x1 in ((-1.62, -.05), (.05, 1.62)):
        for i in range(BARS):
            z = .62 + i * .1
            box(x0, x1, 3.83, 3.842, z - .022, z + .022, "Paint", .003, 1)
        for x in (x0 + .02, (x0 + x1) / 2, x1 - .02):
            box(x - .02, x + .02, 3.81, 3.832, .58, 1.45, "Paint", .004, 1)
        for x in (x0 + .25, x1 - .25):
            for z in (.95, 1.3):
                tube([(x, 3.46, z), (x, 3.82, z)], .017)
                box(x - .05, x + .05, 3.45, 3.52, z - .05, z + .05, "Paint", .005, 1)
    finish_object("Slat_HullRear", ("TankBody",))


side("Slat_HullLeft", 1)
side("Slat_HullRight", -1)
rear()
export("Slats")
