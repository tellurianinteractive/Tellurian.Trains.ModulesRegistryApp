namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// Deletes documents that nothing refers to, on the first of each month: left behind when a module, station, end profile or locality
/// is deleted or gets a new document. A document changed within <see cref="MinimumAge"/> is kept, in case it is being uploaded.
/// </summary>
/// <remarks>
/// Every reference to a document must be checked in <see cref="RunAsync"/> and listed in <see cref="References"/>; a test checks that
/// <see cref="References"/> has every foreign key to <see cref="Document"/> in the model. Documents are deleted through the change
/// tracker, without loading their content, in batches; a batch that fails (a document got a reference meanwhile) is counted.
/// </remarks>
public sealed class UnreferencedDocumentCleanupTask(IDbContextFactory<ModulesDbContext> factory, TimeProvider timeProvider) : IScheduledTask
{
    public static readonly TimeSpan MinimumAge = TimeSpan.FromDays(1);
    private const int BatchSize = 100;

    /// <summary>The references checked: entity and property names.</summary>
    public static readonly IReadOnlyList<string> References =
    [
        "Module.DwgDrawingId", "Module.SkpDrawingId", "Module.PdfDocumentationId", "Module.ModuleDrawingId",
        "Station.PdfInstructionId",
        "ModuleEndProfile.PdfDocumentId", "ModuleEndProfile.DrawingId",
        "Locality.DrawingId",
    ];

    public string Name => "UnreferencedDocumentCleanup";
    public TaskSchedule Schedule { get; } = TaskSchedule.Monthly(1, new TimeOnly(3, 30));

    public async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        var changedBefore = timeProvider.GetUtcNow() - MinimumAge;
        List<int> ids;
        await using (var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false))
        {
            var unreferenced = await dbContext.Documents
                .Where(d =>
                    !dbContext.Modules.Any(m => m.DwgDrawingId == d.Id || m.SkpDrawingId == d.Id || m.PdfDocumentationId == d.Id || m.ModuleDrawingId == d.Id) &&
                    !dbContext.Stations.Any(s => s.PdfInstructionId == d.Id) &&
                    !dbContext.ModuleEndProfiles.Any(e => e.PdfDocumentId == d.Id || e.DrawingId == d.Id) &&
                    !dbContext.Localities.Any(l => l.DrawingId == d.Id))
                .Select(d => new { d.Id, d.LastModifiedTime })
                .ToListAsync(cancellationToken).ConfigureAwait(false);
            // Compared in memory: SQLite can't compare DateTimeOffset.
            ids = [.. unreferenced.Where(d => d.LastModifiedTime is null || d.LastModifiedTime < changedBefore).Select(d => d.Id)];
        }
        var removed = 0;
        var failed = 0;
        foreach (var batch in ids.Chunk(BatchSize))
        {
            await using var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
            dbContext.Documents.RemoveRange(batch.Select(id => new Document { Id = id }));
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                removed += batch.Length;
            }
            catch (DbUpdateException)
            {
                failed += batch.Length;
            }
        }
        var summary = $"{removed} unreferenced documents removed";
        return failed == 0 ? summary : $"{summary}, {failed} could not be removed";
    }
}