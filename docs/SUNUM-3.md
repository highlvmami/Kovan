# Sunum 3: Ekleme / Silme / Güncelleme (Canlı Veritabanı)

**İster:** Bir ekleme, bir silme, bir güncelleme işlemi olmalı ve bunların canlı veritabanında da
değiştiği anlık gösterilebilmeli. (Sunum 1 ve Sunum 2'nin isterleri hazır kabul ediliyor.)

**Karşılığı:** Market ilanları artık **EF Core + SQLite** ile gerçek bir veritabanında (`Kovan/kovan.db`)
tutuluyor. İlan **ekleme**, **düzenleme** ve **silme** işlemleri veritabanına yazılıyor ve
**Yönetim → Canlı Veritabanı** sayfasında tablo ve çalışan SQL komutu anında görünüyor.

| İşlem | Nerede? | Adres | Veritabanına giden SQL |
|---|---|---|---|
| ➕ **Ekleme** | Market → **İlan Ver** | `/Market/Listings/Create` | `INSERT INTO "Listings" (...) VALUES (...)` |
| ✏️ **Güncelleme** | İlan detayı → **Düzenle** | `/Market/Listings/Edit/5` | `UPDATE "Listings" SET ... WHERE "Id" = 5` |
| 🗑️ **Silme** | İlan detayı → **Sil** (veya canlı DB tablosundaki çöp kutusu) | `POST /Market/Listings/Delete/5` | `DELETE FROM "Listings" WHERE "Id" = 5` |
| 🔴 **Canlı izleme** | Yönetim → **Canlı Veritabanı** | `/Admin/Dashboard/Database` | `SELECT ... FROM "Listings"` (her 1,5 sn) |

## Sunumdan önce (2 dk)

1. `dotnet run --project Kovan` → tarayıcıda `http://localhost:5080`
2. **İki pencereyi yan yana koy:**
   - Sol: **Market** (`/Market`)
   - Sağ: **Canlı Veritabanı** (`/Admin/Dashboard/Database`). Market'teki **Canlı DB** butonu da bunu açar.
3. Önceki denemelerden kalan ilanlar varsa Canlı Veritabanı sayfasında **Sıfırla**'ya bas
   (tablo 9 örnek ilanla yeniden dolar).

## Demo akışı (3 dk)

1. **Ekleme:** Market → **İlan Ver** → formu doldur → **İlanı Yayınla**.
   Sağ pencerede yeni satır **yeşil** yanar, SQL günlüğünde `INSERT` görünür.
   (İlan ana sayfada, profilde ve "Kampüste yeni ilanlar" kutusunda da görünür: Sunum 2'nin isteri.)
2. **Güncelleme:** Açılan ilan detayında **Düzenle** → başlığı ve fiyatı değiştir → **Değişiklikleri Kaydet**.
   Sağda değişen hücreler **sarı** yanar, günlükte sadece değişen sütunları içeren `UPDATE` görünür.
3. **Silme:** Aynı ilanda **Sil** → onayla.
   Sağda satır **kırmızı** üstü çizili görünüp kaybolur, günlükte `DELETE` görünür. İlanın adresi artık 404 verir.
4. **Kalıcılık (isteğe bağlı):** Uygulamayı kapatıp aç. Değişiklikler duruyor çünkü veri bellekte değil, `kovan.db` dosyasında.

> **"Gerçekten veritabanında mı?" sorusu için:** Canlı Veritabanı sayfasının üstünde `kovan.db` dosyasının tam yolu yazar.
> Bu dosyayı [DB Browser for SQLite](https://sqlitebrowser.org/) ile açıp `Listings` tablosuna bakılabilir
> (DB Browser'da **F5** ile yenile). Ayrıca uygulamanın çalıştığı terminalde EF Core'un çalıştırdığı SQL komutları da yazılır.
> Sayfadaki tablo EF Core'u kullanmadan, doğrudan `SELECT` ile dosyadan okunur (`Data/DatabaseInspector.cs`).

## Kodda işaretler (VS Code → Ctrl+Shift+F)

| Ara | Ne bulursun? |
|---|---|
| `[CRUD - EKLEME]` | Create action'ı ve `EfListingService.AddAsync` (`_db.Listings.Add` + `SaveChangesAsync`) |
| `[CRUD - GÜNCELLEME]` | Edit action'ları, `ListingEditViewModel`, `Edit.cshtml`, `EfListingService.UpdateAsync` |
| `[CRUD - SİLME]` | Delete action'ı ve `EfListingService.DeleteAsync` (`_db.Listings.Remove`) |
| `[VERİTABANI]` | `AppDbContext`, `DbSeeder`, `SqlLogInterceptor`, `DatabaseInspector`, Program.cs'deki bağlantı ayarı |

## Dosyalar

| Dosya | Görevi |
|---|---|
| `Data/AppDbContext.cs` | EF Core bağlamı; `Listings` tablosu |
| `Data/Seed/DbSeeder.cs` | Açılışta `kovan.db`'yi oluşturur, boşsa örnek ilanları yazar; **Sıfırla** butonu |
| `Core/Services/Db/EfListingService.cs` | `IListingService`'in veritabanı sürümü (ekle / güncelle / sil) |
| `Core/Extensions/ServiceCollectionExtensions.cs` | `SampleListingService` yerine `EfListingService` kaydı. **Controller'lara dokunmadan** veri kaynağı değişti |
| `Areas/Market/Controllers/ListingsController.cs` | `Edit` (GET/POST) ve `Delete` (POST) action'ları |
| `Areas/Market/Views/Listings/Edit.cshtml` | HtmlHelper'larla düzenleme formu (`Html.HiddenFor(m => m.Id)`) |
| `Data/SqlLog/SqlCommandLog.cs` | EF Core'un gönderdiği INSERT/UPDATE/DELETE komutlarını yakalayan interceptor |
| `Data/DatabaseInspector.cs` | Tabloyu doğrudan SQL ile okur |
| `Areas/Admin/Views/Dashboard/Database.cshtml` | Canlı Veritabanı sayfası (1,5 sn'de bir `fetch` ile yenilenir) |

## Bilinen sınırlar

- Giriş sistemi (Identity) henüz yok; bu yüzden her ilan düzenlenip silinebiliyor ve yeni ilanların sahibi örnek kullanıcı (Deniz Arıkan).
- Sadece Market ilanları veritabanında. Etkinlik, oda ve yolculuklar hâlâ örnek veride (sonraki fazlarda taşınacak).
- Render'daki sürümde veritabanı dosyası sunucu yeniden başlayınca sıfırlanır (ücretsiz planda kalıcı disk yok). Sunumu yerelde yapmak daha güvenli.
