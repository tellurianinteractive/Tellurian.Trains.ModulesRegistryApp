using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using System.Data;

namespace ModulesRegistry.Services.Implementations;

public sealed class LayoutService(IDbContextFactory<ModulesDbContext> factory, ITimeProvider timeProvider, ILogger<LayoutService> logger)
{
    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;
    private readonly ITimeProvider TimeProvider = timeProvider;
    private readonly ILogger<LayoutService> Logger = logger;

    public async Task<Layout?> GetLayoutAsync(ClaimsPrincipal? principal, int layoutId)
    {
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            return await dbContext.Layouts.Where(l => l.Id == layoutId)
                .Include(l => l.Meeting).ThenInclude(m => m.OrganiserGroup).ThenInclude(og => og.GroupMembers.Where(gm => gm.IsGroupAdministrator || gm.IsDataAdministrator))
                .Include(l => l.PrimaryModuleStandard).ThenInclude(pms => pms.Scale)
                .FirstOrDefaultAsync();
        }
        return null;
    }

    public async Task<int> ModulesRegisteredCountAsync(ClaimsPrincipal? principal, int meetingId)
    {
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            return await dbContext.LayoutModules.AsNoTracking()
                .Where(ls => ls.LayoutParticipant.Layout.MeetingId == meetingId)
                .CountAsync();
        }
        return -1;
    }

    public async Task<IEnumerable<LayoutStation>> GetStationsAsync(ClaimsPrincipal? principal, int layoutId)
    {
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            return await dbContext.LayoutStations.AsNoTracking()
                .Include(ls => ls.LayoutParticipant).ThenInclude(lp => lp.MeetingParticipant).ThenInclude(mp => mp.Meeting)
                .Include(ls => ls.Station).ThenInclude(s => s.StationTracks)
                .Include(ls => ls.OtherCountry)
                .Include(ls => ls.Station).ThenInclude(s => s.Region).ThenInclude(s => s.Country)
                .Where(ls => ls.LayoutParticipant.LayoutId == layoutId)
                .ToListAsync();
        }
        return [];
    }

    public async Task<LayoutStation?> GetLayoutStationAsync(ClaimsPrincipal? principal, int? stationId)
    {
        if (principal.IsAuthenticated() && stationId.HasValue)
        {
            using var dbContext = Factory.CreateDbContext();
            return await dbContext.LayoutStations.AsNoTracking().FirstOrDefaultAsync(ls => ls.StationId == stationId);
        }
        return null;
    }

    public async Task<IEnumerable<LayoutStation>> GetParticipantsLayoutStations(ClaimsPrincipal? principal, int layoutId, int personId)
    {
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            return await dbContext.LayoutStations
                .Include(ls => ls.Station).ThenInclude(s => s.PrimaryModule)
                .Where(ls => ls.LayoutParticipant.LayoutId == layoutId && ls.LayoutParticipant.PersonId == personId)
                .ToReadOnlyListAsync();
        }
        return [];
    }

    public async Task<LayoutStation?> GetLayoutStationAsync(ClaimsPrincipal? principal, int id)
    {
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            return await dbContext.LayoutStations
                .Include(ls => ls.Station)
                .Include(ls => ls.LayoutParticipant).ThenInclude(lp => lp.Layout).ThenInclude(l => l.Meeting)
                .FirstOrDefaultAsync(s => s.Id == id);
        }
        return null;
    }

    /// <summary>May change the station's settings in the layout: its participant while the layout is open, or a layout organiser (as <see cref="UpdateAsync"/>).</summary>
    public async Task<bool> MayEditLayoutStationAsync(ClaimsPrincipal? principal, int layoutStationId)
    {
        using var dbContext = Factory.CreateDbContext();
        var participant = await dbContext.LayoutStations.AsNoTracking()
            .Where(ls => ls.Id == layoutStationId)
            .Select(ls => new { ls.LayoutParticipant.MeetingParticipantId, ls.LayoutParticipant.LayoutId })
            .SingleOrDefaultAsync();
        return participant is not null && await dbContext.MayManageParticipantAsync(principal, participant.MeetingParticipantId, TimeProvider.LocalTime, participant.LayoutId);
    }

    public async Task<(int Count, string Message, LayoutStation? Entity)> UpdateAsync(ClaimsPrincipal? principal, LayoutStation entity)
    {
        if (principal.IsAuthenticated())
        {
            entity.CorrectInput(); // Corrected, not validated (EntityCorrectionExtensions, Migration step 3.5).
            using var dbContext = Factory.CreateDbContext();
            var existing = await dbContext.LayoutStations.Include(ls => ls.LayoutParticipant).SingleOrDefaultAsync(l => l.Id == entity.Id);
            if (existing is null) return (-1).SaveResult(entity);
            // The participant while the layout is open, or a layout organiser at any time; the station stays with its participant.
            if (existing.LayoutParticipantId != entity.LayoutParticipantId || existing.StationId != entity.StationId ||
                !await dbContext.MayManageParticipantAsync(principal, existing.LayoutParticipant.MeetingParticipantId, TimeProvider.LocalTime, existing.LayoutParticipant.LayoutId))
                return (0, Resources.Strings.NotAuthorized, entity);

            dbContext.Entry(existing).CurrentValues.SetValues(entity);
            if (dbContext.Entry(existing).State == EntityState.Unchanged) return (-1).SaveResult(existing);
            var result = await dbContext.SaveChangesAsync();
            return result.SaveResult(entity);
        }
        return (0, Resources.Strings.NotAuthorized, entity);
    }
    public async Task<(int Count, string Message, Layout? Entity)> SaveAsync(ClaimsPrincipal? principal, Layout entity)
    {
        entity.CorrectInput(); // Corrected, not validated (EntityCorrectionExtensions, Migration step 3.5).
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            if (!entity.ModuleRegistrationClosingDate.HasValue) entity.ModuleRegistrationClosingDate = entity.RegistrationClosingDate;
            var existing = await dbContext.Layouts.SingleOrDefaultAsync(l => l.Id == entity.Id);
            // A new layout, or another organising group, by the meeting's organisers; the layout's own organisers may change the rest.
            var mayEdit = existing is null || existing.OrganisingGroupId != entity.OrganisingGroupId ?
                await dbContext.IsMeetingOrganiserAsync(principal, entity.MeetingId) :
                existing.MeetingId == entity.MeetingId && await dbContext.IsLayoutOrganiserAsync(principal, existing.Id);
            if (!mayEdit || (existing is not null && existing.MeetingId != entity.MeetingId)) return (0, Resources.Strings.NotAuthorized, entity);
            if (!entity.ThemeId.IsTheme)
            {
                // Without a theme, the primary standard's (Europe when the standard has none).
                var standardThemeId = await dbContext.ModuleStandards.Where(ms => ms.Id == entity.PrimaryModuleStandardId).Select(ms => ms.MainThemeId).SingleOrDefaultAsync();
                entity.ThemeId = standardThemeId.IsTheme ? standardThemeId : (int)Theme.Europe;
            }
            if (existing is null)
            {
                dbContext.Layouts.Add(entity);
                var result = await dbContext.SaveChangesAsync();
                return result.SaveResult(entity);
            }
            else
            {
                dbContext.Entry(existing).CurrentValues.SetValues(entity);
                if (dbContext.Entry(existing).State == EntityState.Unchanged) return (-1).SaveResult(existing);
                var result = await dbContext.SaveChangesAsync();
                return result.SaveResult(entity);
            }

        }
        return (0, Resources.Strings.NotAuthorized, entity);
    }

    public Task<IEnumerable<AvailableModule>> GetsAvailableModules(ClaimsPrincipal? principal, int layoutId, int personId) =>
        GetAvaliableModules2("GetAvailableModules", principal, layoutId, personId);

    public Task<IEnumerable<AvailableModule>> GetBorrowableModules(ClaimsPrincipal? principal, int layoutId, int personId) =>
        GetAvaliableModules2("GetBorrowableModules", principal, layoutId, personId);

    private async Task<IEnumerable<AvailableModule>> GetAvaliableModules2(string storedProcedureName, ClaimsPrincipal? principal, int layoutId, int personId)
    {
        var result = new List<AvailableModule>(200);
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            using var connection = dbContext.Database.GetDbConnection() as SqlConnection;
            if (connection is not null)
            {
                var command = new SqlCommand(storedProcedureName, connection)
                {
                    CommandType = CommandType.StoredProcedure,
                    CommandTimeout = 120
                };
                command.Parameters.AddWithValue("@LayoutId", layoutId);
                command.Parameters.AddWithValue("@PersonId", personId);
                connection.Open();
                await using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        result.Add(reader.MapAvailableModule());
                    }
                }
                return await dbContext.WithRegistrationsInMeetingAsync(result, layoutId, personId);
            }
        }
        return result;
    }


    // THIS IS NOT READY YET
