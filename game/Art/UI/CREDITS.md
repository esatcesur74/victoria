# Interface art credits

## Paintings (public domain)
- `Paintings/title.jpg`: Bonaventura Peeters, *An Oriental Harbour*, 17th century (Web Gallery of Art, via Wikimedia Commons).
- `Paintings/loading.jpg`, `Paintings/event.jpg`: Thomas Wijck, *A Levantine Harbour*, 17th century, Rijksmuseum SK-A-2113 (via Wikimedia Commons).

- `Paintings/build.jpg`: a softened picture of the game's own harbour of Izmir.

## Icons (CC BY 3.0)
`Icons/*.png` are recoloured icons from https://game-icons.net by Lorc, Delapouite and other contributors,
licensed under Creative Commons Attribution 3.0 (https://creativecommons.org/licenses/by/3.0/).

## Portraits
`Portraits/*.png` are rendered in the game (`--portraits`) from the layers in `Characters/Governor/`.

## Characters
`Characters/*.png` are renders of 3D figures made for this project in Blender. Base human mesh, shape targets, eyes and
skin photographs: MakeHuman system assets (CC0, http://www.makehumancommunity.org). Hair, clothing, headwear and
textile patterns were made for the game; they are inspired by the period, not exact reconstructions.
`Characters/Governor/` holds layers cut from the same renders by `tools/characters/governor_layers.py`
and `wardrobe_layers.py`. `cap_*.png` are headwear modelled for this project (`tools/characters/headwear.py`), `weave_*.png` are
motifs drawn by `tools/characters/weaves.py`. Both follow the shapes of the period freely.

## Maps
- `Maps/aegean.jpg`: painted by `tools/maps/bake_aegean.py` from AWS Terrain Tiles elevation (Mapzen terrarium, see docs/WORLD_MAP.md).
- `Maps/start.jpg`, `Maps/start_realms.png`: painted by `tools/maps/bake_start.py` from NASA Blue Marble (public domain), Natural Earth coast, rivers and lakes (public domain) and AWS Terrain Tiles elevation. The countries are those of `Maps/world_realms.png`, see the next line.
- `Cities/Large/*.jpg`: pictures of the game's own 3D cities.
- `Maps/world.jpg`, `Maps/world_realms.png`, `Maps/world_names.json`: painted by `tools/maps/bake_world.py` from `Relief.jpg` (Natural Earth II, public domain) and the earlier political sheet `tools/maps/political_1600.jpg`. That sheet follows aourednik/historical-basemaps `world_1600` (GPL-3.0 data) plus about 60 approximate polities added for the game. The Americas (about 60 peoples and five Spanish and Portuguese territories) are drawn by the script itself. Sweden, Siberia, the Kamchatka peninsula and the Mughal provinces were adjusted by hand. These are game assumptions, not exact history. Trade lanes are representative.

## Fonts (SIL Open Font License 1.1)
- Alegreya by Huerta Tipográfica (`Fonts/OFL-Alegreya.txt`).
- Fira Sans by Carrois Apostrophe (`Fonts/OFL-FiraSans.txt`).

## Torn bands and panels
`Bands/*.png` were generated procedurally for this project.
