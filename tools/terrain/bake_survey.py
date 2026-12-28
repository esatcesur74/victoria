"""Bakes the measured country around a city: its real hills, coast and waters, turned towards the usual view.

python3 tools/terrain/bake_survey.py <city> <output folder> [<tile folder>]

country_<city>.png has the layout of bake_country.py. shore_<city>.png holds the signed distance to the nearest
bank in R, G (16 bits, -32 to +32 units, positive on land) for the same 720 x 720 units.
Elevation: Terrain Tiles on AWS (Mapzen/Tilezen, SRTM and others), see game/Art/City/SOURCES.md.
"""
import math
import os
import subprocess
import sys
import tempfile
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
from scipy.spatial import cKDTree
from bake_country import HIGH, LOW, SIZE, SPAN, drain, resize, write_png

ZOOM, REACH = 13, 32.0
TILES = 'https://s3.amazonaws.com/elevation-tiles-prod/terrarium'

# centre: latitude and longitude of the origin. bearing: the way the usual view looks, in degrees.
# metres: per unit. relief: units of height per metre. widen: units taken off every bank, so ships find room in narrow waters.
# base: metres above the sea of the lowest ground, for inland cities. rivers: waters too small for the tiles, as
# (width, points) in units of the finished map; a third number narrows the low valley floor on both sides from 32 units.
# wander: how far the drawn rivers stray from their line (1 is usual).
# ponds: still waters as (x, z, half width, half depth).
# fold: (start, pull) beyond start metres the land is drawn nearer, d metres past the start stand for d + pull * d * d, and is as much lower.
# A third number is the farthest distance in metres that is drawn at all.
# plain: (inner, outer, share) keeps the given share of every height within inner units, where only roofs stand out of flat ground.
# lakes: (west, south, east, north, level) floods the low ground of a rectangle up to a level in metres.
# dunes: (height, line, side) long ridges of sand, up to height units, beyond the wavy line z = line; side -1 for the far side of it.
# sea, land: later harbours filled in and later embankments taken away, as rings of (longitude, latitude). isles: land inside that sea.
# dams: roads and dykes through the water, as (width, points) in units of the finished map; laid down after rivers and ponds.
# zoom: level of the elevation tiles, where the country is too wide for the usual one.
def moat(*corners, step=6):
    """A ditch dug to a line: points close together, so that its corners stay corners."""
    out = []
    for (a, b), (c, d) in zip(corners, corners[1:]):
        n = max(1, round(math.hypot(c - a, d - b) / step))
        out += [(a + (c - a) * i / n, b + (d - b) * i / n) for i in range(n)]
    return out + [corners[-1]]


def ashore(centre, bearing, metres, points):
    """Points in units of the finished map as (longitude, latitude), for a coast that is known better from old plans."""
    s, c = math.sin(math.radians(bearing)), math.cos(math.radians(bearing))
    return [(centre[1] + (-z * s + x * c) * metres / (111320 * math.cos(math.radians(centre[0]))), centre[0] + (-z * c - x * s) * metres / 111132) for x, z in points]


