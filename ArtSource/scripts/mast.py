"""Telescopic mast with the panoramic head of the navigator. Writes Assets/Art/Tank/Mast.fbx.
blender --background --factory-startup --python ArtSource/scripts/mast.py
Faces -Y like the tank; the origin is on top of the panoramic sight, the eye is 1.71 m above it."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

EYE = 1.71
start()

# foot on the roof of the sight, three sections with locking collars; each goes deep into the one below
lathe([(-.03, .108), (.022, .108), (.028, .102), (.03, .084), (.09, .076), (.095, .07)])
bolts(ring(8, .094, .024), (0, 0, 1))
lathe([(0, .064), (.60, .064)], kind="Paint")
lathe([(.05, .05), (1.08, .05)], kind="Paint")
lathe([(.5, .037), (1.50, .037)], kind="Dark")
for z, r in ((.57, .064), (1.05, .05)):
    lathe([(z - .035, r + .001), (z - .03, r + .015), (z + .03, r + .015), (z + .038, r + .008), (z + .042, r - .012)])
    box(-.018, .018, -r - .042, -r - .006, z - .022, z + .022, "Dark", .004, 1)  # clamp with its lever
    tube([(.0, -r - .036, z), (.05, -r - .04, z - .01), (.075, -r - .036, z - .05)], .006)
# coiled cable around the mast, held at both ends
coil = [((.082 - .02 * i / 210) * math.cos(i * .66), (.082 - .02 * i / 210) * math.sin(i * .66), .13 + i * .0059) for i in range(211)]
tube([(.06, .09, .0), (.09, .04, .06)] + coil + [(.05, .05, 1.40), (.035, .062, 1.46), (.03, .05, 1.52)], .0075, sides=6)
# turning ring and the fork
lathe([(1.44, .05), (1.455, .07), (1.475, .088), (1.505, .088), (1.51, .082), (1.525, .082), (1.53, .076), (1.545, .076)])
bolts(ring(6, .072, 1.543), (0, 0, 1), .007, .006)
box(-.205, .205, -.055, .055, 1.532, 1.562, bevel=.008)
for s in (1, -1):
    box(*sorted((s * .178, s * .207)), -.055, .055, 1.54, 1.77, bevel=.009)
    lathe([(0, .05), (.012, .05), (.02, .042), (.024, .02)], (s * .203, 0, EYE), (s, 0, 0), sides=24)
    bolts([(s * .213, .034 * math.cos(a), EYE + .034 * math.sin(a)) for a in (.8, 2.37, 3.94, 5.5)], (s, 0, 0), .005, .005)
    lathe([(0, .03), (.03, .03)], (s * .155, 0, EYE), (s, 0, 0), "Dark", 20)
# the head: armoured body, sun visor, two windows behind a frame, cooling ribs at the back
box(-.168, .168, -.135, .125, EYE - .118, EYE + .118, bevel=.024, segments=3)
box(-.15, .15, -.158, -.12, EYE - .098, EYE + .098, bevel=.008)
box(-.158, .158, -.215, -.12, EYE + .096, EYE + .108, bevel=.004, segments=1)
for x in (-.156, .147):
    box(x, x + .009, -.2, -.13, EYE - .06, EYE + .1, bevel=.003, segments=1)
box(-.13, .03, -.163, -.15, EYE - .072, EYE + .076, "Dark", .004, 1)
box(-.12, .02, -.1655, -.155, EYE - .062, EYE + .066, "Glass", 0)
lathe([(0, .044), (.012, .044), (.014, .036)], (.088, -.152, EYE + .03), (0, -1, 0), "Dark", 24)
lathe([(0, .034), (.015, .034)], (.088, -.153, EYE + .03), (0, -1, 0), "Glass", 24)
lathe([(0, .02), (.01, .02), (.011, .015)], (.088, -.152, EYE - .05), (0, -1, 0), "Dark", 16)
lathe([(0, .0145), (.0115, .0145)], (.088, -.153, EYE - .05), (0, -1, 0), "Glass", 16)
bolts([(x, -.157, z) for x in (-.14, .14) for z in (EYE - .086, EYE + .086)], (0, -1, 0), .006, .005)
for i in range(7):
    box(-.12, .12, .118, .15, EYE - .085 + i * .0275, EYE - .073 + i * .0275, "Dark", .003, 1)
box(-.1, .1, -.06, .07, EYE + .112, EYE + .13, bevel=.006)
bolts([(x, y, EYE + .13) for x in (-.085, .085) for y in (-.045, .055)], (0, 0, 1), .007, .005)
tube([(-.02, .13, EYE - .1), (-.02, .17, EYE - .13), (-.01, .13, 1.55), (.02, .07, 1.52)], .009)

finish_object("Mast", ("TankBody", "MastGlass"))
export("Mast")
