using Kovan.Core.Entities;
using Kovan.Core.Enums;

namespace Kovan.Core.Services;

/// <summary>
/// Güncelleme sırasında formdan gelen alanları var olan ilana kopyalar.
/// Hem örnek veri servisi hem EF Core servisi aynı kuralı kullansın diye tek yerde.
/// Id, sahibi (OwnerId), oluşturulma tarihi ve teklif bilgileri DEĞİŞMEZ.
/// </summary>
public static class ListingMapper
{
    public static void CopyEditableFields(Listing source, Listing target)
    {
        target.Title = source.Title;
        target.Description = source.Description;
        target.Category = source.Category;
        target.CourseCode = source.CourseCode;
        target.Condition = source.Condition;
        target.Price = source.Type == ListingType.Lend ? null : source.Price;

        // Tür açık artırmaya çevrildiyse 3 günlük süre başlar; artırmadan çıkarıldıysa süre silinir.
        if (source.Type == ListingType.Auction && target.AuctionEndsAt is null)
            target.AuctionEndsAt = DateTime.Now.AddDays(3);
        else if (source.Type != ListingType.Auction)
            target.AuctionEndsAt = null;

        target.Type = source.Type;
    }
}
