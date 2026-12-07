# Data katmanı

- `AppDbContext.cs` → EF Core bağlamı (SQLite, `Kovan/kovan.db`). Şu an `Listings` tablosu var.
- `Seed/DbSeeder.cs` → açılışta veritabanını oluşturur (`EnsureCreated`), tablo boşsa örnek ilanları yazar.
- `SqlLog/SqlCommandLog.cs` → EF Core'un gönderdiği INSERT / UPDATE / DELETE komutlarını yakalar (Canlı Veritabanı sayfası).
- `DatabaseInspector.cs` → Canlı Veritabanı sayfası için tabloyu doğrudan SQL ile okur.
- `SampleData/SampleDataStore.cs` → bellekteki örnek veri (kullanıcılar, etkinlikler, odalar, yolculuklar ve ilk ilanlar).

Sonraki adım: diğer modüllerin tabloları ve `Migrations/` klasörü.
