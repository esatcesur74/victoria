# Who walks the streets of each city around 1600. The dress is a game reading of period pictures, not a costume study.
def tone(h): return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)) + (0.,)
OWN, SHADE, BARE = (1., 1., 1., 1.), (.66, .66, .66, 1.), None
LINEN, WHITE, LEATHER, BLACK = tone('d9cfb8'), tone('e6dece'), tone('3a271b'), tone('1d1a18')
GREY = 'b9b2a6'; DARK = '241a14'; BROWN = '5a3d26'

def man(**k): return dict(dict(sex=1), **k)
def woman(**k): return dict(dict(sex=0, muscle=.45), **k)
def boy(**k): return dict(dict(sex=1, age=.17, weight=.45, height=.5), **k)
def girl(**k): return dict(dict(sex=0, age=.15, weight=.45, height=.5), **k)

def ottoman(skin, hat, sash, shoe):
    kaftan = dict(gown=dict(hem=.036, flare=.14), front=LINEN, belt=sash, hat=hat, hose=LINEN, shoe=shoe, skin=skin, loose=.010)
    work = dict(gown=dict(hem=.115, flare=.03, folds=.07, colour=tone('7d725c')), belt=sash, hose=tone('7d725c'), hose_loose=.007, shoe=LEATHER, skin=skin, hat=('turban', tone('c9bda2'), tone('a8432f'), .84))
    return kaftan, work

def eastern(skin, hat, big, sash, shoe, veil, hem, face):
    kaftan, work = ottoman(skin, hat, sash, shoe)
    shroud = dict(skin=skin, gown=dict(hem=.020, flare=.10), veil=(OWN, hem, face), shoe=LEATHER, hose=LINEN)
    return dict(
        gentleman=man(**kaftan, pose='ease', walk=True, beard=DARK, age=.55),
        merchant=man(**dict(kaftan, hat=big), pose='talk', beard=BROWN, age=.68, weight=.88, height=.45),
        scholar=man(**dict(kaftan, hat=big), pose='fold', beard=DARK, age=.62, weight=.35, height=.62),
        elder=man(**dict(kaftan, hat=(hat[0], WHITE, *hat[2:])), pose='stick', walk=True, beard=GREY, age=.97, weight=.4, height=.4, load='staff'),
        hand=man(**work, pose='ease', walk=True, beard=DARK, short=True, age=.45, weight=.3, muscle=.7, sleeves=.62),
        idler=man(**work, pose='hips', beard=DARK, short=True, age=.42, weight=.55, muscle=.75, height=.62, sleeves=.62),
        porter=man(**work, pose='back', walk=True, beard=DARK, short=True, age=.6, weight=.5, muscle=.9, load='sack', sleeves=.62),
        sitter=man(**dict(kaftan, gown=dict(hem=.002, flare=.05)), pose='floor', beard=DARK, age=.6, weight=.6, mat=tone('8a3a2c')),
        greybeard=man(**dict(kaftan, gown=dict(hem=.002, flare=.05)), pose='floor', beard=GREY, age=.95, weight=.35, mat=tone('5c5a3a')),
        wife=woman(**shroud, pose='ease', walk=True, age=.5),
        matron=woman(**shroud, pose='fold', age=.72, weight=.85, height=.42),
        carrier=woman(**dict(shroud, veil=(OWN, .200, face)), pose='hold', walk=True, age=.45, weight=.4, load='pannier'),
        widow=woman(**shroud, pose='stick', walk=True, age=.97, weight=.4, height=.35, load='staff'),
        lad=boy(gown=dict(hem=.105, flare=.10), belt=LEATHER, hose=LINEN, shoe=LEATHER, skin=skin, hair=DARK, hat=('cap', tone('a03a2a')), pose='ease', walk=True),
        lass=girl(gown=dict(hem=.045, flare=.16), belt=sash, hose=LINEN, shoe=LEATHER, skin=skin, hair=DARK, hat=('scarf', tone('d8c9a4')), pose='fold'))

izmir = eastern('b98a66', ('turban', tone('e4dccb'), tone('8a2c22')), ('turban', tone('e8e1d2'), tone('8a2c22'), 1.16), tone('8a3428'), tone('7a2c20'), OWN, .100, WHITE)
izmir['sailor'] = man(skin='ad7c58', torso=OWN, sleeve=LINEN, sleeves=.8, gown=dict(hem=.110, flare=.04, folds=.08, colour=tone('46525c')), belt=tone('9a3a2a'), hose=BARE, shoe=LEATHER, beard=DARK, short=True,
    hat=('cap', tone('94332a')), pose='hips', age=.5, muscle=.8)

isfahan = eastern('b58560', ('taj', tone('e4dccb'), tone('a03a2a')), ('taj', tone('d9c48e'), tone('8f3a2a')), tone('b08a3a'), tone('5a6a3c'), OWN, .034, WHITE)

