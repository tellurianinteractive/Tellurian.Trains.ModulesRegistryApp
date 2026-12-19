using System.Security.Claims;

namespace ModulesRegistry.Services.Implementations;

/// <summary>
/// The change log (<see cref="ChangeLog"/>) with the person who made each change, for global administrators only. Filtered, sorted and
/// paged in the database, since the log is kept for years. Days and times are Central European.
/// </summary>
public sealed class ChangeLogService(IDbContextFactory<ModulesDbContext> factory)
{
    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central Europe Standard Time");

    /// <summary>One page of the changes that match <paramref name="filter"/>, and how many match; nothing for others than global administrators.</summary>
    public async Task<ChangeLogPage> GetPageAsync(ClaimsPrincipal? principal, ChangeLogFilter filter, bool oldestFirst, int skip, int take, CancellationToken cancellationToken = default)
    {
        if (!principal.IsGlobalAdministrator()) return ChangeLogPage.Empty;
        await using var dbContext = await Factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
        // Without a foreign key, the user may be deleted since the change. A user saved when nobody was signed in, as when signing in or
        // resetting the password, is that user's own account.
        var changes =
            from change in dbContext.ChangeLogs.AsNoTracking()
            join person in dbContext.People on change.UserId ?? (change.EntityType == nameof(User) ? change.EntityId : null) equals person.UserId into persons
            from person in persons.DefaultIfEmpty()
            select new { Change = change, Person = person };

        if (filter.From is { } from)
        {
            var start = StartOf(from);
            changes = changes.Where(c => c.Change.ChangedAt >= start);
        }
        if (filter.To is { } to)
        {
            var end = StartOf(to);
            changes = changes.Where(c => c.Change.ChangedAt < end);
        }
        if (filter.Table.HasValue)
        {
            var table = filter.Table.Trim();
            changes = changes.Where(c => c.Change.EntityType.Contains(table));
        }
        var personName = filter.PersonName.OrEmpty.Trim();
        var isExcluded = personName.StartsWith('!');
        var words = personName.TrimStart('!').Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 0)
        {
            // Each word is the start of one of the person's names, so "anna sv" finds Anna Svensson.
            IQueryable<Person> people = dbContext.People;
            foreach (var word in words)
            {
                people = people.Where(p => p.FirstName.StartsWith(word) || p.MiddleName.StartsWith(word) || p.LastName.StartsWith(word) || p.NickName.StartsWith(word));
            }
            // Changes without a person are kept when a person is excluded.
            changes = isExcluded ?
                changes.Where(c => !people.Any(p => p.Id == c.Person.Id)) :
                changes.Where(c => people.Any(p => p.Id == c.Person.Id));
        }

        var total = await changes.CountAsync(cancellationToken).ConfigureAwait(false);
        // Changes saved together have the same time; the id keeps their order.
        var sorted = oldestFirst ?
            changes.OrderBy(c => c.Change.ChangedAt).ThenBy(c => c.Change.Id) :
            changes.OrderByDescending(c => c.Change.ChangedAt).ThenByDescending(c => c.Change.Id);
        var rows = await sorted.Skip(skip).Take(take)
            .Select(c => new
            {
                c.Change,
                Person = c.Person == null ? null : new Person { FirstName = c.Person.FirstName, NickName = c.Person.NickName, MiddleName = c.Person.MiddleName, LastName = c.Person.LastName }
            })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return new([.. rows.Select(r => new ChangeLogItem(
            TimeZoneInfo.ConvertTime(r.Change.ChangedAt, TimeZone), r.Person?.Name(), r.Change.UserId, r.Change.EntityType, r.Change.EntityId,
            r.Change.Operation, r.Change.ChangedProperties.OrEmpty.Replace(",", ", ")))], total);
    }

    private static DateTimeOffset StartOf(DateOnly day)
    {
        var midnight = day.ToDateTime(TimeOnly.MinValue);
        return new(midnight, TimeZone.GetUtcOffset(midnight));
    }
}

/// <param name="PersonName">Starts of the person's names, separated by spaces; with <c>!</c> first, everyone but that person.</param>
/// <param name="Table">A part of the table's name.</param>
/// <param name="From">The first day, or null for no limit.</param>
/// <param name="To">The day after the last one (exclusive), or null for no limit.</param>
public sealed record ChangeLogFilter(string? PersonName = null, string? Table = null, DateOnly? From = null, DateOnly? To = null);

public sealed record ChangeLogPage(IReadOnlyList<ChangeLogItem> Items, int TotalCount)
{
    public static ChangeLogPage Empty { get; } = new([], 0);
}

/// <param name="PersonName">Null when the user is deleted, or when nobody was signed in, unless the change is of a user: then that user's name.</param>
/// <param name="UserId">Null when nobody was signed in, for example in a scheduled task or when signing in.</param>
public sealed record ChangeLogItem(DateTimeOffset ChangedAt, string? PersonName, int? UserId, string Table, int ObjectId, ChangeOperation Operation, string ChangedFields);
