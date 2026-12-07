using Microsoft.EntityFrameworkCore;
using ModulesRegistry.Data.Extensions;
using System.Globalization;

namespace ModulesRegistry.Data;

/// <summary>
/// Something a meeting's participants can buy from the organisers: the participation fee, a meal, a bed, a T-shirt. Created by the
/// meeting's organisers. The price is always in euro, and may also be given in the currency of the meeting's country
/// (<see cref="CountryExtensions.LocalCurrency"/>). An item with days checked, such as a lunch, is bought per day it is available
/// (1 = the meeting's first day); with no day checked, it is bought once for the whole meeting.
/// </summary>
public sealed class MeetingPurchaseableItem
{
    public const int DescriptionMaxLength = 50;

    public int Id { get; set; }
    public int MeetingId { get; set; }
    /// <summary>The layout whose participants may buy it, such as a layout's own dinner; null for all the meeting's participants.</summary>
    public int? LayoutId { get; set; }
    /// <summary>A <see cref="MeetingPurchaseableItemCategory"/>.</summary>
    public int Category { get; set; }
    /// <summary>The description in the language of the meeting's country.</summary>
    public string? Description { get; set; }
    /// <summary>The description in English, shown to readers who don't use the language of the meeting's country.</summary>
    public string? EnglishDescription { get; set; }
    /// <summary>How many the meeting can sell in total; for an item with days, how many each day. Null is no limit, as for most meals.</summary>
    public int? NumberAvailable { get; set; }
    /// <summary>How many one participant may buy; for an item with days, each day. Null is no limit.</summary>
    public int? MaxPerParticipant { get; set; }
    public decimal ItemPriceEuro { get; set; }
    /// <summary>The price in the currency of the meeting's country, when it isn't the euro.</summary>
    public decimal? ItemPriceLocal { get; set; }
    /// <summary>
    /// Every participant must buy it, such as the participation fee: once for the meeting, or for an item with days, for each day the
    /// participant takes part that the item is available.
    /// </summary>
    public bool IsMandatory { get; set; }
    /// <summary>
    /// The last day an order can be cancelled, and refunded when paid; after it, an order must be paid also when the order or the
    /// participation is cancelled. Null is no limit.
    /// </summary>
    public DateTime? LastRefundableDate { get; set; }
    public bool AvailableDay1 { get; set; }
    public bool AvailableDay2 { get; set; }
    public bool AvailableDay3 { get; set; }
    public bool AvailableDay4 { get; set; }
    public bool AvailableDay5 { get; set; }
    public bool AvailableDay6 { get; set; }

    public Meeting Meeting { get; set; } = null!;
    public Layout? Layout { get; set; }
    public ICollection<MeetingParticipantPurchasedItem> Purchases { get; set; } = [];
}

public enum MeetingPurchaseableItemCategory
{
    ParticipationFee = 1,
    Meal = 2,
    Accommodation = 3,
    Merchandise = 4,
    Other = 9,
}

