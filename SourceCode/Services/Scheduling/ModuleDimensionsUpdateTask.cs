using Microsoft.Extensions.Logging;
using ModulesRegistry.Services.Diagnostics;
using ModulesRegistry.Services.Extensions;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Services.Scheduling;

/// <summary>
/// Runs once, with release 2.1.28: every module with its dimensions only in its drawing takes its length from it, as when the drawing
/// is uploaded now (<see cref="ModuleExtensionsForDrawings"/>). In 2.1.27, when every module with a drawing took its dimensions from
/// it, such a module kept its earlier length when the drawing had no main path (issue 247). Other modules are left as they are, since
/// their dimensions may have been edited since.
/// </summary>
/// <remarks>The dimensions before and after are logged for each changed module, since the change log has only the names of the properties.</remarks>
public sealed class ModuleDimensionsUpdateTask(IDbContextFactory<ModulesDbContext> factory, ILogger<ModuleDimensionsUpdateTask> logger) : IScheduledTask
{
    public string Name => "ModuleLengthUpdate";
    public TaskSchedule Schedule { get; } = TaskSchedule.Once;

    public async Task<string> RunAsync(CancellationToken cancellationToken)
    {
        List<int> ids;
        await using (var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false))
        {
            ids = await dbContext.Modules
                .Where(m => m.ModuleDrawingId != null && m.Straight == null && (m.Radius == null || m.Angle == null)) // HasDimensionsInDrawing
                .OrderBy(m => m.Id).Select(m => m.Id).ToListAsync(cancellationToken).ConfigureAwait(false);
        }
        var (updated, withoutLength, failed) = (0, 0, 0);
        foreach (var id in ids)
        {
            try
            {
                // A context per module: a drawing can be large, and one that fails doesn't stop the others.
                await using var dbContext = await factory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
                var module = await dbContext.Modules.Include(m => m.ModuleDrawing).SingleOrDefaultAsync(m => m.Id == id, cancellationToken).ConfigureAwait(false);
                if (module?.ModuleDrawing?.Content is not { } content) continue;
                if (ModuleDrawings.SharedData(content) is not { } shared)
                {
                    failed++;
                    continue;
                }
                var before = Dimensions(module);
                if (shared.Dimensions is { } dimensions && module.TakeDimensions(dimensions))
                {
                    await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                    logger.ModuleDimensionsUpdated(id, before, Dimensions(module));
                    updated++;
                }
                if (module.Length == 0) withoutLength++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.ModuleDimensionsUpdateFailed(ex, id);
                failed++;
            }
        }
        return $"{ids.Count} modules with dimensions only in the drawing: {updated} updated, {withoutLength} without a length, {failed} could not be read";
    }

    private static string Dimensions(Module module) => FormattableString.Invariant(
        $"radius {module.Radius}, angle {module.Angle}, straight {module.Straight}, length {module.Length}, width {module.Width}");
}
