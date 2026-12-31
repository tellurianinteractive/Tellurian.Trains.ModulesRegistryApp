namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// When a task is due, in UTC. The app sleeps when idle (the F1 plan has no Always On), so a task can't be run at an exact time:
/// <see cref="LatestDueTime"/> is the latest time it should have run, and the runner runs it when it hasn't completed since then.
/// </summary>
public abstract record TaskSchedule
{
    /// <summary>The latest time at or before <paramref name="now"/> when the task was due.</summary>
    public abstract DateTimeOffset LatestDueTime(DateTimeOffset now);

    /// <summary>Every <paramref name="interval"/>, counted from midnight UTC (every 30 minutes is at :00 and :30).</summary>
    public static TaskSchedule Every(TimeSpan interval)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(interval, TimeSpan.Zero);
        return new EverySchedule(interval);
    }

    /// <summary>Every day at <paramref name="at"/> UTC.</summary>
    public static TaskSchedule Daily(TimeOnly at) => new DailySchedule(at);

    /// <summary>Every month on <paramref name="day"/> at <paramref name="at"/> UTC; on the last day in months with fewer days.</summary>
    public static TaskSchedule Monthly(int day, TimeOnly at)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(day, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(day, 31);
        return new MonthlySchedule(day, at);
    }

    /// <summary>Once only: due until the task has completed.</summary>
    public static TaskSchedule Once { get; } = new OnceSchedule();

    private static DateTimeOffset Utc(DateOnly date, TimeOnly time) => new(date.ToDateTime(time), TimeSpan.Zero);

    private sealed record OnceSchedule : TaskSchedule
    {
        public override DateTimeOffset LatestDueTime(DateTimeOffset now) => DateTimeOffset.MinValue;
    }

    private sealed record EverySchedule(TimeSpan Interval) : TaskSchedule
    {
        public override DateTimeOffset LatestDueTime(DateTimeOffset now) =>
            new(now.UtcTicks - now.UtcTicks % Interval.Ticks, TimeSpan.Zero);
    }

    private sealed record DailySchedule(TimeOnly At) : TaskSchedule
    {
        public override DateTimeOffset LatestDueTime(DateTimeOffset now)
        {
            var today = Utc(DateOnly.FromDateTime(now.UtcDateTime), At);
            return today <= now ? today : today.AddDays(-1);
        }
    }

    private sealed record MonthlySchedule(int Day, TimeOnly At) : TaskSchedule
    {
        public override DateTimeOffset LatestDueTime(DateTimeOffset now)
        {
            var utc = now.UtcDateTime;
            var thisMonth = DueIn(utc.Year, utc.Month);
            if (thisMonth <= now) return thisMonth;
            var previous = utc.AddMonths(-1);
            return DueIn(previous.Year, previous.Month);
        }

        private DateTimeOffset DueIn(int year, int month) => Utc(new DateOnly(year, month, Math.Min(Day, DateTime.DaysInMonth(year, month))), At);
    }
}