dhoti = dict(torso=BARE, sleeve=BARE, gown=dict(hem=.095, flare=.05, folds=.09), hose=BARE, shoe=BARE, skin='8a5a3c', race='south')
jama = dict(gown=dict(hem=.060, flare=.42, folds=.08, count=12), belt=tone('a03a2a'), hose=LINEN, shoe=tone('8a3020'), skin='96674a', race='south', loose=.002)
sari = dict(torso=SHADE, sleeve=SHADE, sleeves=.30, gown=dict(hem=.022, flare=.10, folds=.07), hose=BARE, shoe=BARE, skin='8a5a3c', race='south', hair=DARK)
surat = dict(
    gentleman=man(**jama, pose='ease', walk=True, beard=DARK, short=True, age=.5, hat=('turban', tone('d9932e'), tone('b8862e'), .92)),
    merchant=man(**jama, pose='talk', beard=DARK, short=True, age=.66, weight=.9, hat=('turban', tone('e6dcc6'), tone('c03a2a'), 1.05)),
    clerk=man(**jama, pose='fold', beard=BROWN, short=True, age=.55, weight=.35, height=.62, hat=('turban', tone('b43f33'), tone('d9b648'), .95)),
    hand=man(**dhoti, pose='ease', walk=True, age=.42, weight=.25, muscle=.65, hair=DARK, hat=('turban', tone('c84a30'), tone('c84a30'), .82)),
    idler=man(**dhoti, pose='hips', age=.5, weight=.45, muscle=.75, beard=DARK, short=True, hat=('turban', tone('e2d6ba'), tone('e2d6ba'), .85)),
    elder=man(**dict(dhoti, torso=OWN), pose='stick', walk=True, age=.97, weight=.3, height=.4, beard=GREY, load='staff', hat=('turban', tone('e9e2d2'), tone('e9e2d2'), .9)),
    porter=man(**dhoti, pose='head', walk=True, age=.55, weight=.35, muscle=.9, beard=DARK, short=True, load='bale', hat=('turban', tone('c8963c'), tone('c8963c'), .7)),
    sitter=man(**dict(dhoti, gown=dict(hem=.002, flare=.03)), pose='floor', age=.6, weight=.5, beard=DARK, mat=tone('a8763c'), hat=('turban', tone('d9932e'), tone('d9932e'), .9)),
    wife=woman(**sari, pose='ease', walk=True, age=.45, veil=(OWN, .215, None)),
    matron=woman(**sari, pose='talk', age=.68, weight=.85, veil=(OWN, .235, None)),
    waterbearer=woman(**sari, pose='head', walk=True, age=.42, weight=.35, load='pot', belt=tone('b8862e')),
    fruitseller=woman(**sari, pose='head', walk=True, age=.6, weight=.6, load='basket'),
    widow=woman(**sari, pose='stick', walk=True, age=.97, weight=.3, height=.35, load='staff', veil=(WHITE, .215, None)),
    lad=boy(**dict(dhoti, gown=dict(hem=.075, flare=.05)), hair=DARK, pose='ease', walk=True),
    lass=girl(**sari, pose='fold'))

pale = dict(skin='d3a583', shoe=LEATHER)
toil = dict(pale, gown=dict(hem=.185, flare=.10, folds=.03), belt=LEATHER, hose=tone('5d5344'), hose_loose=.004, sleeves=.66)
def northern(cap, coif, skirt, hood):
    dressed = dict(pale, torso=SHADE, gown=dict(hem=.014, flare=.30, folds=.06, count=11), collar=(1.75, WHITE), loose=.003)
    return dict(
        hand=man(**toil, pose='ease', walk=True, hair=BROWN, age=.42, weight=.35, muscle=.7, hat=cap),
        idler=man(**toil, pose='hips', hair=DARK, beard=BROWN, short=True, age=.55, weight=.6, muscle=.8, height=.6, hat=cap),
        porter=man(**toil, pose='back', walk=True, hair=BROWN, age=.55, muscle=.9, load='sack', hat=cap),
        sitter=man(**toil, pose='bench', hair=GREY, beard=GREY, age=.92, weight=.5, hat=cap),
        wife=woman(**dressed, pose='ease', walk=True, hair=BROWN, age=.45, hat=coif, apron=skirt),
        market=woman(**dressed, pose='hold', walk=True, hair=BROWN, age=.55, weight=.6, hat=coif, apron=skirt, load='pannier'),
        gossip=woman(**dressed, pose='talk', hair=BROWN, age=.68, weight=.88, height=.42, hat=coif, apron=skirt),
        maid=woman(**dressed, pose='hips', hair=BROWN, age=.36, weight=.35, height=.6, hat=coif),
        widow=woman(**dict(dressed, collar=None, torso=OWN), pose='stick', walk=True, age=.97, weight=.4, height=.35, load='staff', hat=hood),
        lad=boy(**dict(toil, gown=dict(hem=.130, flare=.12), hose=tone('4d4538')), hair=BROWN, pose='ease', walk=True, hat=cap),
        lass=girl(**dressed, hair=BROWN, pose='hold', hat=coif))

venice = northern(('cap', tone('7a2a22')), ('scarf', tone('cdbf9e')), tone('ddd5c4'), ('scarf', tone('3a332e')))
toga = dict(pale, gown=dict(hem=.014, flare=.20, folds=.06), loose=.022, collar=(1.15, WHITE), hat=('flat', BLACK), hair=BROWN)
venice.update(
    senator=man(**toga, pose='ease', walk=True, beard=BROWN, age=.66, weight=.6),
    procurator=man(**dict(toga, hair=GREY), pose='talk', beard=GREY, age=.92, weight=.55, height=.6),
    notary=man(**toga, pose='fold', beard=DARK, short=True, age=.55, weight=.85, height=.42))

breeches = dict(pale, gown=dict(hem=.128, flare=.10, folds=.10, count=8, colour=(.8, .8, .8, 1.)), hose=tone('2b2724'), hat=('wide', BLACK, tone('5b5148')), collar=(2.0, WHITE), hair=BROWN)
amsterdam = northern(('cap', tone('5a4a38')), ('coif', WHITE), tone('e2dccd'), ('coif', tone('2a2624')))
amsterdam.update(
    burgher=man(**breeches, pose='ease', walk=True, beard=BROWN, short=True, age=.55, cloak=(.170, OWN)),
    regent=man(**breeches, pose='talk', beard=BROWN, short=True, age=.7, weight=.95, height=.5, cloak=(.170, OWN)),
    skipper=man(**dict(breeches, collar=(1.3, WHITE)), pose='hips', beard=BROWN, age=.62, muscle=.8, height=.62),
    schoolmaster=man(**dict(breeches, hair=GREY), pose='stick', walk=True, beard=GREY, age=.95, weight=.3, load='staff', cloak=(.120, OWN)))

