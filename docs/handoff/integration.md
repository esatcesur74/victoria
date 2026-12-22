# Entegrasyon devir notu (integration/claude)

Bu dal `balance/fixes-v1` tabanından açıldı. Kullanıcı kararı (2026-12-22): INT işleri burada yapılır. Ortak dala birleştirme ve pano satırlarını entegrasyon sorumlusu yapar. Bu dal başka dalı kendiliğinden birleştirmez.

## INT-02 Ülke ve şehir kimliği (kısmi)

- Envanter: [INT-02_ENVANTER.md](../integration/INT-02_ENVANTER.md).
- Kod (Definitions):
  - `CityDef.Market` eklendi; şehrin kendi pazarına giden rota yüklemede reddedilir.
  - `cities/<şehir>/zumre.json` varsa o dosya okunur, yoksa ortak liste okunur. İzmir'in parmak izi değişmedi.
- Test: CityIdentityTests 3/3; tam paket 353/353.
- Sırada: görünen metinlerde şehir adı, iki mahalleli şehir tanımı.
- Siyaset dalıyla birleşince: `CityProfiles.Estates` önerisi her şehrin `zumre.json` dosyasına yazılabilir.
- Pano önerisi: INT-02 Kısmi.
