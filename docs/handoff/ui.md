# Arayüz devir notu (feature/ui)

Dal: `feature/ui` (`balance/fixes-v1` üzerinden). Görsel tasarım panonun dışında; kod birleştirmesi ortak dal sorumlusuna aittir.

## Yapılanlar
- Figma'da onaylanan ekranlar Godot'ya taşındı, tüm arayüz metni İngilizce:
  giriş, yükleme, ayarlar, vali oluşturma, ana HUD, olay kartı, 2D sancak haritası, Eski Dünya haritası.
- Yeni dosyalar: `game/Scripts/UI/*` (Ui, Lexicon, TitleScreen+LoadingScreen, SettingsScreen, CharacterScreen, MapScreen),
  `game/Scripts/Main.Hud.cs`, `Main.Event.cs`, `Main.Flow.cs`, varlıklar `game/Art/UI/` (kaynaklar `CREDITS.md`).
- `Main.cs`: `Build()` yeni HUD'u kurar; `ShowCrisis` `Main.Event.cs`'e taşındı. Smoke testin kullandığı düğüm adları korunuyor
  (`market`, `budget`, `decisions`, `detail` kutuları alt menünün çekmecesinde).
- Ayarlar `user://settings.cfg`, vali seçimleri `user://governor.cfg` içinde. Simülasyon bu dalda vali verisini okumuyor
  (feature/politics'teki `Governor.cs` ile bağlanmalı).

## Test
- `dotnet build game/Victoria.csproj`
- `xvfb-run Godot --path game -- --smoke-test` → `SMOKE PASS`
- `xvfb-run Godot --path game --resolution 1600x960 -- --ui-tour=/tmp/shots` her ekranın PNG'sini yazar ve yükleme ekranından oyuna geçişi doğrular.

## Açık işler
- Çekmece içeriği (pazar, hazine, kararlar…) ve simülasyon verisi (mal, bina, olay varyantı, bildirim metinleri) hâlâ Türkçe.
- Olay kartındaki karakter alanı 3D model için yer tutucu.
- Hız düğmeleri 1×/2×/4× (WeekClock yalnız 1, 2, 4 kabul ediyor; tasarımdaki 3× yerine 4×).