# Ming dress: robes crossed to the right, short coats over trousers, jackets over pleated skirts; hair is long and pinned up.
INK = '1b1715'; GAUZE = tone('1e1c1d'); COTTON = tone('d8d0bd')
robe = dict(race='east', skin='cfa078', gown=dict(hem=.018, flare=.24, folds=.05), loose=.017, lapel=COTTON, hose=COTTON, shoe=GAUZE, hair=INK, belt=tone('3a2e28'))
coat = dict(race='east', skin='bd8a62', gown=dict(hem=.118, flare=.10, folds=.05), loose=.005, lapel=tone('8a8272'), belt=tone('5a4a38'), hose=tone('8f8672'), hose_loose=.004, shoe=tone('3d342c'), hair=INK, sleeves=.86)
skirted = dict(race='east', skin='d8ad88', gown=dict(hem=.010, flare=.34, folds=.10, count=13, colour=tone('cdbd9d')), loose=.012, lapel=COTTON, shoe=tone('8a3a34'), hair=INK, hat=('bun', tone(INK), tone('c79a4a'), 1.15))
beijing = dict(
    official=man(**dict(robe, belt=tone('b98a3e'), loose=.024), badge=tone('c89a48'), pose='ease', walk=True, beard=INK, age=.62, weight=.6, hat=('gauze', GAUZE)),
    minister=man(**dict(robe, belt=tone('b98a3e'), loose=.024), badge=tone('c89a48'), pose='talk', beard=GREY, age=.93, weight=.55, hat=('gauze', GAUZE)),
    scholar=man(**robe, pose='fold', beard=INK, short=True, age=.55, weight=.35, height=.6, hat=('square', GAUZE)),
    gentleman=man(**robe, pose='ease', walk=True, beard=INK, short=True, age=.5, hat=('square', GAUZE)),
    merchant=man(**robe, pose='talk', beard=INK, short=True, age=.66, weight=.9, height=.45, hat=('melon', GAUZE, tone('a8342a'))),
    elder=man(**robe, pose='stick', walk=True, beard=GREY, age=.97, weight=.4, height=.4, load='staff', hat=('melon', tone('4a3f36'), tone('4a3f36'))),
    hand=man(**coat, pose='ease', walk=True, age=.42, weight=.35, muscle=.7, hat=('cone', tone('c0a064'))),
    idler=man(**coat, pose='hips', age=.5, weight=.5, muscle=.75, beard=INK, short=True, hat=('cloth', tone('4d5560'))),
    porter=man(**coat, pose='yoke', walk=True, age=.52, weight=.35, muscle=.9, load='yoke', hat=('cone', tone('b8965a'))),
    carter=man(**coat, pose='back', walk=True, age=.6, weight=.5, muscle=.9, load='sack', hat=('bun', tone(INK), None, .8)),
    guard=man(**dict(robe, gown=dict(hem=.088, flare=.16, folds=.02, colour=OWN), loose=.004, belt=tone('2a2422'), lapel=tone('c79a4a'), hose=tone('2f2a2a'), hair=None), pose='stick', age=.5, muscle=.85, height=.62, load='spear', hat=('helm', tone('9a9c9e'), tone('6e2a24'), tone('c0322a'))),
    monk=man(race='east', skin='c4946c', torso=tone('8a6f4a'), sleeve=tone('8a6f4a'), gown=dict(hem=.022, flare=.20, folds=.05, colour=tone('8a6f4a')), loose=.020, lapel=tone('5d4a34'), belt=None, hose=COTTON, shoe=tone('5a4a3a'), pose='fold', age=.7, weight=.5),
    sitter=man(**dict(coat, gown=dict(hem=.002, flare=.05)), pose='bench', beard=GREY, age=.93, weight=.45, hat=('cloth', tone('6a5a48'))),
    wife=woman(**skirted, pose='ease', walk=True, age=.44),
    lady=woman(**skirted, pose='fold', age=.4, weight=.4, height=.55),
    matron=woman(**dict(skirted, gown=dict(hem=.010, flare=.30, folds=.10, count=13, colour=tone('5a5566'))), pose='talk', age=.68, weight=.85, height=.42),
    market=woman(**dict(skirted, gown=dict(hem=.026, flare=.26, folds=.09, count=11, colour=tone('6e7480')), hat=('scarf', tone('5a6672'))), pose='hold', walk=True, age=.55, weight=.55, load='pannier'),
    widow=woman(**dict(skirted, gown=dict(hem=.012, flare=.24, folds=.08, colour=tone('4a4640')), hat=('bun', tone('a9a298'), tone('6a5a48'), 1.)), pose='stick', walk=True, age=.97, weight=.4, height=.35, load='staff'),
    lad=boy(race='east', skin='cfa078', gown=dict(hem=.105, flare=.12), lapel=COTTON, belt=tone('7a2f28'), hose=tone('b9ad94'), hose_loose=.005, shoe=GAUZE, hair=INK, hat=('bun', tone(INK), tone('a8342a'), .8), pose='ease', walk=True),
    lass=girl(race='east', skin='d8ad88', gown=dict(hem=.030, flare=.30, folds=.09, colour=tone('d9c6a6')), lapel=COTTON, shoe=tone('8a3a34'), hair=INK, hat=('bun', tone(INK), tone('c0322a'), .9), pose='fold'))