# The beach of Malacca in 1600: the sea came to the walls and to the backs of the houses; all land in front of it is later.
MALACCA = (2.1925, 102.2485), 40, 11
# The beach of Manila before the harbours: it ran along the foot of the sea wall and just below the churches of Ermita and Malate.
MANILA = (14.5905, 120.9738), 50, 20
# Mexico on its island. The map is turned with its streets, which run a little south of east.
MEXICO = (19.4326, -99.1345), 97.5, 40
MEXICO_ISLAND = [(-64, 30), (-50, 38), (-30, 41), (-12, 43), (4, 41), (20, 38), (34, 34), (42, 24), (46, 10), (45, -6), (46, -22), (40, -34), (28, -42), (12, -47), (-4, -48), (-20, -46), (-34, -42), (-48, -36), (-60, -28), (-68, -13), (-71, 4), (-69, 20)]
CITIES = {
    'Istanbul': dict(centre=(41.0143, 28.967), bearing=215, metres=56, relief=.075, widen=.55, ragged=70,
                     land=[], sea=[]),
    'Salonica': dict(centre=(40.6340, 22.9480), bearing=42, metres=32, relief=.075, widen=0, ragged=60, land=[],
                     sea=[[(22.9060, 40.6430), (22.9180, 40.6455), (22.9290, 40.6420), (22.9345, 40.6372), (22.9385, 40.6338), (22.9300, 40.6290), (22.9060, 40.6300)]]),
    'Cairo': dict(centre=(30.0440, 31.2490), bearing=105, metres=56, relief=.080, widen=0, ragged=70, base=18, land=[], sea=[],
                  rivers=[(12.5, [(420, -180), (353, -160), (250, -104), (177, -58), (128, -12), (96, 19), (74, 29.5), (50, 36.5), (28, 39), (8, 39.5), (-10, 44.5), (-24, 52), (-44, 60), (-80, 62), (-120, 66), (-160, 110), (-190, 190), (-230, 300), (-260, 420)]),
                          (2.6, [(100, 10), (84, 14.6), (66, 19.6), (48, 22.6), (34, 26.5), (22, 33)], 14),
                          (1.5, [(53, 26), (47, 19), (40, 12.5), (31, 6), (22, 1.6), (13, -1.2), (4, -4.4), (-5, -6.8), (-16, -7.2), (-27, -6.6), (-44, -6), (-66, -5.6), (-96, -2), (-130, 4), (-200, 20)], 5)],
                  ponds=[(-14.6, 7.6, 5.2, 3.1), (21.6, -5.6, 3.4, 2.5), (9.5, 13.5, 2.4, 1.5)]),
    # The Thames is drawn from its course of today without the embankments, a little wider than it was; then the Fleet and the moat of the Tower.
    'London': dict(centre=(51.5098, -0.0915), bearing=8, metres=33, relief=.080, widen=0, ragged=70, base=3, land=[], sea=[],
                   rivers=[(7.5, [(-460, 170), (-413.9, 200.3), (-360.4, 128.2), (-319.3, 119), (-277.3, 116.5), (-253.1, 167.5), (-205.5, 174.4), (-177.6, 146.7), (-149.9, 117.3), (-109.8, 101.5), (-78.6, 97.1), (-59, 79), (-57, 55), (-58, 36), (-56, 20), (-45.7, 9)]),
                           (10.6, [(-58, 40), (-58, 26), (-54, 15.6), (-45, 8.6), (-30.2, 5), (-14.4, 4.6), (-1.5, 5.2), (9.3, 6.6), (25.5, 9.6), (37.5, 11.8), (52, 16), (69.1, 17.4), (88.8, 7), (108, -6)], 9),
                           (12.5, [(80, 13), (88.8, 6), (108.1, -7), (129.6, -5.3), (139.2, 17.2), (147.5, 46.6), (181.5, 62.2), (203, 49), (196.2, 16), (202.9, -12.2), (228.8, -9), (269, 5.7), (321.9, 5.1), (379.6, -37), (459.5, -72)]),
                           (1.7, [(-27.6, 3), (-28.4, -4), (-29.4, -10), (-30.6, -16), (-32.6, -24), (-36, -34), (-42, -46), (-54.6, -64.4), (-72, -84), (-96, -100), (-120, -112)], 7),
                           (1.5, [(28.6, 6), (28.2, 2), (28.2, -3), (30.2, -6), (34.6, -6.6), (38.8, -4.6), (40, 0), (40, 7)], 3)]),
    # The docks and embankments of the last three centuries are taken off the shore, back to the beaches under the old streets.
    'Lisbon': dict(centre=(38.7122, -9.1372), bearing=346, metres=30, relief=.095, widen=0, ragged=50, land=[],
                   sea=[[(-9.1000, 38.7360), (-9.1105, 38.7268), (-9.1165, 38.7196), (-9.1200, 38.7152), (-9.1262, 38.7113), (-9.1318, 38.7085), (-9.1366, 38.7069), (-9.1432, 38.7066), (-9.1500, 38.7073), (-9.1562, 38.7063),
                         (-9.1625, 38.7040), (-9.1690, 38.7030), (-9.1745, 38.7034), (-9.1790, 38.7010), (-9.1860, 38.6985), (-9.1960, 38.6968), (-9.2060, 38.6962), (-9.2200, 38.6925), (-9.2400, 38.6890),
                         (-9.2400, 38.6800), (-9.1700, 38.6920), (-9.1350, 38.6990), (-9.0950, 38.7160)]]),
    # The Guadalquivir runs in its old bed, before the cuttings of the last two centuries, and wider than it was; the Tagarete ran under the eastern wall.
    'Seville': dict(centre=(37.3888, -5.9950), bearing=78, metres=32, relief=.150, widen=0, ragged=70, base=6, land=[], sea=[],
                    rivers=[(9.0, [(-420, -170), (-300, -150), (-215, -128), (-162, -91), (-125, -60), (-100, -34), (-76, -3), (-56, 12), (-40, 17), (-24, 18.4), (-8, 18.8), (7, 17.8), (20, 15.2), (31, 11.4), (43, 7.4), (58, 5), (74, 8), (92, 20), (103, 40), (102, 62), (92, 82), (98, 108), (130, 134), (180, 150), (260, 170), (420, 190)], 26),
                            (1.5, [(-40, -96), (-22, -62), (-4, -41), (9, -32), (20.5, -25), (29, -15), (30.4, -5), (28.4, 3), (26.4, 9)], 4)]),
    # The Seine with its islands, a little wider than it was: two arms round the Cité and the two empty islets behind it (one
    # island since 1614), then the Bièvre and the wet ditch of the Bastille.
    'Paris': dict(centre=(48.8575, 2.3490), bearing=25, metres=33, relief=.130, widen=0, ragged=70, base=28, wander=.12, land=[], sea=[],
                  rivers=[(7.0, [(420, 120), (300, 110), (214, 112), (169, 70), (130, 50), (90, 40), (68, 33.5), (55, 26.5), (47, 20)], 14),
                          (3.9, [(50, 22.5), (44, 15.5), (38, 9.4), (30, 6.2), (20, 5.4), (10, 4.7), (0, 4.4), (-8, 4.5), (-14, 5.3), (-20, 7.4), (-27, 8.6)], 8),
                          (3.0, [(50, 22), (43, 18), (35, 16.4), (26, 16.2), (18, 16.7), (9, 17.2), (2, 17.2), (-5, 16.4), (-12, 14.2), (-18, 11.8), (-26, 9.2)], 7),
                          (1.7, [(17.6, 4), (17.2, 10), (17.4, 17)], 3), (.9, [(27.4, 5), (27.0, 11), (27.4, 17)], 3),
                          (6.4, [(-23, 9), (-34, 8.8), (-46, 8.2), (-56, 8.6), (-70, 12), (-88, 17), (-106, 27), (-117, 58), (-130, 102), (-160, 168), (-193, 208), (-226, 176), (-254, 90), (-236, 6), (-200, -90), (-140, -204), (-200, -290), (-420, -350)], 14),
                          (1.0, [(60, 110), (48, 80), (37, 56), (34, 44), (38, 34), (46, 27), (52, 25)], 4),
                          (1.5, [(45, 14), (48.6, 5), (50.2, -4), (48, -11), (42.6, -18.6)], 3)]),
    # The Yamuna in its bed of today with the water of the cold months, moved up to the foot of the fort where it ran in 1600.
    'Agra': dict(centre=(27.1815, 78.0205), bearing=248, metres=42, relief=.115, widen=0, ragged=70, base=149, wander=.5, land=[], sea=[],
                 rivers=[(9.0, [(440, 30), (360, -8), (300, -26), (250, -52), (200, -74), (162, -58), (146, -26), (168, 2), (206, -14), (236, 0), (234, 34), (200, 72), (150, 86), (110, 78), (84, 70), (68, 65), (56, 58), (46, 48.5), (36, 38), (27, 28.6), (18, 20.6), (9, 15.6),
                                (0, 13.4), (-10, 13.6), (-19, 17.6), (-25.4, 26), (-28.4, 38), (-27.6, 50), (-24, 64), (-18, 80), (-12, 100), (-7, 128), (-10, 156), (-32, 176), (-78, 194), (-104, 246), (-130, 310), (-190, 420)], 10)]),
    # The plain below 64 metres is laid flat, so that the roofs of today leave no mark. Moats, lakes and the canal to Tongzhou follow the city of 1600.
    'Beijing': dict(centre=(39.9073, 116.3912), bearing=358, metres=56, relief=.085, widen=0, ragged=70, base=64, wander=0, land=[], sea=[],
                    rivers=[(1.7, moat((-65.4, 18.4), (-65.4, -76), (-60, -85), (61.8, -85), (61.8, 18.4), (-65.4, 18.4)), 3),
                            (1.5, moat((-65.4, 20), (-75.8, 20.6), (-76.2, 73.6), (77.6, 76.2), (77.6, 19.4), (61.8, 19.4)), 3),
                            (.8, [(-6, -53), (4, -51.6), (12, -49), (14, -44), (14, -30), (14, -14), (13.4, -2), (13, 8), (13, 18)], 2),
                            (.7, [(-28, -73), (-21, -70), (-16, -66), (-9, -58), (-9.6, -48), (-12.6, -42), (-15, -30), (-18, -22), (-19, -13)], 2),
                            (1.9, [(61, 19), (76, 17.6), (96, 14.6), (130, 13), (180, 10), (250, 12), (320, 7), (405, 5)], 4),
                            (5.0, [(470, -420), (430, -260), (412, -120), (404, 0), (414, 90), (446, 210), (500, 380)], 14),
                            (1.2, [(-64, -76), (-80, -88), (-104, -104), (-132, -132), (-164, -160)], 4),
                            (5.5, [(-520, -120), (-441, -80), (-380, -10), (-326, 50), (-276, 104), (-226, 176), (-180, 270), (-130, 420)], 16)],
                    ponds=[(-20, -8.4, 4.0, 3.1), (-18.4, -18.4, 2.5, 5.6), (-13.8, -37.4, 5.2, 6.0), (-8.6, -56, 3.0, 3.6), (-15.6, -66, 4.6, 3.4), (-29.4, -76.4, 5.6, 3.9), (-181, -170, 15, 9)]),
    # The Yodo and the Yamato as they met below the castle before the cuttings of 1704 and 1910, the moats of Hideyoshi's castle, drawn a
    # little larger than they were, and the canals of the merchants' town. The sea stood closer; the rest of today's low ground was marsh.
    'Osaka': dict(centre=(34.6862, 135.5118), bearing=90, metres=40, relief=.100, widen=0, ragged=60, base=2, wander=.35,
                  land=[[(135.2, 34.4), (135.2, 34.95), (135.8, 34.95), (135.8, 34.4)]],
                  sea=[[(135.2, 34.4), (135.2, 34.95), (135.330, 34.72), (135.400, 34.707), (135.440, 34.700), (135.462, 34.690), (135.466, 34.670), (135.472, 34.645), (135.478, 34.610), (135.468, 34.575), (135.440, 34.540), (135.400, 34.4)]],
                  rivers=[(8.0, [(-470, -400), (-427, -362), (-358, -305), (-274, -248), (-205, -179), (-155, -110), (-122, -53), (-94, -24), (-62, -20.5), (-42, -17.5), (-30, -14.5), (-22.5, -8), (-20.4, 1), (-20.6, 8)], 22),
                          (4.6, [(-20.6, 5), (-23.6, 14), (-27, 26), (-27.4, 36), (-24, 46), (-20.6, 56), (-21, 74), (-27, 96), (-26, 130), (-26, 170)], 12),
                          (4.2, [(-20.6, 5), (-18.4, 14), (-17.6, 26), (-17.4, 38), (-17.6, 48), (-20, 58)], 6),
                          (5.4, [(-19, 53), (-8, 62), (12, 68), (50, 78), (100, 84), (156, 97)], 14),
                          (4.8, [(-24, -10), (-22.4, -20), (-22.6, -34), (-24, -50), (-24, -70), (-18, -92), (4, -146), (58, -203), (156, -238), (290, -262)], 10),
                          (1.7, [(-23, -58.5), (-8, -59.5), (10, -59.5), (31, -58), (50, -54), (74, -49), (100, -44)], 5),
                          (1.7, [(-17, 7.8), (-6, 8), (8, 8.2), (22, 8.4), (33.6, 8.6)], 3), (1.4, [(-17, 31), (4, 31.6), (22, 32.2), (40, 32.8)], 3),
                          (1.3, [(-22, 5.4), (-34, 6), (-47, 7.6)], 3), (1.2, [(4.6, 31.6), (4.8, 48), (6, 66)], 3),
                          (2.1, moat((-15.6, -17.6), (18.6, -17.6), (18.6, -53.4), (-16.6, -53.4), (-16.6, -17.6), step=5), 2.2),
                          (1.7, moat((9.4, -33), (9.4, -25.4), (-10.4, -25.4), (-10.4, -45.4), (9.4, -45.4), (9.4, -38), step=5), 1.8)],
                  ponds=[(52, -118, 26, 15), (6, -170, 20, 13)]),
    # The river of Malacca in its old bed, wider than it was, with the stream of Ilher; the hill of the church, Bukit China and the hills
    # behind them are measured, and drawn four times as high as they are. The islet of the ships lay off the fort until it was joined to the land.
    'Malacca': dict(centre=MALACCA[0], bearing=MALACCA[1], metres=MALACCA[2], relief=.38, widen=0, ragged=30, base=9, wander=.6,
                    land=[[(101.9, 2.0), (101.9, 2.5), (102.6, 2.5), (102.6, 2.0)]],
                    sea=[ashore(*MALACCA, [(-700, 220), (-560, 173), (-420, 122), (-286, 72), (-200, 36), (-150, 17), (-114, 8), (-84, 5.5), (-60, 5.6), (-40, 6.6), (-24, 7.4), (0, 7), (24, 6.6), (36, 4), (48, .5), (62, -3), (90, -8), (120, -19), (150, -30), (235, -55), (330, -74), (467, -95), (700, -130),
                                            (700, 700), (12, 700), (12, 74), (15, 66), (13, 57), (5, 52), (-6, 53), (-11, 60), (-10, 69), (-3, 76), (6, 78), (12, 74), (12, 700), (-700, 700)])],
                    rivers=[(5.6, [(-13, 12), (-13, 4), (-13.4, -6), (-15, -16), (-18.6, -27), (-25, -38), (-35, -50), (-44, -68), (-50, -88), (-55, -106), (-74, -126), (-104, -146), (-142, -177), (-168, -230), (-150, -300), (-190, -420)], 11),
                            (1.5, [(57, 4), (56, -6), (52, -18), (54, -32), (62, -46), (78, -62), (104, -82), (140, -120)], 6)]),
    # The Pasig, a little wider than it was, with the creek of Binondo, the pond in the middle of the Parian and the ditch of the fort.
    # The plain is flat for miles, so the country beyond 2400 metres is drawn nearer the further it lies: the hills of Antipolo and the
    # Sierra Madre stand on the horizon in their true directions and proportions.
    'Manila': dict(centre=MANILA[0], bearing=MANILA[1], metres=MANILA[2], relief=.26, widen=0, ragged=60, base=11, wander=.35, fold=(2400, .00145), plain=(130, 215, .10), lakes=[(121.0, 14.1, 121.5, 14.56, 3.2)],
                   land=[ashore(*MANILA, [(-150, -45), (-120, -80), (110, -80), (130, 60), (80, 40), (-60, 30)])],
                   sea=[ashore(*MANILA, [(-330, -146), (-262, -112), (-200, -76), (-140, -46), (-118, -37), (-100, -28), (-84, -17.5), (-70, -6.5), (-60, 1), (-53, 6), (-45, 8.4), (-38, 9), (-30, 10.4), (-16, 12.4), (0, 13.4), (14, 14), (26, 16), (36, 18.4),
                                          (50, 20), (64, 20.4), (80, 21.6), (100, 27), (128, 37), (160, 52), (200, 78), (262, 118), (330, 172), (402, 250), (440, 340), (430, 420), (330, 520), (240, 600), (200, 900), (-900, 900), (-900, -200)])],
                   rivers=[(6.2, [(-74, 24), (-60, 14.5), (-50, 7.6), (-42, -.6), (-33.6, -10.6), (-25.3, -19.4), (-14.4, -29.6), (-3.3, -39.4), (8, -49.6), (20, -57.6), (35, -61), (50, -62.4), (60.4, -72), (64, -92), (70, -112), (80, -126), (100, -137), (125, -148), (168, -148), (204, -126), (236, -98)], 16),
                           (1.5, [(-31, -15), (-34.6, -24), (-35.4, -34), (-30, -45), (-21, -55), (-14, -68), (-16, -84), (-30, -100), (-44, -122)], 6),
                           (1.1, [(-35, -27), (-48, -29), (-62, -36), (-76, -50), (-88, -72)], 5),
                           (1.2, [(3.4, -45), (6.4, -39.4), (9.6, -34.6)], 4), (1.1, [(-34.6, -9.6), (-30.4, -4.4), (-27.8, 1.4), (-26.4, 8), (-26, 14)], 3),
                           (1.3, [(33, -61), (40, -48), (52, -39), (68, -36), (88, -42), (112, -46)], 6)],
                   ponds=[(11.4, -32.6, 3.3, 2.1)]),
    # An arm of the Niger with its creeks as they stand at the height of the flood, in January. The river itself lies further off than it is
    # drawn: Kabara is eight kilometres from the mosques. The sand north of the town is higher and steeper than the measured ground.
    'Timbuktu': dict(centre=(16.7740, -3.0080), bearing=4, metres=30, relief=.085, widen=0, ragged=60, base=259, wander=.5, dunes=(5.2, -40, -1), land=[], sea=[],
                     rivers=[(12.5, [(-470, 190), (-330, 150), (-220, 112), (-146, 78), (-98, 51), (-66, 35), (-38, 28.5), (-12, 28), (12, 30.4), (32, 35), (50, 46), (66, 64), (90, 84), (130, 98), (190, 108), (260, 100), (340, 118), (470, 110)], 15),
                             (22, [(-500, 300), (-330, 262), (-180, 232), (-40, 222), (90, 214), (210, 226), (330, 262), (500, 280)], 26),
                             (6.5, [(24, 34), (16, 52), (2, 72), (-6, 98), (4, 128), (-4, 168), (6, 216)], 12),
                             (4.2, [(-98, 51), (-92, 76), (-72, 96), (-40, 104), (-8, 100)], 10),
                             (2.4, [(-25, 29), (-27.4, 21), (-31.6, 14.6), (-33.4, 9.4)], 4)],
                     ponds=[(-36, -9, 3.3, 2.2), (19.4, -31, 2.9, 1.9), (31.6, 9.6, 2.6, 1.8)]),
    # The valley of Mexico with its lakes, which were drained after 1608 and are streets today. Their shores are drawn after old maps, wide as
    # after a wet year; the hills and the volcanoes are measured. Beyond 4200 metres the country is drawn nearer the further it lies.
    'Mexico': dict(centre=MEXICO[0], bearing=MEXICO[1], metres=MEXICO[2], relief=.080, widen=0, ragged=70, base=2238, wander=.12, zoom=12, fold=(4200, .00077, 92000), plain=(75, 125, .08), cones=(26, 46, 2.6), land=[],
                   sea=[ashore(*MEXICO, [(-150, -44), (-138, -24), (-120, 0), (-112, 24), (-96, 44), (-84, 62), (-70, 80), (-44, 86), (-20, 80), (4, 88), (28, 82), (50, 74), (70, 60), (88, 44), (100, 24), (118, 8), (150, -4), (190, -30)])
                        + [(-99.112, 19.363), (-99.10, 19.362), (-99.07, 19.357), (-99.035, 19.365), (-99.0, 19.385), (-98.96, 19.40), (-98.93, 19.42), (-98.91, 19.45), (-98.905, 19.50), (-98.93, 19.55), (-98.97, 19.60), (-99.02, 19.62), (-99.06, 19.60), (-99.085, 19.55), (-99.10, 19.505)]
                        + ashore(*MEXICO, [(-150, -44), MEXICO_ISLAND[-1], *MEXICO_ISLAND[::-1][1:], MEXICO_ISLAND[-1]]),
                        [(-99.13, 19.33), (-99.12, 19.29), (-99.10, 19.265), (-99.03, 19.255), (-98.97, 19.25), (-98.92, 19.245), (-98.90, 19.27), (-98.95, 19.29), (-99.02, 19.30), (-99.07, 19.31), (-99.10, 19.335)]],
                   isles=[[(-99.0845 + .0052 * math.cos(a), 19.441 + .0040 * math.sin(a)) for a in np.linspace(0, 6.2, 14)], [(-99.017 + .0125 * math.cos(a), 19.3735 + .0085 * math.sin(a)) for a in np.linspace(0, 6.2, 14)]],
                   rivers=[(1.35, [(4.6, -54), (4.6, -30), (4.6, -15), (4.6, -4), (4.6, 4), (4.6, 12), (4.8, 20), (3.8, 32), (2, 46)], 3), (1.2, [(-30.4, -50), (-29.6, -30), (-29, -15), (-29, 5), (-29.4, 18), (-32, 29), (-38, 46)], 3),
                           (1.2, [(28, -46), (25.4, -34), (25, -20), (25, 0), (25, 14), (27, 26), (32, 40)], 3), (1.2, [(-29.2, 20.6), (-12, 20.8), (4.8, 21), (14, 21.2), (25.2, 21)], 3),
                           (1.7, [(66, -36), (50, -29), (38, -27.6), (25, -27.4), (12, -27.8), (4.6, -28.2)], 3), (1.2, [(-50, -42), (-48.4, -20), (-47.6, 0), (-46.6, 18), (-47, 32), (-50, 44)], 3)],
                   ponds=[(-37, 9.4, 3.4, 2.7)],
                   dams=[(2.3, [(-15.6, 36), (-16.6, 50), (-19.2, 69.8), (-31, 104), (-54.7, 146)]), (1.9, [(19, 34), (24, 47), (31, 68), (38, 90), (49.8, 118)]), (2.3, [(-62, 3), (-90, -5), (-120, -15), (-152, -27)]),
                         (2.3, [(40, -9), (58, -13), (82, -20), (120, -33), (196, -64)]), (1.9, [(40, 16), (66, 23), (96, 28), (130, 31)]),
                         (1.5, [(-76, -1), (-73, -20), (-64, -36), (-49, -48), (-33, -55), (-17, -59), (0, -60.5), (17, -59), (34, -53), (48, -42), (55, -28), (57, -13)])]
                        # Floating gardens: beds of mud between ditches, long side to the lake.
                        + [(2.1, [(x, a), (x, b)]) for x, a, b in [(-9.6, 46, 62), (-6.4, 45.6, 65), (-3.2, 45, 66), (0, 45.4, 64), (3.2, 46, 67), (6.4, 45, 65), (9.6, 45.4, 66), (12.8, 46, 63), (16, 47, 60),
                                                                   (-26, 47, 62), (-29.2, 46, 66), (-32.4, 46, 64), (-35.6, 45.4, 67), (-38.8, 45, 63), (-42, 45.6, 61),
                                                                   (51, -8, 12), (54.2, -7, 15), (57.4, -8, 17), (60.6, -8.6, 18), (63.8, -10, 17), (67, -10.6, 18.6), (70.2, -12, 17), (73.4, -12.6, 15),
                                                                   (34, 49, 60), (37.2, 46, 62), (40.4, 42, 64), (43.6, 38, 60), (46.8, 35, 58), (50, 32, 55), (53.2, 30, 50)]]),
    'Bursa': dict(centre=(40.1845, 29.0640), bearing=176, metres=40, relief=.047, widen=0, ragged=70, base=95, land=[], sea=[],
                  rivers=[(4.6, [(-380, 24), (-250, 38), (-150, 26), (-90, 34), (-50, 30), (-20, 27), (12, 28.5), (44, 26), (80, 33), (130, 24), (220, 40), (380, 30)])]),
}


