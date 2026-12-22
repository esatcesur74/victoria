# Mali olay kimlikleri (ECO-35)

Kod: `src/Sim/Politics/TermCredit.cs` (`FiscalRecord`, `Id`, `Key`), `SimState.CreditSequence`, `SimState.FiscalRecords`. Test: `src/Sim.Tests/FiscalRecordTests.cs`.

## Kimlik

Her imzalı senet kalıcı bir kimlik alır: `<finansör>-<imza yılı>-<sıra>`, örneğin `vakif-1600-1`. Sıra kayda girer, aynı tohum ve komutlarla aynı kimlik çıkar. Eski kayıtlardaki senet ilk kullanımda `<finansör>-legacy-<vade haftası>` alır.

## Kayıtlar

`s.FiscalRecords` salt okunur bir çıkış kutusudur. Kayıtlar siyaset dalındaki `FiscalEvent(DebtId, Kind, Lender, Guarantor, Amount, WeeksLate, Collected, GuarantorPaid)` ile aynı alanlara sahiptir; INT bire bir aktarabilir.

| Ne zaman | Kind | Amount | Diğer |
|---|---|---|---|
| Vade geçti | `late` | Vadedeki toplam alacak | — |
| Aynı hafta, kefil ödediyse | `guarantor_lost` | Kefilin ödediği | `GuarantorPaid` |
| Gecikmeden sonra ilk tahsilat, borç hâlâ açıksa | `partial` | Vadedeki alacak | `Collected` (yalnız şehrin finansöre ödediği) |
| Gecikmiş senet tamamen kapandı | `settled` | Vadedeki alacak | `Collected`, `GuarantorPaid` |

- Gecikme ve kefil ödemesi iki ayrı kayıttır.
- Zamanında ödenen senet kayıt üretmez.
- `Collected` kefile yapılan geri ödemeyi saymaz. Böylece `Amount − Collected − GuarantorPaid` kesin kaybı verir (POL-47).
- Kayıt yükleme sonrası aynı kayıtlar oluşur, `partial` bir kez yazılır.

## INT için

Siyaset dalında `s.Fiscal.React(s, new FiscalEvent(...))` haftalık olarak `FiscalRecords` üzerinden beslenmeli. `Seen` kümesi tekrarı önler. `written_off` bu dalda üretilmiyor; borç silme kararı eklenirse aynı kalıpla yazılır.