# Keicho dress: kosode for everyone, crossed to the right; hakama and stiff kataginu for the sword-bearers, short coats and
# bare legs for porters, long hair tied at the nape for women. Grown townsmen shave the crown.
STRAW = tone('b39a62'); TABI = tone('d9d2c2'); INDIGO = tone('2c3f5c')
samurai = dict(race='east', skin='cfa078', gown=dict(hem=.022, flare=.26, folds=.10, count=12, colour=tone('4a4a50')), loose=.012, lapel=COTTON, hose=TABI, shoe=TABI, hair=INK, shaved=True, belt=tone('2a2624'), hat=('knot', tone(INK)), sleeves=.93)
kosode = dict(race='east', skin='c99a70', gown=dict(hem=.030, flare=.07, folds=.03), loose=.010, lapel=tone('b9ae98'), hose=None, shoe=STRAW, hair=INK, shaved=True, belt=tone('4a3a2c'), hat=('knot', tone(INK)), sleeves=.88)
short_ = dict(race='east', skin='b9845c', gown=dict(hem=.128, flare=.08, folds=.04), loose=.004, lapel=tone('6f7a86'), belt=tone('6a5a44'), hose=None, shoe=STRAW, hair=INK, sleeves=.62)
kimono = dict(race='east', skin='dbb18c', gown=dict(hem=.014, flare=.10, folds=.04, count=7), loose=.013, lapel=tone('b84a3a'), belt=tone('c79a4a'), hose=None, shoe=STRAW, hair=INK, hat=('fall', tone(INK), COTTON), sleeves=.88)
osaka = dict(
    samurai=man(**dict(samurai, wings=OWN), swords=2, pose='ease', walk=True, age=.5, weight=.45, muscle=.7, height=.55),
    steward=man(**dict(samurai, wings=SHADE, gown=dict(hem=.022, flare=.26, folds=.10, count=12, colour=SHADE)), swords=2, pose='talk', beard=INK, short=True, age=.68, weight=.6),
    ronin=man(**dict(samurai, shaved=False, gown=dict(hem=.030, flare=.22, folds=.10, count=12, colour=tone('5d5346')), hat=('knot', tone(INK), True)), swords=2, pose='fold', beard=INK, short=True, age=.55, weight=.4, muscle=.75),
    retainer=man(**dict(samurai, gown=dict(hem=.115, flare=.16, folds=.06, colour=OWN), hose=INDIGO, shoe=STRAW, hat=('kasa', tone('2e2622'))), swords=1, pose='stick', age=.45, muscle=.8, load='spear'),
    merchant=man(**kosode, pose='talk', age=.64, weight=.85, height=.42),
    clerk=man(**kosode, pose='ease', walk=True, age=.45, weight=.4, load=None),
    elder=man(**dict(kosode, shaved=False, hair=GREY, hat=('melon', tone('4a3324'), tone('4a3324'))), pose='stick', walk=True, beard=GREY, age=.97, weight=.4, height=.38, load='staff'),
    hand=man(**dict(short_, hat=('band', COTTON)), pose='ease', walk=True, age=.42, weight=.35, muscle=.75),
    idler=man(**dict(short_, hat=('knot', tone(INK), True)), pose='hips', age=.5, weight=.5, muscle=.75),
    porter=man(**dict(short_, hat=('kasa', tone('c0a468'))), pose='yoke', walk=True, age=.52, weight=.35, muscle=.9, load='yoke'),
    carter=man(**dict(short_, hat=('band', INDIGO)), pose='back', walk=True, age=.6, weight=.5, muscle=.95, load='sack'),
    monk=man(race='east', skin='c4946c', torso=tone('26221f'), sleeve=tone('26221f'), gown=dict(hem=.020, flare=.20, folds=.05, colour=tone('26221f')), cloak=(.150, tone('8a4a24')), loose=.022, lapel=COTTON, belt=None, hose=TABI, shoe=STRAW, pose='fold', age=.7, weight=.5),
    pilgrim=man(**dict(kosode, torso=tone('d6cdb8'), sleeve=tone('d6cdb8'), gown=dict(hem=.095, flare=.10, folds=.04, colour=tone('d6cdb8')), hose=tone('8f8672'), shaved=False, hat=('kasa', tone('b8965a'))), pose='stick', walk=True, age=.6, load='staff'),
    sitter=man(**dict(short_, gown=dict(hem=.002, flare=.05), hat=('band', COTTON)), pose='bench', age=.8, weight=.45),
    wife=woman(**kimono, pose='ease', walk=True, age=.44),
    lady=woman(**dict(kimono, belt=tone('8a2f2a'), lapel=COTTON), pose='fold', age=.4, weight=.4, height=.55, cloak=(.120, tone('8f3f4a'))),
    matron=woman(**dict(kimono, belt=tone('4a5a4a'), hat=('bun', tone(INK), tone('c79a4a'), .9)), pose='talk', age=.68, weight=.8, height=.42),
    market=woman(**dict(kimono, gown=dict(hem=.060, flare=.08, folds=.04), hat=('scarf', tone('d8d0bd'))), apron=INDIGO, pose='head', walk=True, age=.55, weight=.55, load='basket'),
    widow=woman(**dict(kimono, belt=tone('5a5048'), lapel=COTTON, hat=('scarf', tone('e2dccf'))), pose='stick', walk=True, age=.97, weight=.4, height=.35, load='staff'),
    lad=boy(race='east', skin='cfa078', gown=dict(hem=.110, flare=.10), lapel=COTTON, belt=tone('7a2f28'), hose=None, shoe=STRAW, hair=INK, hat=('knot', tone(INK), True), pose='ease', walk=True),
    lass=girl(race='east', skin='dbb18c', gown=dict(hem=.030, flare=.10, folds=.05), lapel=tone('c0322a'), belt=tone('c79a4a'), shoe=STRAW, hair=INK, hat=('bun', tone(INK), tone('c0322a'), .9), pose='fold'))

