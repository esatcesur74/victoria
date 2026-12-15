# Vali devrinde bekleyen kararlar (POL-42)

Görev azille ya da 1700 kapanışıyla bitince açık kalanlar halefe **bir kez** devredilir; ödül ya da ceza verilmez (`TermEnd.Close`):

- Açık dilekçeler → `handed_over` (söz verilmiş olanlar dahil). Zümre etkisi eklenmez.
- Yargılanmamış söz → `Result = handed_over`; zümre ve itibar etkisi yok.
- Karar bekleyen başarısız temsilci → karar düşer, ceza yok.
- Tek özet bildirim: "açık N karar halefe devredildi".

Serbest oyunda aynı vali devam eder; o sırada açılanlar bir sonraki bitişte devredilir. Miras (`Legacy.Apply`) her bitişte taze puana bir kez uygulanır; ending sabittir, hikâyede bir kez geçer. Yeniden yükleme devri tekrarlamaz.

Oyun varsayımı: devrin etkisiz olması denge içindir; tarihte halefe kalan taahhütlerin akıbeti değişkendi.
