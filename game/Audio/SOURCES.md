# Ses ve müzik

Hepsi serbest kaynaklıdır; satışta kullanılabilir, ad verme zorunluluğu yoktur.

## Müzik
`music_*.ogg` bu proje için bestelendi ve seslendirildi. Çalgılar [Versilian Community Sample Library](https://github.com/sgossner/VCSL) kayıtlarıdır (CC0): saz yerine Strumstick, kanun yerine çekilen Psaltery, ney yerine Baroque Tenor Recorder, vurmalılar Darbuka ve Frame Drum; Venedik ve Amsterdam'da Italian ve Flemish Harpsichord ile Baroque Bass Recorder, Surat'ta sitar yerine Dan Tranh. Bir ezgiyi bütün çalgılar kendi süslemesiyle birlikte çalar.

- `music_title`: nihavend, 10 zamanlı. Giriş ekranı.
- `music_harbour`: rast, düyek (8 zamanlı). Gündüz.
- `music_caravan`: hüseyni, aksak (9 zamanlı). Gündüz.
- `music_night`: hicaz, serbest ölçülü. Gece.
- `music_venice`: romanesca bası üzerine çeşitlemeler (klavsen, blokflüt).
- `music_amsterdam`: almande; uzun notalar tekrarda dönemin usulüyle bölünür.
- `music_isfahan`: şur dizisinde serbest giriş ve altı zamanlı reng.
- `music_surat`: yaman dizisi, dem sesi, serbest giriş ve on altı zamanlı bölüm.

Makam aralıkları oyun için yaklaşık alındı; ezgiler tarihsel eserlerin kopyası değildir.

## Sesler
Wikimedia Commons üzerindeki [PDsounds.org](https://commons.wikimedia.org/wiki/Category:PDsounds.org) kayıtlarından kesildi ve gürültüsü temizlendi (kamu malı): Gull 1, Gull 2, Boat by a wharf 1, Boat landing at a wharf, Shaking coins in palm, Bag of coins, Turning a page, Hitting wooden pole, Hardcover books dropped, Wooden desk drawer, Knocking on wood or door, Striking a bell 15cm large, Dull thud, Writing with inkpen, Creaky wooden casket, Medium rooster crowing, Sheep bleating, Herd of goats bleating, Dove cooing, Birdsong mild sunny day, Festival concert people crowd.

`sea`, `wind`, `night`, `travel` ve `harbour` içindeki su sesi bu proje için üretildi.

## Hesapla üretilenler
`tools/audio/compose.py` kayıt kullanmadan üretir (`blender -b --python tools/audio/compose.py -- game/Audio [ad]`): ud tel modeli, ney, def.

- `music_market`: uşşak, düyek. Gündüz. `music_roads`: nihavend, üç zamanlı. Gündüz. `music_vigil`: hüseyni ney taksimi. Gece.
- `rain`, `lap` (taşa vuran su), `hammer`, `anvil`, `hooves`, `slip`, `denied`.

`--audio-driver Dummy -- --sound-tour` sesleri çalıp düzeylerini yazar; sessizlik veya taşma varsa 1 ile çıkar.