# Malacca: a handful of Portuguese in black, Tamils in white cotton, Malays and Javanese in wrapped cloths and a headcloth, Chinese
# traders in their own dress, slaves and porters of every shore.
BATIK, RED = tone('4a2a1c'), tone('8a2a24')
malay = dict(race='east', skin='94633f', torso=OWN, sleeve=OWN, sleeves=.86, gown=dict(hem=.075, flare=.05, folds=.06, colour=BATIK), loose=.006, belt=tone('b8863a'), hose=BARE, shoe=BARE, hair=INK, hat=('cloth', BATIK))
bare = dict(race='east', skin='86572f', torso=BARE, sleeve=BARE, gown=dict(hem=.110, flare=.05, folds=.08), hose=BARE, shoe=BARE, belt=tone('6a4a2c'), hair=INK)
sarong = dict(race='east', skin='a5734c', torso=SHADE, sleeve=SHADE, sleeves=.84, gown=dict(hem=.020, flare=.05, folds=.05), loose=.004, belt=tone('c2a05a'), hose=BARE, shoe=BARE, hair=INK, hat=('bun', tone(INK), tone('d2a850'), 1.05))
fidalgo = dict(breeches, skin='bd8b69')
malacca = dict(
    casado=man(**fidalgo, pose='ease', walk=True, beard=DARK, short=True, age=.55, cloak=(.170, OWN)),
    fidalgo=man(**fidalgo, pose='hips', beard=BROWN, short=True, age=.48, muscle=.75, height=.6, cloak=(.170, OWN)),
    friar=man(skin='c69a78', torso=tone('6b553c'), sleeve=tone('6b553c'), gown=dict(hem=.016, flare=.20, folds=.06, colour=tone('6b553c')), loose=.020, belt=tone('d8ccb0'), shoe=LEATHER, hat=('hood', tone('6b553c')), beard=BROWN, pose='fold', age=.66, weight=.5),
    soldier=man(**dict(breeches, skin='b5825f', collar=(1.4, WHITE), hat=('helm', tone('8f9294'), tone('5a4632'), tone('a8241e'))), pose='stick', beard=DARK, short=True, age=.42, muscle=.85, load='spear'),
    chetti=man(**dhoti | dict(torso=OWN, sleeve=OWN, sleeves=.8), pose='talk', beard=DARK, short=True, age=.64, weight=.92, hat=('turban', WHITE, RED, 1.02)),
    keling=man(**dhoti | dict(torso=OWN, sleeve=OWN, sleeves=.8), pose='ease', walk=True, beard=DARK, short=True, age=.48, hat=('turban', tone('b43f33'), tone('d9b648'), .92)),
    babu=man(**coat | dict(gown=dict(hem=.030, flare=.18, folds=.05)), pose='talk', beard=INK, short=True, age=.6, weight=.7, hat=('square', GAUZE)),
    malay=man(**malay, pose='ease', walk=True, age=.45, weight=.4, muscle=.7, swords=1),
    orangkaya=man(**dict(malay, gown=dict(hem=.030, flare=.06, folds=.06, colour=tone('6a1f22')), hat=('cloth', RED)), pose='fold', beard=INK, short=True, age=.62, weight=.6, swords=1),
    jau=man(**malay, pose='hips', age=.52, weight=.45, muscle=.8),
    hand=man(**dict(bare, hat=('cloth', tone('7a3a2a'))), pose='ease', walk=True, age=.4, weight=.3, muscle=.8),
    porter=man(**dict(bare, hat=('cone', tone('b8965a'))), pose='yoke', walk=True, age=.5, weight=.35, muscle=.9, load='yoke'),
    carrier=man(**dict(bare, skin='5d3a26', race='south', hat=('band', COTTON)), pose='back', walk=True, age=.5, weight=.4, muscle=.95, load='sack'),
    sitter=man(**dict(malay, gown=dict(hem=.002, flare=.03, colour=BATIK)), pose='floor', age=.7, weight=.5, mat=tone('b39a62')),
    nyonya=woman(**sarong, pose='ease', walk=True, age=.42),
    market=woman(**sarong, pose='head', walk=True, age=.55, weight=.55, load='basket'),
    matron=woman(**sarong, pose='talk', age=.68, weight=.85, height=.42),
    waterbearer=woman(**dict(sari, torso=OWN), pose='head', walk=True, age=.42, weight=.35, load='pot'),
    dona=woman(**dict(pale, skin='c4916c', torso=SHADE, gown=dict(hem=.014, flare=.30, folds=.06, count=11), collar=(1.55, WHITE), loose=.003), pose='fold', hair=DARK, age=.45, hat=('scarf', BLACK)),
    lad=boy(**dict(bare, gown=dict(hem=.100, flare=.05)), pose='ease', walk=True),
    lass=girl(**sarong, pose='fold'))