def tile(folder, x, y, zoom):
    path = f'{folder}/{zoom}_{x}_{y}.png'
    if not os.path.exists(path):
        subprocess.run(['curl', '-sf', '--retry', '3', '-o', path, f'{TILES}/{zoom}/{x}/{y}.png'], check=True)
    a = np.asarray(Image.open(path).convert('RGB')).astype(np.float64)
    return a[..., 0] * 256 + a[..., 1] + a[..., 2] / 256 - 32768


def survey(city, folder):
    lat, lon = city['centre']
    start, pull, *end = city.get('fold', (0, 0))
    zoom = city.get('zoom', ZOOM)

    def far(r):
        d = np.maximum(r - start, 0)
        return np.minimum(r + pull * d * d, *end or [np.inf]) if pull else r
    reach = float(far(SPAN / 2 * 1.42 * city['metres']))
    dlat, dlon = reach / 111132, reach / (111320 * math.cos(math.radians(lat)))
    n = 2 ** zoom * 256

    def pixel(la, lo):
        return (lo + 180) / 360 * n, (1 - np.arcsinh(np.tan(np.radians(la))) / math.pi) / 2 * n
    (x0, y0), (x1, y1) = pixel(lat + dlat, lon - dlon), pixel(lat - dlat, lon + dlon)
    tx, ty = range(int(x0) // 256, int(x1) // 256 + 1), range(int(y0) // 256, int(y1) // 256 + 1)
    whole = np.vstack([np.hstack([tile(folder, x, y, zoom) for x in tx]) for y in ty])
    size = 2 * math.pi * 6378137 * math.cos(math.radians(lat)) / n
    wet = whole <= .5
    for west, south, east, north, top in city.get('lakes', []):
        (a, b), (c, d) = pixel(north, west), pixel(south, east)
        part = slice(max(0, int(b) - ty[0] * 256), int(d) - ty[0] * 256), slice(max(0, int(a) - tx[0] * 256), int(c) - tx[0] * 256)
        wet[part] |= whole[part] <= top
    for rings, value in ((city['land'], False), (city['sea'], True), (city.get('isles', []), False)):
        for ring in rings:
            image = Image.new('L', (whole.shape[1], whole.shape[0]))
            ImageDraw.Draw(image).polygon([(pixel(b, a)[0] - tx[0] * 256, pixel(b, a)[1] - ty[0] * 256) for a, b in ring], fill=1)
            wet = np.where(np.asarray(image) > 0, value, wet)
    # Modern quays and breakwaters are rounded off; ponds and reservoirs away from the sea are filled.
    wet = ndimage.gaussian_filter(wet.astype(float), city['ragged'] / size / 2) > .5
    parts, count = ndimage.label(wet)
    big = ndimage.sum(wet, parts, range(1, count + 1))
    wet = np.isin(parts, 1 + np.flatnonzero(big > (900 / size) ** 2))
    parts, count = ndimage.label(~wet)
    big = ndimage.sum(~wet, parts, range(1, count + 1))
    wet = ~np.isin(parts, 1 + np.flatnonzero(big > (160 / size) ** 2))
    if wet.any():
        bank = (ndimage.distance_transform_edt(~wet) - ndimage.distance_transform_edt(wet)) * size / city['metres'] - city['widen']
    else:
        bank = np.full(whole.shape, 999.0)
    # The roofs of today are part of the measurement, a light blur takes most of them out.
    level = ndimage.gaussian_filter(np.where(wet, 0, np.maximum(whole - city.get('base', 0), 0)), 55 / size) * city['relief']

    grid = (np.arange(SIZE) + .5) * SPAN / SIZE - SPAN / 2
    x, z = np.meshgrid(grid, grid)
    turn = math.radians(city['bearing'])
    ahead, right = -z * city['metres'], x * city['metres']
    if pull:
        near = np.maximum(np.hypot(ahead, right), 1)
        stretch = far(near) / near
        ahead, right = ahead * stretch, right * stretch
    east, north = ahead * math.sin(turn) + right * math.cos(turn), ahead * math.cos(turn) - right * math.sin(turn)
    px, py = pixel(lat + north / 111132, lon + east / (111320 * math.cos(math.radians(lat))))
    at = [py - ty[0] * 256 - .5, px - tx[0] * 256 - .5]
    level, bank = (ndimage.map_coordinates(a, at, order=1, mode='nearest') for a in (level, bank))
    if pull:
        level, bank = level / stretch, bank / stretch
    if 'cones' in city:
        # Country drawn nearer than it is becomes narrow: high peaks get their broad shoulders back.
        low, high, wide = city['cones']
        t = np.clip((level - low) / (high - low), 0, 1)
        level += (ndimage.gaussian_filter(level, wide * SIZE / SPAN) - level) * t * t * (3 - 2 * t)
    if 'plain' in city:
        inner, outer, share = city['plain']
        t = np.clip((np.hypot(x, z) - inner) / (outer - inner), 0, 1)
        level *= share + (1 - share) * t * t * (3 - 2 * t)
    if 'dunes' in city:
        top, line, side = city['dunes']
        # Ridges lie across the wind and lean away from it: a long back, a sharp crest and a short steep face. They grow away from the line.
        wave = 9 * np.sin(x * .031 + 1) + 5 * np.sin(x * .083)
        grow = np.clip(((z - line - wave) * side) / 60, 0, 1)
        phase = (z + .16 * x + 11 * np.sin(x * .024 + .7) + 4.5 * np.sin(x * .071 + z * .012)) / 34
        cut = phase - np.floor(phase)
        ridge = np.where(cut < .74, cut / .74, (1 - cut) / .26)
        swell = .55 + .45 * np.sin(x * .029 + 2.4 * np.sin(np.floor(phase) * 2.1) + np.floor(phase) * 1.7)
        small = np.abs(np.sin((z + .3 * x + 2.2 * np.sin(x * .19)) * .36)) * .28
        level += ndimage.gaussian_filter(grow * (top * ridge ** 1.5 * swell + small), .8)
    for width, points, *reach in city.get('rivers', []):
        # A soft line through the points, wandering a little.
        p = np.array(points, float)
        t = np.linspace(0, len(p) - 1, 60 * len(p))
        line = np.stack([ndimage.gaussian_filter1d(np.interp(t, np.arange(len(p)), p[:, k]), 18, mode='nearest') for k in (0, 1)], 1)
        line[:, 1] += (1.1 * np.sin(line[:, 0] * .21) + .5 * np.sin(line[:, 0] * .53)) * city.get('wander', 1)
        near, _ = cKDTree(line).query(np.stack([x.ravel(), z.ravel()], 1))
        near = near.reshape(x.shape) - width / 2
        # The valley floor on both sides lies low.
        t = np.clip((near - 1) / (reach[0] if reach else 32), 0, 1)
        level *= t * t * (3 - 2 * t)
        bank = np.minimum(bank, near)
    for cx, cz, rx, rz in city.get('ponds', []):
        a = np.arctan2(z - cz, x - cx)
        near = (np.hypot((x - cx) / rx, (z - cz) / rz) - 1 - .07 * np.sin(3 * a + cx) - .05 * np.sin(5 * a)) * min(rx, rz)
        t = np.clip((near - .5) / 8, 0, 1)
        level *= t * t * (3 - 2 * t)
        bank = np.minimum(bank, near)
    for width, points in city.get('dams', []):
        p = np.array(points, float)
        t = np.linspace(0, len(p) - 1, 60 * len(p))
        line = np.stack([ndimage.gaussian_filter1d(np.interp(t, np.arange(len(p)), p[:, k]), 18, mode='nearest') for k in (0, 1)], 1)
        near, _ = cKDTree(line).query(np.stack([x.ravel(), z.ravel()], 1))
        bank = np.maximum(bank, width / 2 - near.reshape(x.shape))
    return level, bank


def main():
    name, out = sys.argv[1], sys.argv[2]
    folder = sys.argv[3] if len(sys.argv) > 3 else tempfile.mkdtemp()
    level, bank = survey(CITIES[name], folder)
    dry = np.maximum(level, .05)
    half = resize(dry, 512)
    order, into, _ = drain(half, resize(bank, 512) <= 0)
    m = 514
    area = np.pad(np.ones((512, 512)), 1).ravel().tolist()
    to = into.tolist()
    for k in reversed(order):
        if to[k] != k:
            area[to[k]] += area[k]
    flow = np.log1p(np.array(area).reshape(m, m)[1:-1, 1:-1])
    flow = resize(ndimage.gaussian_filter(flow, .7), SIZE)
    flow = np.clip((flow - np.percentile(flow, 40)) / (np.percentile(flow, 99.6) - np.percentile(flow, 40)), 0, 1)
    gz, gx = np.gradient(dry, SPAN / SIZE)
    silt = np.clip(1 - np.hypot(gx, gz) * 4, 0, 1) * np.clip(.35 + flow, 0, 1)
    height = np.where(bank > 0, dry, np.maximum(bank * .55, LOW))
    code = np.clip((height - LOW) / (HIGH - LOW) * 65535, 0, 65535).astype(int)
    write_png(f'{out}/country_{name.lower()}.png', np.dstack([code >> 8, code & 255, (flow * 255).astype(int), (silt * 255).astype(int)]))
    code = np.clip((bank / REACH * .5 + .5) * 65535, 0, 65535).astype(int)
    full = np.full_like(code, 255)
    write_png(f'{out}/shore_{name.lower()}.png', np.dstack([code >> 8, code & 255, full * 0, full]))
    print(name, 'height', height.max().round(1), 'land', (bank > 0).mean().round(2))


if __name__ == '__main__':
    main()
