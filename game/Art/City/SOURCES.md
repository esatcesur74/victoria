# Şehir varlıkları

Taranmış yüzeyler, modeller ve gökyüzü [Poly Haven](https://polyhaven.com) kaynaklıdır ve CC0 lisanslıdır ([lisans](https://polyhaven.com/license)). Varlık sayfaları `https://polyhaven.com/a/<ad>` adresindedir.

- `surfaces.webp`, `surface_relief.webp`: 16 katmanlı doku dizisi (renk; normal, pürüz, gölge). Katman sırası `CityMesh.cs` sabitleriyle aynıdır: old_planks_02, leafy_grass, clay_roof_tiles_02, rough_plaster_03, rustic_stone_wall, grass_path_2, brown_mud_dry, cobblestone_floor_01, dry_ground_rocks, rock_face_03, brick_wall_02, old_stone_wall, roof_tiles_14, coast_sand_01, forest_ground_04, roof_slates_02. Her katmanın ortalaması sRGB 0,5 değerine getirildi, asıl rengi köşe boyası verir.
- `trees.webp`, `trees_relief.webp`: ağaçların 24 yönden görüntüsü (renk; normal ve gölge), 28 satır, her görünüm 256 piksel. island_tree_01/02, jacaranda_tree ve tree_small_02 Poly Haven modelleridir. Servi, çam, kavak, çınar, karaağaç, zeytin, meyve ağacı, hurma, meşe, kayın, söğüt, mango, banyan, muz, ot, kuru ot, çiçek, saz, eğrelti, funda ve dört çalı türü (9, 10, 20 ve 21. satırlar) bu proje için üretildi. Satır sırası `Port.Nature.cs` içindeki `TreeKind` tablosuyla aynıdır.
- `trees_winter.webp`, `trees_winter_relief.webp`: kavak, çınar, karaağaç, meyve ağacı, meşe, kayın ve söğüdün yapraksız hali, 7 satır. Bu proje için Blender'da üretildi, dış kaynak içermez.
- `rocks.glb`: rock_moss_set_01, sadeleştirildi.
- `dutch_ship_large_01.glb`, `ship_pinnace.glb`: aynı adlı modeller, sadeleştirildi ve gölgeleri köşe rengine işlendi.
- `sky.hdr`: kloofendal_48d_partly_cloudy_puresky.
- `waves.png`: bu proje için üretildi.
- `trees_near.glb`, `trees_sprays.webp`: aynı ağaçların kameraya yakın 3B halleri ve sekiz yaprak demeti. `trees.webp` ile aynı modellerden bu proje için Blender'da üretildi; satır başına bir model, köşe renginde yaprak tonunun karekökü ve gölge, UV2 içinde demet boyu ve dönüşü durur.
- `Country/country_*.png`: beş şehrin çevresindeki aşınmış arazi. Bu proje için `tools/terrain/bake_country.py` ile Blender'da üretildi, dış kaynak veya ölçülmüş yükseklik verisi içermez.
- `People/people_*.glb`: beş şehrin sokak insanları, 75 figür, her birinin bir de uzak hali var. Bedenler ve ten dokuları MakeHuman'dan gelir ve CC0 lisanslıdır ([lisans](https://static.makehumancommunity.org/about/license.html), "MakeHuman system assets" paketi). Bedenleri Blender içinde MPFB eklentisi kurdu; eklentinin kendisi GPL lisanslıdır ve oyuna girmez. Kıyafetler, başlıklar ve yükler bu proje için `tools/people` ile üretildi.
