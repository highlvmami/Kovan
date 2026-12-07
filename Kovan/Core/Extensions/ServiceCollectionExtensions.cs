using Kovan.Core.Interfaces;
using Kovan.Core.Services.Db;
using Kovan.Core.Services.Sample;
using Kovan.Data;
using Kovan.Data.SampleData;
using Kovan.Data.SqlLog;
using Microsoft.EntityFrameworkCore;

namespace Kovan.Core.Extensions;

/// <summary>
/// Kovan servislerinin DI kayıtlarını tek yerde toplar.
/// Program.cs'de sadece builder.Services.AddKovanServices() çağrılır.
///
/// FAZ 2'DE NE DEĞİŞECEK?
///   AddSingleton&lt;IListingService, SampleListingService&gt;()
///   satırları
///   AddScoped&lt;IListingService, ListingService&gt;()   (EF Core kullanan sürüm)
///   ile değiştirilecek. Controller ve View'lara hiç dokunulmayacak.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddKovanServices(this IServiceCollection services, string connectionString)
    {
        // Örnek veri deposu: uygulama boyunca tek örnek (Singleton) yaşar.
        services.AddSingleton<SampleDataStore>();

        // ===== [VERİTABANI] EF Core + SQLite =====
        // SQL günlüğü (Canlı Veritabanı sayfası için) ve onu dolduran interceptor.
        services.AddSingleton<SqlCommandLog>();
        services.AddSingleton<SqlLogInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseSqlite(connectionString)
            .AddInterceptors(sp.GetRequiredService<SqlLogInterceptor>()));
        services.AddScoped<DatabaseInspector>();

        // Modül servisleri
        // Sunum 3: Market ilanları artık veritabanında → EF Core sürümü (her istekte yeni örnek: Scoped).
        // Eski bellek sürümüne dönmek için: services.AddSingleton<IListingService, SampleListingService>();
        services.AddScoped<IListingService, EfListingService>();
        services.AddSingleton<IEventService, SampleEventService>();
        services.AddSingleton<ITopicService, SampleTopicService>();
        services.AddSingleton<IRideService, SampleRideService>();

        // Ortak altyapı servisleri
        services.AddSingleton<IUserService, SampleUserService>();
        services.AddSingleton<INotificationService, SampleNotificationService>();
        services.AddScoped<IStatsService, SampleStatsService>();   // ilan sayısını veritabanından alır

        return services;
    }
}
