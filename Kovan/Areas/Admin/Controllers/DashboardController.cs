using Kovan.Areas.Admin.Models;
using Kovan.Core.Interfaces;
using Kovan.Data;
using Kovan.Data.SampleData;
using Kovan.Data.Seed;
using Kovan.Data.SqlLog;
using Microsoft.AspNetCore.Mvc;

namespace Kovan.Areas.Admin.Controllers;

// ===== [CONTROLLER] DashboardController · Adres: /Admin · View'ları: Index, Users, Database (Areas/Admin/Views/Dashboard/) =====
/// <summary>
/// ADMIN MODÜLÜ – Yönetim paneli.
/// Faz 2'de [Authorize(Roles = Roles.Admin)] eklenerek sadece Admin rolüne açılacak.
/// </summary>
[Area("Admin")]
public class DashboardController : Controller
{
    private readonly IStatsService _stats;
    private readonly IUserService _users;

    public DashboardController(IStatsService stats, IUserService users)
    {
        _stats = stats;
        _users = users;
    }

    // GET: /Admin
    // [CONTROLLER → VIEW] Index() action'ı → Areas/Admin/Views/Dashboard/Index.cshtml sayfasını döndürür
    public async Task<IActionResult> Index()
    {
        var stats = await _stats.GetStatsAsync();
        var model = new DashboardViewModel
        {
            Stats = stats,
            ModuleBars = new()
            {
                ("Market", stats.ActiveListingCount, "bar-market"),
                ("Etkinlik", stats.UpcomingEventCount, "bar-events"),
                ("Oda", stats.RoomCount, "bar-topics"),
                ("Yolculuk", stats.RideCount, "bar-carpool"),
            },
            RecentActivities = new()
            {
                "Mekanik Klavye ilanına yeni teklif verildi",
                "Halı Saha Turnuvası kontenjanı doldu",
                "Final Haftası odasında 1 mesaj şikâyet edildi",
                "Manisa → Ankara yolculuğu oluşturuldu",
            }
        };
        return View(model);
    }

    // GET: /Admin/Dashboard/Users
    // [CONTROLLER → VIEW] Users() action'ı → Areas/Admin/Views/Dashboard/Users.cshtml sayfasını döndürür
    public async Task<IActionResult> Users()
    {
        var users = await _users.GetAllAsync();
        var model = users.Select(u => new AdminUserRowViewModel
        {
            Id = u.Id,
            FullName = u.FullName,
            Initials = u.Initials,
            Email = u.Email,
            Department = u.Department,
            Role = u.Role,
            TrustScore = u.TrustScore
        }).ToList();
        return View(model);
    }

    // =====================================================================
    // [VERİTABANI] GET: /Admin/Dashboard/Database → "Canlı Veritabanı" sayfası
    // Listings tablosunu kovan.db dosyasından DÜZ SQL ile okur ve son INSERT/UPDATE/DELETE
    // komutlarını gösterir. Sayfa her 1,5 sn'de DatabaseData'dan yeni veriyi çeker.
    // [CONTROLLER → VIEW] Database() action'ı → Areas/Admin/Views/Dashboard/Database.cshtml
    // =====================================================================
    public async Task<IActionResult> Database([FromServices] DatabaseInspector inspector, [FromServices] SqlCommandLog log)
    {
        var model = new DatabaseViewModel
        {
            DatabasePath = inspector.DatabasePath,
            SelectSql = DatabaseInspector.SelectSql,
            Rows = await inspector.ReadListingsAsync(),
            Log = log.GetAll().ToList()
        };
        return View(model);
    }

    // GET: /Admin/Dashboard/DatabaseData → sayfanın anlık yenilenmesi için JSON
    [HttpGet]
    public async Task<IActionResult> DatabaseData([FromServices] DatabaseInspector inspector, [FromServices] SqlCommandLog log)
    {
        Response.Headers.CacheControl = "no-store";
        return Json(new
        {
            readAt = DateTime.Now.ToString("HH:mm:ss"),
            rows = await inspector.ReadListingsAsync(),
            log = log.GetAll().Select(e => new { e.No, at = e.At.ToString("HH:mm:ss"), e.Kind, e.Sql })
        });
    }

    // POST: /Admin/Dashboard/ResetDatabase → tabloyu boşaltıp örnek ilanları yeniden yazar (sunum öncesi temizlik)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetDatabase([FromServices] AppDbContext db, [FromServices] SampleDataStore store, [FromServices] SqlCommandLog log)
    {
        await DbSeeder.ResetAsync(db, store);
        log.Clear();
        TempData["Info"] = "Veritabanı sıfırlandı: Listings tablosu örnek ilanlarla yeniden dolduruldu.";
        return RedirectToAction(nameof(Database));
    }
}
