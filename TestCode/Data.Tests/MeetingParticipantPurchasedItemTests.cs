namespace ModulesRegistry.Data.Tests;

/// <summary>
/// An order can be cancelled, and is refunded when paid, until its item's last refundable date; after it, the order stands and must be
/// paid, also when the participation is cancelled. Without a last refundable date there is no limit.
/// </summary>
[TestClass]
public sealed class MeetingParticipantPurchasedItemTests
{
    private static readonly DateTimeOffset OnTheLastDay = new(2026, 5, 1, 23, 0, 0, TimeSpan.FromHours(2));
    private static readonly DateTimeOffset TheDayAfter = new(2026, 5, 2, 8, 0, 0, TimeSpan.FromHours(2));

    private static MeetingParticipantPurchasedItem Order(DateTime? lastRefundableDate, bool isPaid = false) => new()
    {
        Quantity = 2, ItemPriceEuro = 12.50m, ItemPriceLocal = 140m, LocalCurrency = "SEK",
        PaymentDateTime = isPaid ? new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero) : null,
        MeetingPurchaseableItem = new MeetingPurchaseableItem { LastRefundableDate = lastRefundableDate },
    };

    [TestMethod]
    public void UntilTheLastRefundableDateAnOrderIsCancelled()
    {
        var order = Order(new DateTime(2026, 5, 1));
        Assert.IsTrue(order.CancelIfRefundable(OnTheLastDay), "The day itself is included.");
        Assert.AreEqual(OnTheLastDay, order.CancellationTime);
        Assert.IsFalse(order.IsToBePaid);
    }

    [TestMethod]
    public void AfterTheLastRefundableDateAnOrderMustBePaid()
    {
        var order = Order(new DateTime(2026, 5, 1));
        Assert.IsFalse(order.CancelIfRefundable(TheDayAfter));
        Assert.IsNull(order.CancellationTime);
        Assert.IsTrue(order.IsToBePaid);
    }

    [TestMethod]
    public void WithoutALastRefundableDateAnOrderIsAlwaysCancelled() =>
        Assert.IsTrue(Order(null).CancelIfRefundable(new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero)));

    [TestMethod]
    public void ACancelledPaidOrderIsToBeRefundedUntilItIs()
    {
        var order = Order(null, isPaid: true);
        Assert.IsFalse(order.IsToBeRefunded);
        order.CancelIfRefundable(OnTheLastDay);
        Assert.IsTrue(order.IsToBeRefunded);
        order.RefundDateTime = TheDayAfter;
        Assert.IsFalse(order.IsToBeRefunded);
    }

    [TestMethod]
    public void TheTotalIsForTheQuantity()
    {
        var order = Order(null);
        Assert.AreEqual(25m, order.TotalPriceEuro);
        Assert.AreEqual(280m, order.TotalPriceLocal);
    }
}