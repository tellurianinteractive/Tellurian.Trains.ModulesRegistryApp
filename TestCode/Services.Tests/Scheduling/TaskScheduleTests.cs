using ModulesRegistry.Services.Scheduling;

namespace ModulesRegistry.Services.Tests.Scheduling;

[TestClass]
public sealed class TaskScheduleTests
{
    private static DateTimeOffset Utc(int year, int month, int day, int hour = 0, int minute = 0) => new(year, month, day, hour, minute, 0, TimeSpan.Zero);

    [TestMethod]
    public void OnceIsDueUntilCompleted()
    {
        var run = new Data.ScheduledTaskRun { Name = "Task" };
        Assert.IsTrue(ScheduledTaskRunner.IsDue(TaskSchedule.Once, null, Utc(2026, 12, 2)));
        Assert.IsTrue(ScheduledTaskRunner.IsDue(TaskSchedule.Once, run, Utc(2026, 12, 2)));
        run.LastCompletedAt = Utc(2026, 12, 2);
        Assert.IsFalse(ScheduledTaskRunner.IsDue(TaskSchedule.Once, run, Utc(2027, 12, 2)));
    }

    [TestMethod]
    public void EveryIsCountedFromMidnight() =>
        Assert.AreEqual(Utc(2026, 12, 2, 10, 30), TaskSchedule.Every(TimeSpan.FromMinutes(30)).LatestDueTime(Utc(2026, 12, 2, 10, 47)));

    [TestMethod]
    public void EveryWithNoIntervalIsRefused() =>
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => TaskSchedule.Every(TimeSpan.Zero));

    [TestMethod]
    public void DailyIsTodayAfterItsTime() =>
        Assert.AreEqual(Utc(2026, 12, 2, 2, 0), TaskSchedule.Daily(new TimeOnly(2, 0)).LatestDueTime(Utc(2026, 12, 2, 2, 0)));

    [TestMethod]
    public void DailyIsYesterdayBeforeItsTime() =>
        Assert.AreEqual(Utc(2026, 12, 1, 2, 0), TaskSchedule.Daily(new TimeOnly(2, 0)).LatestDueTime(Utc(2026, 12, 2, 1, 59)));

    [TestMethod]
    public void DailyIsInUtc() =>
        Assert.AreEqual(Utc(2026, 12, 2, 2, 0), TaskSchedule.Daily(new TimeOnly(2, 0)).LatestDueTime(new DateTimeOffset(2026, 12, 2, 4, 0, 0, TimeSpan.FromHours(1))));

    [TestMethod]
    public void MonthlyIsThisMonthAfterItsTime() =>
        Assert.AreEqual(Utc(2026, 12, 1, 3, 0), TaskSchedule.Monthly(1, new TimeOnly(3, 0)).LatestDueTime(Utc(2026, 12, 20)));

    [TestMethod]
    public void MonthlyIsLastMonthBeforeItsTime() =>
        Assert.AreEqual(Utc(2026, 11, 1, 3, 0), TaskSchedule.Monthly(1, new TimeOnly(3, 0)).LatestDueTime(Utc(2026, 12, 1, 2, 0)));

    [TestMethod]
    public void MonthlyOverYearEnd() =>
        Assert.AreEqual(Utc(2026, 12, 15, 3, 0), TaskSchedule.Monthly(15, new TimeOnly(3, 0)).LatestDueTime(Utc(2027, 1, 10)));

    [TestMethod]
    public void MonthlyOnADayAShortMonthLacksIsOnItsLastDay() =>
        Assert.AreEqual(Utc(2027, 2, 28, 3, 0), TaskSchedule.Monthly(31, new TimeOnly(3, 0)).LatestDueTime(Utc(2027, 3, 15)));

    [TestMethod]
    [DataRow(0)]
    [DataRow(32)]
    public void MonthlyOutsideTheDaysOfAMonthIsRefused(int day) =>
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => TaskSchedule.Monthly(day, new TimeOnly(3, 0)));
}