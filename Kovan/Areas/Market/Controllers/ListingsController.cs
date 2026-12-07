using Kovan.Areas.Market.Models;
using Kovan.Core.Entities;
using Kovan.Core.Enums;
using Kovan.Core.Interfaces;
using Kovan.Models;
using Microsoft.AspNetCore.Mvc;

namespace Kovan.Areas.Market.Controllers;

// ===== [CONTROLLER] ListingsController · Adres: /Market · View'ları: Index, Details, Create, Edit (Areas/Market/Views/Listings/) · CRUD: Create / Edit / Delete =====
/// <summary>
/// MARKET MODÜLÜ – İlanlar
/// [Area("Market")] etiketi bu controller'ın Areas/Market klasörüne ait olduğunu söyler.
/// View'lar Areas/Market/Views/Listings/ altında aranır.
/// </summary>
[Area("Market")]
public class ListingsController : Controller
{
    private readonly IListingService _listings;
    private readonly IUserService _users;
    private readonly INotificationService _notifications;

    public ListingsController(IListingService listings, IUserService users, INotificationService notifications)
    {
        _listings = listings;
        _users = users;
        _notifications = notifications;
    }

    // GET: /Market
    // GET: /Market/Listings?type=Sale&category=CourseMaterial&courseCode=YZM 3215
    // Filtre parametreleri query string'den model binding ile otomatik gelir.
    // [CONTROLLER → VIEW] Index() action'ı → Areas/Market/Views/Listings/Index.cshtml sayfasını döndürür
    public async Task<IActionResult> Index(ListingType? type, ListingCategory? category, string? courseCode, string? search)
    {
        var items = await _listings.GetListingsAsync(new ListingFilter(type, category, courseCode, search));

        var model = new ListingIndexViewModel
        {
            Type = type,
            Category = category,
            CourseCode = courseCode,
            Search = search,
            CourseCodes = (await _listings.GetCourseCodesAsync()).ToList(),
            Listings = items.Select(ListingCardViewModel.FromEntity).ToList()
        };
        return View(model);
    }

    // GET: /Market/Listings/Details/3
    // [CONTROLLER → VIEW] Details() action'ı → Areas/Market/Views/Listings/Details.cshtml sayfasını döndürür
    public async Task<IActionResult> Details(int id)
    {
        var listing = await _listings.GetByIdAsync(id);
        if (listing is null) return NotFound();   // → temalı 404 sayfası

        var model = ListingDetailsViewModel.FromEntity(listing);

        // Aynı kategoriden benzer ilanlar
        var similar = await _listings.GetListingsAsync(new ListingFilter(Category: listing.Category));
        model.Similar = similar.Where(l => l.Id != id).Take(3).Select(ListingCardViewModel.FromEntity).ToList();

        return View(model);
    }

    // GET: /Market/Listings/Create  → "İlan Ver" formu (HtmlHelper'larla çizilir)
    [HttpGet]
    // [CONTROLLER → VIEW] Create() action'ı → Areas/Market/Views/Listings/Create.cshtml sayfasını döndürür
    public IActionResult Create() => View(new ListingCreateViewModel());

    // [CRUD - EKLEME]  POST: /Market/Listings/Create → INSERT INTO "Listings" ...
    // Formdaki alanlar model binding ile ListingCreateViewModel'e dolar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ListingCreateViewModel model)
    {
        // DataAnnotations + Validate() kuralları geçmezse form, girilen değerler ve hatalarla geri döner.
        if (!ModelState.IsValid) return View(model);

        var user = await _users.GetCurrentUserAsync();
        var listing = await _listings.AddAsync(model.ToEntity(user.Id));

        // Ortak bildirim merkezi: navbar'daki zil (ViewComponent) bu kaydı gösterir.
        await _notifications.AddAsync(new Notification
        {
            UserId = user.Id,
            Title = "İlanın yayında",
            Message = $"\"{listing.Title}\" Market'te listelendi.",
            Icon = "bi-megaphone",
            Module = "Market",
            Url = Url.Action(nameof(Details), new { id = listing.Id })
        });

        // PRG (Post-Redirect-Get): sayfa yenilenince form tekrar gönderilmesin.
        TempData["Info"] = $"İlanın yayınlandı (#{listing.Id})! Veritabanına eklendi (INSERT); Market listesinde, ana sayfada ve profilinde de görünüyor.";
        return RedirectToAction(nameof(Details), new { id = listing.Id });
    }

    // =====================================================================
    // [CRUD - GÜNCELLEME]  GET: /Market/Listings/Edit/3 → "İlanı Düzenle" formu (dolu gelir)
    // [CONTROLLER → VIEW] Edit() action'ı → Areas/Market/Views/Listings/Edit.cshtml sayfasını döndürür
    // =====================================================================
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var listing = await _listings.GetByIdAsync(id);
        if (listing is null) return NotFound();
        return View(ListingEditViewModel.FromEntity(listing));
    }

    // [CRUD - GÜNCELLEME]  POST: /Market/Listings/Edit/3 → UPDATE "Listings" SET ... WHERE "Id" = 3
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ListingEditViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var updated = await _listings.UpdateAsync(model.ToUpdatedEntity());
        if (!updated) return NotFound();

        TempData["Info"] = $"İlan #{id} güncellendi. Değişiklik veritabanına yazıldı (UPDATE).";
        return RedirectToAction(nameof(Details), new { id });
    }

    // =====================================================================
    // [CRUD - SİLME]  POST: /Market/Listings/Delete/3 → DELETE FROM "Listings" WHERE "Id" = 3
    // Silme, GET ile değil POST + AntiForgeryToken ile yapılır (link ile yanlışlıkla silinmesin).
    // =====================================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var listing = await _listings.GetByIdAsync(id);
        if (listing is null) return NotFound();

        await _listings.DeleteAsync(id);

        TempData["Info"] = $"\"{listing.Title}\" (#{id}) silindi. Kayıt veritabanından kaldırıldı (DELETE).";
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }
}