public static class MeetingPurchaseableItemExtensions
{
    extension(ModelBuilder builder)
    {
        internal void MapMeetingPurchaseableItem() =>
            builder.Entity<MeetingPurchaseableItem>(entity =>
            {
                entity.ToTable("MeetingPurchaseableItem");
                entity.HasKey(i => i.Id).HasName("PK_MeetingPurchaseableItem");
                entity.Property(i => i.Description).HasMaxLength(MeetingPurchaseableItem.DescriptionMaxLength);
                entity.Property(i => i.EnglishDescription).HasMaxLength(MeetingPurchaseableItem.DescriptionMaxLength);
                entity.Property(i => i.ItemPriceEuro).HasPrecision(9, 2);
                entity.Property(i => i.ItemPriceLocal).HasPrecision(9, 2);
                entity.Property(i => i.IsMandatory).HasDatabaseDefault("0");
                entity.Property(i => i.LastRefundableDate).HasColumnType("date");
                entity.Property(i => i.AvailableDay1).HasDatabaseDefault("0");
                entity.Property(i => i.AvailableDay2).HasDatabaseDefault("0");
                entity.Property(i => i.AvailableDay3).HasDatabaseDefault("0");
                entity.Property(i => i.AvailableDay4).HasDatabaseDefault("0");
                entity.Property(i => i.AvailableDay5).HasDatabaseDefault("0");
                entity.Property(i => i.AvailableDay6).HasDatabaseDefault("0");

                entity.HasIndex(i => i.MeetingId, "IX_MeetingPurchaseableItem_MeetingId");
                entity.HasIndex(i => i.LayoutId, "IX_MeetingPurchaseableItem_LayoutId");

                entity.HasOne(i => i.Meeting)
                    .WithMany(m => m.PurchaseableItems)
                    .HasForeignKey(i => i.MeetingId)
                    .HasConstraintName("FK_MeetingPurchaseableItem_Meeting")
                    .OnDelete(DeleteBehavior.Cascade);

                // The trigger DeleteLayout deletes a layout's items.
                entity.HasOne(i => i.Layout)
                    .WithMany()
                    .HasForeignKey(i => i.LayoutId)
                    .HasConstraintName("FK_MeetingPurchaseableItem_Layout")
                    .OnDelete(DeleteBehavior.ClientCascade);
            });
    }

    extension(MeetingPurchaseableItem item)
    {
        /// <summary>The category's name in the current language.</summary>
        public string CategoryName => item.Category.MeetingPurchaseableItemCategory();

        /// <summary>
        /// The description for the current language: the local one when the reader uses a language of the meeting's country, else the
        /// English one; the other when only one is given.
        /// </summary>
        public string? DescriptionIn(Country? meetingCountry)
        {
            var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            var readsLocal = language != "en" && meetingCountry?.Languages is { } languages && languages.Contains(language, StringComparison.OrdinalIgnoreCase);
            var (preferred, other) = readsLocal ? (item.Description, item.EnglishDescription) : (item.EnglishDescription, item.Description);
            return string.IsNullOrWhiteSpace(preferred) ? other : preferred;
        }

        /// <summary>The category, and the description for the current language when there is one: <c>Meal: Saturday dinner</c>.</summary>
        public string DisplayName(Country? meetingCountry) =>
            item.DescriptionIn(meetingCountry) is { Length: > 0 } description ? $"{item.CategoryName}: {description}" : item.CategoryName;

        public bool IsAvailableDay(int day) => day switch
        {
            1 => item.AvailableDay1,
            2 => item.AvailableDay2,
            3 => item.AvailableDay3,
            4 => item.AvailableDay4,
            5 => item.AvailableDay5,
            6 => item.AvailableDay6,
            _ => false
        };

        public void SetAvailableDay(int day, bool isAvailable)
        {
            switch (day)
            {
                case 1: item.AvailableDay1 = isAvailable; break;
                case 2: item.AvailableDay2 = isAvailable; break;
                case 3: item.AvailableDay3 = isAvailable; break;
                case 4: item.AvailableDay4 = isAvailable; break;
                case 5: item.AvailableDay5 = isAvailable; break;
                case 6: item.AvailableDay6 = isAvailable; break;
            }
        }

        /// <summary>The day numbers the item is available (1 = the meeting's first day); empty when it is for the whole meeting.</summary>
        public IReadOnlyList<int> AvailableDays => [.. Enumerable.Range(1, MeetingParticipantDaysExtensions.MaxDays).Where(item.IsAvailableDay)];

        /// <summary>Whether an order of the item can be cancelled, and refunded when paid, on <paramref name="today"/>.</summary>
        public bool IsRefundable(DateTime today) => item.LastRefundableDate is null || today.Date <= item.LastRefundableDate.Value.Date;

        /// <summary>Unchecks the days after the meeting's last day, such as when the meeting was shortened.</summary>
        public void KeepDaysWithin(int meetingDaysCount)
        {
            for (var day = Math.Max(meetingDaysCount + 1, 1); day <= MeetingParticipantDaysExtensions.MaxDays; day++) item.SetAvailableDay(day, false);
        }
    }
}