# Manila: Castilians in black and buff, Dominicans, the Chinese of the Parian in blue coats, Tagalogs with a red cloth round the
# head and gold in the ears, a few swordsmen from Dilao, women in striped skirts with a white blouse.
SAYA, PUTONG = tone('5a2f34'), tone('8c2420')
tagalog = dict(race='east', skin='98663f', torso=OWN, sleeve=OWN, sleeves=.80, gown=dict(hem=.105, flare=.05, folds=.07, colour=tone('b9a27c')), loose=.006, belt=tone('7a3a2a'), hose=BARE, shoe=BARE, hair=INK, hat=('cloth', PUTONG))
baro = dict(race='east', skin='ac7a52', torso=tone('ddd2bc'), sleeve=tone('ddd2bc'), sleeves=.86, gown=dict(hem=.018, flare=.08, folds=.05), loose=.006, belt=tone('6a3a2c'), hose=BARE, shoe=BARE, hair=INK, hat=('bun', tone(INK), tone('d2a850'), 1.05))
sangley = dict(coat, gown=dict(hem=.085, flare=.10, folds=.05), hat=('band', tone('2a2a30')))
manila = dict(
    vecino=man(**fidalgo, pose='ease', walk=True, beard=DARK, short=True, age=.56, weight=.6, cloak=(.170, OWN)),
    hidalgo=man(**fidalgo, pose='hips', beard=BROWN, short=True, age=.46, muscle=.75, height=.6, cloak=(.170, OWN)),
    oidor=man(**dict(breeches, gown=dict(hem=.030, flare=.22, folds=.07, colour=BLACK), torso=BLACK, sleeve=BLACK, skin='c39672'), pose='talk', beard=GREY, short=True, age=.78, weight=.55),
    dominican=man(skin='c69a78', torso=tone('dcd4c2'), sleeve=tone('dcd4c2'), gown=dict(hem=.016, flare=.20, folds=.06, colour=tone('dcd4c2')), cloak=(.060, tone('1c1b1e')), loose=.020, belt=tone('2a2624'), shoe=LEATHER, hat=('hood', tone('1c1b1e')), beard=GREY, pose='fold', age=.72, weight=.5),
    austin=man(skin='b98864', torso=tone('201e20'), sleeve=tone('201e20'), gown=dict(hem=.016, flare=.20, folds=.06, colour=tone('201e20')), loose=.020, belt=tone('6a4a2c'), shoe=LEATHER, hat=('hood', tone('201e20')), beard=BROWN, pose='ease', walk=True, age=.55, weight=.6),
    soldier=man(**dict(breeches, skin='b5825f', collar=(1.4, WHITE), hat=('helm', tone('8f9294'), tone('5a4632'), tone('c9a23a'))), pose='stick', beard=DARK, short=True, age=.42, muscle=.85, load='spear'),
    trader=man(**coat | dict(gown=dict(hem=.030, flare=.18, folds=.05)), pose='talk', beard=INK, short=True, age=.6, weight=.7, hat=('square', GAUZE)),
    clerk=man(**coat | dict(gown=dict(hem=.030, flare=.16, folds=.05)), pose='ease', walk=True, age=.44, weight=.4, hat=('square', GAUZE)),
    joiner=man(**sangley, pose='hips', age=.5, weight=.45, muscle=.7),
    sangley=man(**sangley, pose='ease', walk=True, age=.45, weight=.4, muscle=.65),
    porter=man(**dict(sangley, hat=('cone', tone('b8965a'))), pose='yoke', walk=True, age=.5, weight=.35, muscle=.9, load='yoke'),
    chief=man(**dict(tagalog, torso=tone('26303f'), sleeve=tone('26303f'), gown=dict(hem=.045, flare=.06, folds=.07, colour=OWN)), pose='fold', age=.62, weight=.6, swords=1),
    tagalog=man(**tagalog, pose='ease', walk=True, age=.45, weight=.4, muscle=.7),
    boatman=man(**dict(bare, hat=('cloth', PUTONG)), pose='hips', age=.44, weight=.35, muscle=.85),
    carrier=man(**dict(bare, hat=('cone', tone('b39a62'))), pose='back', walk=True, age=.5, weight=.4, muscle=.95, load='sack'),
    sitter=man(**dict(tagalog, gown=dict(hem=.002, flare=.03, colour=tone('b9a27c'))), pose='floor', age=.7, weight=.5, mat=tone('b39a62')),
    dilao=man(**dict(samurai, shaved=False, gown=dict(hem=.030, flare=.22, folds=.10, count=12, colour=tone('4d4a46')), hat=('knot', tone(INK), True)), swords=2, pose='ease', walk=True, beard=INK, short=True, age=.5, weight=.4, muscle=.75),
    dalaga=woman(**baro, pose='ease', walk=True, age=.40),
    market=woman(**dict(baro, hat=('scarf', tone('d8d0bd'))), pose='head', walk=True, age=.55, weight=.55, load='basket'),
    matron=woman(**dict(baro, cloak=(.120, tone('2c3a4a'))), pose='talk', age=.68, weight=.8, height=.42),
    waterbearer=woman(**dict(baro, gown=dict(hem=.045, flare=.06, folds=.05)), pose='head', walk=True, age=.42, weight=.35, load='pot'),
    dona=woman(**dict(pale, skin='c4916c', torso=SHADE, gown=dict(hem=.014, flare=.30, folds=.06, count=11), collar=(1.55, WHITE), loose=.003), pose='fold', hair=DARK, age=.45, hat=('scarf', BLACK)),
    lad=boy(**dict(bare, gown=dict(hem=.100, flare=.05)), pose='ease', walk=True),
    lass=girl(**dict(baro), pose='fold'))

