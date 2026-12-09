using Microsoft.EntityFrameworkCore;
using ModulesRegistry.Data.Extensions;

namespace ModulesRegistry.Data;

/// <summary>
/// An item a meeting participant has ordered (<see cref="MeetingPurchaseableItem"/>): one row per item and day, more of the same is
/// <see cref="Quantity"/>. The prices are copied from the item when ordered, so a later price change doesn't change an order. An order
/// is never deleted while its participant is kept (a participant is deleted only with the meeting): it is cancelled, which is possible
/// only until the item's last refundable date (<see cref="MeetingPurchaseableItem.LastRefundableDate"/>). After that date, the order
/// must be paid, also when the participant cancels the participation.
/// </summary>
public sealed class MeetingParticipantPurchasedItem
{
    public const int InvoiceNumberMaxLength = 20;

    public int Id { get; set; }
    public int MeetingParticipantId { get; set; }
    public int MeetingPurchaseableItemId { get; set; }
    /// <summary>The meeting's day (1 = the first day) for an item with days; null for an item bought for the whole meeting.</summary>
    public byte? Day { get; set; }
    public int Quantity { get; set; } = 1;
    /// <summary>The price of one, in euro, when ordered; null when the item wasn't sold for euro.</summary>
    public decimal? ItemPriceEuro { get; set; }
    /// <summary>The price of one, in <see cref="LocalCurrency"/>, when ordered; null when the item had no local price.</summary>
    public decimal? ItemPriceLocal { get; set; }
    /// <summary>The ISO 4217 code of <see cref="ItemPriceLocal"/>, the currency of the meeting's country when ordered.</summary>
    public string? LocalCurrency { get; set; }
    public DateTimeOffset OrderedTime { get; set; }
    /// <summary>When the order was cancelled, by the participant or with the participation; null while it stands.</summary>
    public DateTimeOffset? CancellationTime { get; set; }
    public string? InvoiceNumber { get; set; }
    public DateTimeOffset? InvoiceDateTime { get; set; }
    public DateTimeOffset? PaymentDateTime { get; set; }
    /// <summary>When a paid and then cancelled order was paid back.</summary>
    public DateTimeOffset? RefundDateTime { get; set; }

    public MeetingParticipant MeetingParticipant { get; set; } = null!;
    public MeetingPurchaseableItem MeetingPurchaseableItem { get; set; } = null!;
}

public static class MeetingParticipantPurchasedItemExtensions
{
    extension(ModelBuilder builder)
    {
        internal void MapMeetingParticipantPurchasedItem() =>
            builder.Entity<MeetingParticipantPurchasedItem>(entity =>
            {
                entity.ToTable("MeetingParticipantPurchasedItem");
                entity.HasKey(p => p.Id).HasName("PK_MeetingParticipantPurchasedItem");
                entity.Property(p => p.Quantity).HasDatabaseDefault("1");
                entity.Property(p => p.ItemPriceEuro).HasPrecision(9, 2);
                entity.Property(p => p.ItemPriceLocal).HasPrecision(9, 2);
                entity.Property(p => p.LocalCurrency).HasMaxLength(CountryExtensions.CurrencyLength).IsFixedLength(true);
                entity.Property(p => p.InvoiceNumber).HasMaxLength(MeetingParticipantPurchasedItem.InvoiceNumberMaxLength);

                entity.HasIndex(p => new { p.MeetingParticipantId, p.MeetingPurchaseableItemId, p.Day }, "IX_MeetingParticipantPurchasedItem_Participant_Item_Day").IsUnique().HasFilter(null); // NULL days count as equal: one row for a whole-meeting item.
                entity.HasIndex(p => p.MeetingPurchaseableItemId, "IX_MeetingParticipantPurchasedItem_MeetingPurchaseableItemId");

                // The trigger DeleteMeetingParticipant deletes a participant's orders.
                entity.HasOne(p => p.MeetingParticipant)
                    .WithMany(mp => mp.PurchasedItems)
                    .HasForeignKey(p => p.MeetingParticipantId)
                    .HasConstraintName("FK_MeetingParticipantPurchasedItem_MeetingParticipant")
                    .OnDelete(DeleteBehavior.ClientCascade);

                // An ordered item isn't deleted (MeetingService); the trigger DeleteLayout deletes the orders of a layout's items.
                entity.HasOne(p => p.MeetingPurchaseableItem)
                    .WithMany(i => i.Purchases)
                    .HasForeignKey(p => p.MeetingPurchaseableItemId)
                    .HasConstraintName("FK_MeetingParticipantPurchasedItem_MeetingPurchaseableItem")
                    .OnDelete(DeleteBehavior.NoAction);
            });
    }

    extension(MeetingParticipantPurchasedItem order)
    {
        public bool IsCancelled => order.CancellationTime.HasValue;
        public bool IsPaid => order.PaymentDateTime.HasValue;

        /// <summary>Standing and not paid yet.</summary>
        public bool IsToBePaid => !order.IsCancelled && !order.IsPaid;

        /// <summary>Paid, then cancelled, and not paid back yet.</summary>
        public bool IsToBeRefunded => order.IsCancelled && order.IsPaid && order.RefundDateTime is null;

        public decimal? TotalPriceEuro => order.ItemPriceEuro * order.Quantity;
        public decimal? TotalPriceLocal => order.ItemPriceLocal * order.Quantity;

        /// <summary>
        /// Cancels the order when its item is still refundable (<see cref="MeetingPurchaseableItemExtensions"/>); after the last
        /// refundable date it stands and must be paid. The order's item must be loaded. Returns whether the order is cancelled.
        /// </summary>
        public bool CancelIfRefundable(DateTimeOffset now)
        {
            if (order.IsCancelled) return true;
            if (!order.MeetingPurchaseableItem.IsRefundable(now.Date)) return false;
            order.CancellationTime = now;
            return true;
        }
    }
}