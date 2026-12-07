using Kovan.Core.Entities;
using Kovan.Data.SampleData;
using Kovan.Data.SqlLog;
using Microsoft.EntityFrameworkCore;

namespace Kovan.Data.Seed;

// ===== [VERİTABANI] DbSeeder · Uygulama açılırken veritabanını oluşturur ve örnek ilanları yazar =====
/// <summary>
/// 1) kovan.db dosyası yoksa oluşturur (EnsureCreated → CREATE TABLE Listings ...).
/// 2) Listings tablosu boşsa SampleDataStore'daki örnek ilanları veritabanına yazar.
/// Veritabanı zaten doluysa hiçbir şeye dokunmaz; yani eklediğin / sildiğin ilanlar
/// uygulama kapatılıp açılsa da korunur.
/// </summary>
public static class DbSeeder
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.EnsureCreatedAsync();

        if (!await db.Listings.AnyAsync())
        {
            var store = scope.ServiceProvider.GetRequiredService<SampleDataStore>();
            await SeedListingsAsync(db, store);
        }

        // Açılıştaki seed INSERT'leri sunumdaki "SQL günlüğü"nü doldurmasın.
        scope.ServiceProvider.GetRequiredService<SqlCommandLog>().Clear();
    }

    /// <summary>Tabloyu boşaltıp örnek ilanları baştan yazar ("Veritabanını sıfırla" butonu).</summary>
    public static async Task ResetAsync(AppDbContext db, SampleDataStore store)
    {
        await db.Listings.ExecuteDeleteAsync();
        db.ChangeTracker.Clear();
        await SeedListingsAsync(db, store);
    }

    private static async Task SeedListingsAsync(AppDbContext db, SampleDataStore store)
    {
        // Örnek ilanların kopyası yazılır (Id'ler 1..9 korunur ki bildirimlerdeki linkler çalışsın).
        var copies = store.Listings.Select(l => new Listing
        {
            Id = l.Id,
            Title = l.Title,
            Description = l.Description,
            Type = l.Type,
            Category = l.Category,
            CourseCode = l.CourseCode,
            Price = l.Price,
            CurrentBid = l.CurrentBid,
            BidCount = l.BidCount,
            AuctionEndsAt = l.AuctionEndsAt,
            ImageUrl = l.ImageUrl,
            Condition = l.Condition,
            IsActive = l.IsActive,
            OwnerId = l.OwnerId,
            CreatedAt = l.CreatedAt
        });
        db.Listings.AddRange(copies);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }
}