#pragma warning disable IDE0051 // Remove unused private members
    private async Task<IEnumerable<RegisteredModule>> GetRegisteredModulesAsync(ClaimsPrincipal? principal, int layoutId, int personId)
#pragma warning restore IDE0051 // Remove unused private members
    {
        const string storedProcedureName = "RegisteredModules";
        var result = new List<RegisteredModule>(200);
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            using var connection = dbContext.Database.GetDbConnection() as SqlConnection;
            if (connection is not null)
            {
                var command = new SqlCommand(storedProcedureName, connection)
                {
                    CommandType = CommandType.StoredProcedure,
                    CommandTimeout = 120
                };
                command.Parameters.AddWithValue("@LayoutId", layoutId);
                command.Parameters.AddWithValue("@PersonId", personId);
                connection.Open();
                var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(reader.MapRegisteredModule());
                }
            }
        }
        return result;
    }

    public async Task<IEnumerable<LayoutModule>> GetLayoutModulesAsync(ClaimsPrincipal? principal, int layoutId, int personId)
    {
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            return await dbContext.LayoutModules
                .Include(ls => ls.LayoutStation).ThenInclude(ls => ls.Station)
                .Include(m => m.Module).ThenInclude(m => m.ModuleOwnerships).ThenInclude(mo => mo.Person)
                .Include(m => m.Module).ThenInclude(m => m.ModuleOwnerships).ThenInclude(mo => mo.Group)
                .Include(lp => lp.LayoutParticipant).ThenInclude(mp => mp.MeetingParticipant).ThenInclude(mp => mp.Person)
                .Where(lm => lm.LayoutParticipant.LayoutId == layoutId && lm.LayoutParticipant.PersonId == personId && lm.LayoutParticipant.LayoutModules.Any(lm => lm.Module.ModuleOwnerships.Any(mo => mo.PersonId == personId || mo.GroupId > 0)))
                .ToListAsync();
        }
        return [];
    }


    /// <summary>
    /// Adds <see cref="LayoutModule">modules</see> and <see cref="LayoutService">stations</see> in a <see cref="ModulePackage"/> to a <see cref="Layout"/>.
    /// Each added module gets the meeting's start date as <see cref="Module.LastMeetingRegistrationDate"/> when it is later than the stored one.
    /// Only modules with the layout's theme as their primary or secondary theme are added (<see cref="ModuleThemeExtensions.HasTheme"/>),
    /// as the lists of available modules offer them, and only modules not already registered to a layout of the meeting
    /// (<see cref="AvaliableModuleExtensions.WithRegistrationsInMeetingAsync"/>).
    /// </summary>
    /// <param name="principal"></param>
    /// <param name="participantId"></param>
    /// <param name="layoutId"></param>
    /// <param name="package"></param>
    /// <returns></returns>
    public async Task<(int Count, string Message)> AddPackageModulesAsync(ClaimsPrincipal? principal, int layoutParticipantId, ModulePackage package)
    {
        if (principal.IsAuthenticated())
        {
            var result = package.Modules.Count();
            using var dbContext = Factory.CreateDbContext();
            var participant = await dbContext.LayoutParticipants
                .Include(lp => lp.MeetingParticipant).ThenInclude(mp => mp.Meeting)
                .SingleOrDefaultAsync(lp => lp.Id == layoutParticipantId);
            if (participant is null) return (-1, Resources.Strings.NotFound);
            // The participant while the layout is open, or a layout organiser at any time; for anyone, the participant must be at
            // the meeting while modules are needed (MayRegisterModules).
            if (!participant.MeetingParticipant.MayRegisterModules() ||
                !await dbContext.MayManageParticipantAsync(principal, participant.MeetingParticipantId, TimeProvider.LocalTime, participant.LayoutId))
                return (0, Resources.Strings.NotAuthorized);
            var layoutThemeId = await dbContext.Layouts.Where(l => l.Id == participant.LayoutId).Select(l => l.ThemeId).SingleAsync();
            foreach (var module in package.Modules)
            {
                var storedModule = await dbContext.Modules.FindAsync(module.ModuleId);
                if (storedModule is null || !storedModule.HasTheme(layoutThemeId))
                {
                    result--;
                    continue;
                }
                // A module is at one layout of a meeting, registered once: also a jointly owned module that another owner has registered.
                var isRegistered = await dbContext.LayoutModules
                    .AnyAsync(lm => lm.ModuleId == module.ModuleId && (lm.LayoutParticipantId == layoutParticipantId ||
                        lm.LayoutParticipant.Layout.MeetingId == participant.MeetingParticipant.MeetingId && lm.LayoutParticipant.MeetingParticipant.CancellationTime == null));
                if (!isRegistered)
                {
                    var layoutModule = new LayoutModule { ModuleId = module.ModuleId, LayoutParticipantId = participant.Id, RegisteredTime = TimeProvider.Now };
                    if (module.StationId.HasValue)
                    {
                        var moduleStation = await dbContext.Stations.AsNoTracking().SingleOrDefaultAsync(s => s.Id == module.StationId);
                        if (moduleStation is not null)
                        {
                            var existingLayoutStation = await dbContext.LayoutStations.SingleOrDefaultAsync(ls => ls.StationId == moduleStation.Id && ls.LayoutParticipant.Id == layoutParticipantId);
                            if (existingLayoutStation is null)
                            {
                                var layoutStation = new LayoutStation { StationId = module.StationId.Value, LayoutParticipantId = layoutParticipantId };
                                dbContext.LayoutStations.Add(layoutStation);
                                layoutModule.LayoutStation = layoutStation;
                            }
                        }
                    }
                    storedModule.UpdateLastMeetingRegistrationDate(participant.MeetingParticipant.Meeting.StartDate);
                    participant.LastModifiedDateTime = TimeProvider.Now;
                    dbContext.LayoutModules.Add(layoutModule);
                    await dbContext.SaveChangesAsync();
                }
                else
                {
                    result--;
                }
            }
            return result == 0 ? (-1, Resources.Strings.NoModification) : (1, Resources.Strings.Saved);
        }
        return (0, Resources.Strings.NotAuthorized);
    }


    public async Task<(int Count, string Message)> RemoveModuleWithStationAsync(ClaimsPrincipal? principal, int layoutModuleId)
    {
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            var existing = await dbContext.LayoutModules
                .Include(lm => lm.LayoutStation).ThenInclude(ls => ls.LayoutModules)
                .Include(lm => lm.LayoutParticipant)
                .SingleOrDefaultAsync(lm => lm.Id == layoutModuleId);

            if (existing is null) return (-1, Resources.Strings.NoModification);
            // The participant while the layout is open for registration, or a layout organiser at any time.
            if (!await dbContext.MayManageParticipantAsync(principal, existing.LayoutParticipant.MeetingParticipantId, TimeProvider.LocalTime, existing.LayoutParticipant.LayoutId))
                return principal.NotAuthorized<LayoutModule>();

            //var stationIsReferredFromOtherLayoutModule = existing.LayoutStation is not null && existing.LayoutStation.LayoutModules.Any(lm => lm.Id != existing.Id);

            //if (!stationIsReferredFromOtherLayoutModule && existing.LayoutStation is not null)
            //{
            //    dbContext.LayoutStations.Remove(existing.LayoutStation);
            //    var stationRemoved = await dbContext.SaveChangesAsync();
            //}
            existing.LayoutParticipant.LastModifiedDateTime = TimeProvider.Now;
            dbContext.LayoutModules.Remove(existing); // If there is a layout station associated with this module, all modules referring that layout station are removed. See database table LayoutModule trigger.
            var result = await dbContext.SaveChangesAsync();
            return result.DeleteResult();
        }
        return principal.NotAuthorized<LayoutModule>();
    }

}