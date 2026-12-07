using Kovan.Core.Enums;
using Kovan.Core.Helpers;
using Microsoft.EntityFrameworkCore;

namespace Kovan.Data;

/// <summary>Listings tablosundan ham olarak okunan bir satır.</summary>
public record DbListingRow(
    int Id, string Title, string Type, string Category, string? CourseCode,
    string? Price, string Condition, int OwnerId, bool IsActive, string CreatedAt);

// ===== [VERİTABANI] DatabaseInspector · "Canlı Veritabanı" sayfası tabloyu buradan okur =====
/// <summary>
/// EF Core'u ve servisleri atlayıp kovan.db dosyasına DOĞRUDAN düz SQL gönderir:
///     SELECT * FROM "Listings" ORDER BY "Id" DESC
/// Böylece sayfada görünen tablo, uygulamanın belleğindeki veri değil, gerçekten
/// veritabanı dosyasında yazan veridir.
/// </summary>
public class DatabaseInspector
{
    public const string SelectSql =
        "SELECT \"Id\", \"Title\", \"Type\", \"Category\", \"CourseCode\", \"Price\", \"Condition\", \"OwnerId\", \"IsActive\", \"CreatedAt\" " +
        "FROM \"Listings\" ORDER BY \"Id\" DESC";

    private readonly AppDbContext _db;

    public DatabaseInspector(AppDbContext db) => _db = db;

    /// <summary>Veritabanı dosyasının bilgisayardaki tam yolu (DB Browser for SQLite ile açmak için).</summary>
    public string DatabasePath =>
        Path.GetFullPath(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(_db.Database.GetConnectionString()).DataSource);

    public async Task<List<DbListingRow>> ReadListingsAsync()
    {
        var rows = new List<DbListingRow>();
        var connection = _db.Database.GetDbConnection();
        await connection.OpenAsync();
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = SelectSql;
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var type = (ListingType)reader.GetInt32(2);
                var category = (ListingCategory)reader.GetInt32(3);
                rows.Add(new DbListingRow(
                    Id: reader.GetInt32(0),
                    Title: reader.GetString(1),
                    Type: $"{(int)type} · {type.ToDisplay()}",
                    Category: $"{(int)category} · {category.ToDisplay()}",
                    CourseCode: reader.IsDBNull(4) ? null : reader.GetString(4),
                    Price: reader.IsDBNull(5) ? null : Convert.ToString(reader.GetValue(5), System.Globalization.CultureInfo.InvariantCulture),
                    Condition: reader.IsDBNull(6) ? "" : reader.GetString(6),
                    OwnerId: reader.GetInt32(7),
                    IsActive: reader.GetBoolean(8),
                    CreatedAt: reader.GetString(9) is var c && c.Length > 19 ? c[..19] : reader.GetString(9)));   // saniyeden sonrası kırpılır
            }
        }
        finally
        {
            await connection.CloseAsync();
        }
        return rows;
    }
}
