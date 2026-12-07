using Kovan.Core.Interfaces;
using Kovan.Data.SampleData;

namespace Kovan.Core.Services.Sample;

/// <summary>IStatsService'in örnek veri sürümü (Faz 1).</summary>
public class SampleStatsService : IStatsService
{
    private readonly SampleDataStore _store;
    private readonly IListingService _listings;

    // İlan sayısı artık veritabanından (IListingService) gelir; diğer modüller hâlâ örnek veride.
    public SampleStatsService(SampleDataStore store, IListingService listings)
    {
        _store = store;
        _listings = listings;
    }

    public async Task<PlatformStats> GetStatsAsync()
    {
        var stats = new PlatformStats(
            UserCount: _store.Users.Count,
            ActiveListingCount: (await _listings.GetLatestAsync(int.MaxValue)).Count,
            UpcomingEventCount: _store.Events.Count(e => e.StartsAt >= DateTime.Now),
            RoomCount: _store.Rooms.Count,
            RideCount: _store.Rides.Count(r => r.DepartureAt >= DateTime.Now),
            PendingReportCount: _store.Messages.Count(m => m.ReportCount > 0));
        return stats;
    }
}