# Timbuktu in the first years of Moroccan rule: Songhay townspeople in wide cotton gowns, scholars in white with large turbans, soldiers
# from Marrakesh in short red coats, veiled Tuareg in indigo, traders from the oases in hooded cloaks, Fulani herders, river people.
INDIGO_, COTTONS = tone('26324a'), tone('dcd2ba')
boubou = dict(race='african', skin='5d3d2a', gown=dict(hem=.030, flare=.26, folds=.08, count=9), loose=.026, hose=COTTONS, shoe=tone('9a7a3a'), hair='17110e')
short_gown = dict(race='african', skin='55382a', gown=dict(hem=.115, flare=.12, folds=.06), loose=.010, hose=tone('8f8468'), hose_loose=.007, shoe=BARE, hair='17110e', sleeves=.55)
loin = dict(race='african', skin='4f3325', torso=BARE, sleeve=BARE, gown=dict(hem=.105, flare=.05, folds=.08), hose=BARE, shoe=BARE, hair='17110e')
wrapper = dict(race='african', skin='583a29', torso=SHADE, sleeve=SHADE, sleeves=.42, gown=dict(hem=.022, flare=.09, folds=.06), hose=BARE, shoe=tone('8a6a3c'), hair='17110e')
arma = dict(skin='a8764f', gown=dict(hem=.090, flare=.16, folds=.07), front=tone('d8c9a4'), belt=tone('3a271b'), hose=tone('cfc4aa'), hose_loose=.010, shoe=tone('7a3424'), loose=.007, hat=('turban', tone('e2d9c4'), tone('8a2c22'), .98))
timbuktu = dict(
    alim=man(**dict(boubou, torso=tone('e3dbc8'), sleeve=tone('e3dbc8'), gown=dict(hem=.026, flare=.26, folds=.08, count=9, colour=tone('e3dbc8'))), pose='talk', beard=GREY, short=True, age=.74, weight=.5, height=.58, hat=('turban', tone('e9e2d2'), tone('e9e2d2'), 1.16)),
    jurist=man(**dict(boubou, cloak=(.120, tone('2c3550'))), pose='ease', walk=True, beard='2a211c', short=True, age=.58, weight=.45, hat=('turban', tone('e6decb'), tone('e6decb'), 1.08)),
    student=man(**boubou, pose='fold', age=.40, weight=.30, height=.55, hat=('cap', tone('e4dbc6'))),
    reader=man(**dict(boubou, gown=dict(hem=.002, flare=.06)), pose='floor', beard=GREY, short=True, age=.9, weight=.45, mat=tone('b39a62'), hat=('turban', tone('e6decb'), tone('e6decb'), 1.05)),
    tujjar=man(**boubou, pose='hips', beard='201814', short=True, age=.62, weight=.82, height=.5, hat=('turban', INDIGO_, INDIGO_, 1.10)),
    townsman=man(**boubou, pose='ease', walk=True, age=.50, weight=.5, hat=('cap', tone('7a3a2a'))),
    tailor=man(**dict(boubou, gown=dict(hem=.002, flare=.06)), pose='floor', age=.5, weight=.55, mat=tone('8a3a2c'), hat=('cap', tone('e4dbc6'))),
    arma=man(**arma, pose='stick', beard=DARK, short=True, age=.48, muscle=.8, height=.56, load='spear'),
    officer=man(**dict(arma, gown=dict(hem=.045, flare=.20, folds=.07), cloak=(.110, tone('e0d6c0'))), pose='hips', beard=DARK, age=.64, weight=.65, swords=1),
    maghribi=man(skin='a87650', torso=tone('d9ceb4'), sleeve=tone('d9ceb4'), gown=dict(hem=.030, flare=.20, folds=.08, colour=tone('d9ceb4')), cloak=(.060, OWN), loose=.020, hose=LINEN, shoe=tone('c09a4a'), beard=DARK, pose='ease', walk=True, age=.6, weight=.55, hat=('hood', OWN)),
    tuareg=man(race='south', skin='8a5d42', gown=dict(hem=.030, flare=.22, folds=.09, count=9), loose=.028, hose=INDIGO_, hose_loose=.008, shoe=LEATHER, veil=(OWN, .270, OWN), pose='stick', walk=True, age=.52, weight=.30, height=.78, load='spear'),
    camelman=man(race='south', skin='7a5038', gown=dict(hem=.085, flare=.14, folds=.07), loose=.012, hose=tone('8f8468'), hose_loose=.008, shoe=LEATHER, belt=LEATHER, beard=DARK, short=True, pose='ease', walk=True, age=.46, weight=.3, height=.6, hat=('turban', tone('cbbf9f'), tone('cbbf9f'), .95)),
    herder=man(**dict(short_gown, skin='6e4833'), pose='stick', walk=True, age=.5, weight=.25, height=.68, load='staff', hat=('cone', tone('b39a62'))),
    hand=man(**dict(short_gown, belt=LEATHER), pose='ease', walk=True, age=.42, weight=.35, muscle=.75),
    porter=man(**loin, pose='head', walk=True, age=.48, weight=.35, muscle=.95, load='slab', hat=('band', tone('cbbf9f'))),
    carrier=man(**loin, pose='back', walk=True, age=.52, weight=.4, muscle=.95, load='sack', hat=('cap', tone('8f8468'))),
    boatman=man(**loin, pose='hips', age=.45, weight=.35, muscle=.85, hat=('cone', tone('b39a62'))),
    elder=man(**boubou, pose='stick', walk=True, beard=GREY, short=True, age=.97, weight=.35, height=.42, load='staff', hat=('cap', tone('e4dbc6'))),
    wife=woman(**wrapper, pose='ease', walk=True, age=.42, hat=('scarf', OWN)),
    market=woman(**dict(wrapper, hat=('scarf', tone('26324a'))), pose='head', walk=True, age=.56, weight=.6, load='basket'),
    waterbearer=woman(**dict(wrapper, torso=OWN, sleeves=.25, gown=dict(hem=.040, flare=.07, folds=.06)), pose='head', walk=True, age=.40, weight=.35, load='pot', belt=tone('b8862e')),
    matron=woman(**dict(wrapper, gown=dict(hem=.018, flare=.18, folds=.08), loose=.020, hat=('scarf', tone('b8862e'))), pose='talk', age=.68, weight=.88, height=.44),
    lady=woman(race='south', skin='a27252', gown=dict(hem=.020, flare=.12), veil=(OWN, .080, None), shoe=tone('9a7a3a'), hose=LINEN, pose='fold', hair=DARK, age=.46, weight=.45),
    lad=boy(**dict(short_gown, gown=dict(hem=.085, flare=.12), hose=BARE), pose='ease', walk=True, hat=('cap', tone('e4dbc6'))),
    lass=girl(**dict(wrapper, gown=dict(hem=.045, flare=.10)), pose='hold'))

