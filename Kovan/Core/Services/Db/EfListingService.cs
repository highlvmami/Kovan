using Kovan.Core.Entities;
using Kovan.Core.Interfaces;
using Kovan.Data;
using Kovan.Data.SampleData;
using Microsoft.EntityFrameworkCore;

namespace Kovan.Core.Services.Db;

// ===== [VERİTABANI] EfListingService · IListingService'in EF Core + SQLite sürümü =====
/// <summary>
/// Market ilanlarını gerçek veritabanından okur ve yazar.
/// Controller'lar ve View'lar hâlâ sadece IListingService'i bilir; Faz 1'deki
/// SampleListingService yerine bu sınıf DI'a kaydedildi, sayfalara dokunulmadı.
///
///   Ekleme     → AddAsync    → _db.Listings.Add(...)    → INSERT INTO "Listings" ...
///   Güncelleme → UpdateAsync → alanları değiştir         → UPDATE "Listings" SET ...
///   Silme      → DeleteAsync → _db.Listings.Remove(...) → DELETE FROM "Listings" ...
/// </summary>
public class EfListingService : IListingService
{
    private readonly AppDbContext _db;
    private readonly SampleDataStore _store;   // Kullanıcılar henüz örnek veride (Identity ile DB'ye taşınacak)

    public EfListingService(AppDbContext db, SampleDataStore store)
    {
        _db = db;
        _store = store;
    }

    public async Task<IReadOnlyList<Listing>> GetListingsAsync(ListingFilter filter)
    {
        // Tür ve kategori filtresi SQL'de (WHERE) çalışır.
        var query = _db.Listings.AsNoTracking().Where(l => l.IsActive);

        if (filter.Type.HasValue)
            query = query.Where(l => l.Type == filter.Type);

        if (filter.Category.HasValue)
            query = query.Where(l => l.Category == filter.Category);

        IEnumerable<Listing> items = await query.OrderByDescending(l => l.CreatedAt).ToListAsync();

        // Metin aramaları Türkçe büyük/küçük harf duyarsız olsun diye bellekte yapılır
        // (SQLite'ın LOWER() fonksiyonu "İ/ı" harflerini tanımıyor).
        if (!string.IsNullOrWhiteSpace(filter.CourseCode))
            items = items.Where(l => l.CourseCode != null &&
                l.CourseCode.Replace(" ", "").Equals(filter.CourseCode.Replace(" ", ""),
                    StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(filter.Search))
            items = items.Where(l =>
                l.Title.Contains(filter.Search, StringComparison.OrdinalIgnoreCase) ||
                l.Description.Contains(filter.Search, StringComparison.OrdinalIgnoreCase));

        return AttachOwners(items.ToList());
    }

    public async Task<Listing?> GetByIdAsync(int id)
    {
        var listing = await _db.Listings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (listing is not null) AttachOwner(listing);
        return listing;
    }

    public async Task<IReadOnlyList<Listing>> GetLatestAsync(int count)
    {
        var items = await _db.Listings.AsNoTracking()
            .Where(l => l.IsActive)
            .OrderByDescending(l => l.CreatedAt)
            .Take(count)
            .ToListAsync();
        return AttachOwners(items);
    }

    public async Task<IReadOnlyList<string>> GetCourseCodesAsync()
    {
        return await _db.Listings.AsNoTracking()
            .Where(l => l.CourseCode != null)
            .Select(l => l.CourseCode!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    // ---------------------------------------------------------------------
    // [CRUD - EKLEME]  INSERT INTO "Listings" (...) VALUES (...)
    // ---------------------------------------------------------------------
    public async Task<Listing> AddAsync(Listing listing)
    {
        listing.Id = 0;                    // Id'yi veritabanı verir (AUTOINCREMENT)
        listing.CreatedAt = DateTime.Now;
        _db.Listings.Add(listing);
        await _db.SaveChangesAsync();      // ← SQL burada çalışır
        AttachOwner(listing);
        return listing;
    }

    // ---------------------------------------------------------------------
    // [CRUD - GÜNCELLEME]  UPDATE "Listings" SET ... WHERE "Id" = @id
    // EF Core sadece DEĞİŞEN sütunları UPDATE cümlesine koyar (change tracking).
    // ---------------------------------------------------------------------
    public async Task<bool> UpdateAsync(Listing listing)
    {
        var existing = await _db.Listings.FirstOrDefaultAsync(l => l.Id == listing.Id);
        if (existing is null) return false;

        ListingMapper.CopyEditableFields(listing, existing);
        await _db.SaveChangesAsync();      // ← SQL burada çalışır
        return true;
    }

    // ---------------------------------------------------------------------
    // [CRUD - SİLME]  DELETE FROM "Listings" WHERE "Id" = @id
    // ---------------------------------------------------------------------
    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _db.Listings.FirstOrDefaultAsync(l => l.Id == id);
        if (existing is null) return false;

        _db.Listings.Remove(existing);
        await _db.SaveChangesAsync();      // ← SQL burada çalışır
        return true;
    }

    // İlan kartlarında sahibin adı / güven puanı görünsün diye Owner nesnesini bağlar.
    private IReadOnlyList<Listing> AttachOwners(List<Listing> items)
    {
        foreach (var l in items) AttachOwner(l);
        return items;
    }

    private void AttachOwner(Listing listing) =>
        listing.Owner = _store.Users.FirstOrDefault(u => u.Id == listing.OwnerId);
}
