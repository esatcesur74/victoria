# Hazine defteri (ECO-26)

Kod: `src/Sim/Economy/CashBook.cs`, rapor `src/Sim.Cli/CashBookReport.cs`, test `src/Sim.Tests/CashBookTests.cs`.

## Ne yapar

`SimState.CashBook` her yıl için açılış, kapanış ve kategori başına hazine akışını tutar.
- Her haftalık sistem (`TickRunner`), alt adımlar (gümrük, vergiler, yükümlülükler, havale, faiz, yıl sonu yükümlülükleri, iaşe, vadeli kredi, şehirler, panayır, meclis, ağ, yönetim, değirmen, eğitim), olaylar, üç yıllık değerlendirme ve her oyuncu komutu (`command:<tür>`) nakit önce/sonra farkıyla ölçülür.
- İç içe ölçüm üst kalemden düşülür, iki kez sayılmaz.
- `Unattributed` = kapanış − açılış − akışlar toplamı. Bütün testlerde ve beş tohumluk koşularda 0.
- Merkezin payı (`CentralTake`): havale, yükümlülükler, yıl sonu yükümlülükleri ve faiz giderleri toplamı.
- Defter simülasyonu değiştirmez. Regional ve finance koşuları önceki sonuçlarla aynı (4/5, tohum 2 azil).
- Son 120 yıl tutulur, kayda girer.

## Rapor

`balance` komutu her tohum için `treasury-<tohum>.csv` yazar: `year,category,amount`. Özel satırlar `_opening`, `_closing`, `_central_take`, `_unattributed`.

## İlk ölçüm (regional, 5 tohum, yıllık ortalama, akçe)

| Kalem | Ortalama |
|---|---|
| taxes | +85.751 |
| settlement | +8.984 (ilk yıldaki stok satışı dahil) |
| wages | −78.218 |
| obligations:year | −10.517 |
| network | −4.946 |
| modifier | −2.066 |

Vergiler maaş ve yükümlülükleri tam karşılamıyor. Ölçüm f0f16a7 üzerinde; defterli ve deftersiz koşuların yıllık dosyaları birebir aynı. Ayrıntılı inceleme ECO-34'te.