# Mexico City: Castilians and Creoles in black, friars grey and white, Nahua men in shirt, short breeches and a cotton cloak knotted
# on the shoulder, women in huipil and skirt with braided hair, free Blacks and mulattos, muleteers, canoe men with long poles.
MANTA = tone('ded5c0')
nahua = dict(race='east', skin='8f5e3e', torso=MANTA, sleeve=MANTA, sleeves=.70, gown=dict(hem=.120, flare=.04, folds=.06, colour=MANTA), loose=.008, belt=tone('8a3a2c'), hose=tone('d2c7ae'), hose_loose=.008, shoe=LEATHER, hair=INK)
tilma = dict(nahua, cloak=(.130, OWN))
huipil = dict(race='east', skin='a06e4a', torso=tone('e2d9c5'), sleeve=tone('e2d9c5'), sleeves=.55, gown=dict(hem=.020, flare=.07, folds=.05), loose=.016, hose=BARE, shoe=BARE, hair=INK, hat=('bun', tone(INK), tone('9a3a34'), 1.05))
moreno = dict(race='african', skin='5a3a28', hair='17110e')
mexico = dict(
    vecino=man(**fidalgo, pose='ease', walk=True, beard=DARK, short=True, age=.55, weight=.6, cloak=(.170, OWN)),
    hidalgo=man(**fidalgo, pose='hips', beard=BROWN, short=True, age=.42, muscle=.7, height=.6, cloak=(.170, OWN)),
    oidor=man(**dict(breeches, gown=dict(hem=.026, flare=.22, folds=.07, colour=BLACK), torso=BLACK, sleeve=BLACK, skin='c39672'), pose='talk', beard=GREY, short=True, age=.80, weight=.55),
    franciscan=man(skin='c69a78', torso=tone('6e6a63'), sleeve=tone('6e6a63'), gown=dict(hem=.016, flare=.18, folds=.06, colour=tone('6e6a63')), loose=.020, belt=tone('d8cfb8'), shoe=LEATHER, hat=('hood', tone('6e6a63')), beard=GREY, pose='ease', walk=True, age=.70, weight=.45),
    dominican=man(skin='c69a78', torso=tone('dcd4c2'), sleeve=tone('dcd4c2'), gown=dict(hem=.016, flare=.20, folds=.06, colour=tone('dcd4c2')), cloak=(.060, tone('1c1b1e')), loose=.020, belt=tone('2a2624'), shoe=LEATHER, hat=('hood', tone('1c1b1e')), beard=BROWN, pose='fold', age=.60, weight=.55),
    alguacil=man(**dict(breeches, skin='b5825f', collar=(1.4, WHITE)), pose='stick', beard=DARK, short=True, age=.45, muscle=.8, load='spear', cloak=(.200, tone('5a2a24'))),
    dealer=man(**dict(breeches, skin='bd8d68', collar=(1.35, WHITE)), pose='talk', beard=BROWN, short=True, age=.62, weight=.85),
    governor=man(**dict(tilma, torso=tone('3a3036'), sleeve=tone('3a3036'), gown=dict(hem=.095, flare=.10, folds=.06, colour=tone('3a3036')), cloak=(.080, OWN)), pose='stick', age=.70, weight=.55, load='staff'),
    macehual=man(**tilma, pose='ease', walk=True, age=.46, weight=.4, muscle=.65),
    farmer=man(**dict(nahua, hat=('cone', tone('c3ab70'))), pose='hips', age=.55, weight=.35, muscle=.75),
    mason=man(**dict(nahua, sleeves=.55), pose='ease', walk=True, age=.40, weight=.4, muscle=.85, hat=('band', tone('8c2f26'))),
    tameme=man(**dict(nahua, torso=BARE, sleeve=BARE, hat=('band', tone('b39a62'))), pose='back', walk=True, age=.50, weight=.4, muscle=.95, load='sack'),
    poler=man(**dict(nahua, torso=BARE, sleeve=BARE), pose='stick', age=.44, weight=.35, muscle=.85, load='staff'),
    sitter=man(**dict(tilma, gown=dict(hem=.002, flare=.05, colour=MANTA)), pose='floor', age=.78, weight=.45, mat=tone('b39a62')),
    elder=man(**dict(tilma, hair='8a827a'), pose='stick', walk=True, age=.97, weight=.35, height=.40, load='staff'),
    muleteer=man(**dict(moreno, skin='6e4630', torso=OWN, sleeve=LINEN, gown=dict(hem=.115, flare=.05, folds=.06), belt=LEATHER, hose=tone('6a5238'), hose_loose=.008, shoe=LEATHER, hat=('cone', tone('6e5a42'))), pose='ease', walk=True, age=.5, weight=.45, muscle=.8),
    coachman=man(**dict(fidalgo, **moreno), pose='fold', age=.45, weight=.5, muscle=.75),
    chino=man(**coat | dict(gown=dict(hem=.030, flare=.18, folds=.05)), pose='talk', beard=INK, short=True, age=.58, weight=.55),
    nahuatl=woman(**huipil, pose='ease', walk=True, age=.42),
    market=woman(**dict(huipil, torso=OWN, sleeve=OWN), pose='head', walk=True, age=.56, weight=.55, load='basket'),
    waterbearer=woman(**dict(huipil, gown=dict(hem=.035, flare=.05, folds=.05)), pose='head', walk=True, age=.40, weight=.35, load='pot'),
    vendor=woman(**dict(huipil, gown=dict(hem=.002, flare=.05)), pose='floor', age=.64, weight=.6, mat=tone('b39a62')),
    matron=woman(**dict(huipil, cloak=(.120, OWN)), pose='talk', age=.70, weight=.8, height=.42),
    mulata=woman(**dict(moreno, skin='7a4d34', torso=SHADE, sleeve=LINEN, sleeves=.7, gown=dict(hem=.016, flare=.24, folds=.07), loose=.004, shoe=LEATHER, hose=LINEN, hat=('scarf', tone('d9b45a'))), pose='hips', age=.42, weight=.5),
    dona=woman(**dict(pale, skin='c4916c', torso=SHADE, gown=dict(hem=.014, flare=.30, folds=.06, count=11), collar=(1.55, WHITE), loose=.003), pose='fold', hair=DARK, age=.45, hat=('scarf', BLACK)),
    lad=boy(**dict(nahua, gown=dict(hem=.095, flare=.05, colour=MANTA)), pose='ease', walk=True),
    lass=girl(**huipil, pose='fold'))

CAST = dict(Izmir=izmir, Isfahan=isfahan, Surat=surat, Venice=venice, Amsterdam=amsterdam, Beijing=beijing, Osaka=osaka, Malacca=malacca, Manila=manila, Timbuktu=timbuktu, Mexico=mexico)
