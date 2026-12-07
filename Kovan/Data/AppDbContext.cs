using Kovan.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kovan.Data;

// ===== [VERİTABANI] AppDbContext · EF Core + SQLite · Dosya: Kovan/kovan.db =====
/// <summary>
/// Kovan'ın veritabanı bağlamı (EF Core).
/// Her DbSet veritabanında bir tabloya karşılık gelir:
///   Listings → "Listings" tablosu (Market ilanları)
///
/// Sunum 3 kapsamında Market ilanları GERÇEK veritabanında tutulur; ekleme / güncelleme /
/// silme işlemleri kalıcıdır ve /Admin/Dashboard/Database sayfasında anlık izlenir.
/// Diğer modüller (etkinlik, oda, yolculuk) sonraki fazlarda bu bağlama eklenecek.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Listing> Listings => Set<Listing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Listing>(e =>
        {
            e.ToTable("Listings");
            e.HasKey(l => l.Id);
            e.Property(l => l.Title).HasMaxLength(80).IsRequired();
            e.Property(l => l.Description).HasMaxLength(500).IsRequired();
            e.Property(l => l.CourseCode).HasMaxLength(12);
            e.Property(l => l.Condition).HasMaxLength(20);

            // Kullanıcılar henüz veritabanında değil (Identity ile gelecek);
            // bu yüzden sadece OwnerId sütunu tutulur, Owner nesnesi servis tarafından doldurulur.
            e.Ignore(l => l.Owner);
            e.HasIndex(l => l.OwnerId);
        });
    }
}
