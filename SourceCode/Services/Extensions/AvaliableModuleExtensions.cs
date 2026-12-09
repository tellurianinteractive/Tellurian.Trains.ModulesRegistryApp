using System.Data;

namespace ModulesRegistry.Services.Extensions;
public static class AvaliableModuleExtensions
{
    public static IEnumerable<ModulePackage> AsModulePackages(this IEnumerable<AvailableModule> availableModules)
    {
        if (availableModules is null) return [];
        var packages = new Dictionary<string, List<(AvailableModule Module, int ScaleId, ModulePackageType type)>>(availableModules.Count());
        var scales = availableModules.GroupBy(m => m.ScaleId);
        foreach (var scale in scales)
        {
            foreach (var module in scale.OrderBy(m => m.FullName))
            {
                if (module.PackageLabel.HasValue)
                {
                    var key = module.PackageLabel;
                    if (!packages.ContainsKey(key)) packages.Add(key, new List<(AvailableModule, int, ModulePackageType)>());
                    packages[key].Add((module, scale.Key, ModulePackageType.Package));
                }
                else if (module.ConfigurationLabel.HasValue)
                {
                    var key = module.FullName;
                    if (!packages.ContainsKey(key)) packages.Add(key, new List<(AvailableModule, int, ModulePackageType)>());
                    packages[key].Add((module, scale.Key, ModulePackageType.Variants));

                }
                else
                {
                    if (!packages.ContainsKey(module.FullName))
                    {
                        packages.Add(module.FullName, new List<(AvailableModule, int, ModulePackageType)>() { (module, scale.Key, ModulePackageType.SingleModule) });
                    }
                }
            }
        }
        return packages.Select((p, i) =>
    new ModulePackage(i + 1, PackageType(p.Value), PackageName(p.Value), OwnerName(p.Value), OwnersPersonId(p.Value), p.Value.Select(v => v.Module)) { ScaleId = p.Value.First().ScaleId });

        static ModulePackageType PackageType(IEnumerable<(AvailableModule Module, int Scale, ModulePackageType Type)> items) => items.First().Type;
        static string PackageName(IEnumerable<(AvailableModule Module, int Scale, ModulePackageType Type)> items) =>
           PackageType(items) switch
           {
               ModulePackageType.Package => items.First().Module.PackageLabel ?? "Package?",
               _ => items.First().Module.FullName
           };
        static string OwnerName(IEnumerable<(AvailableModule Module, int Scale, ModulePackageType Type)> items) =>
            items.First().Module.OwnerName();

        static int[] OwnersPersonId(IEnumerable<(AvailableModule Module, int Scale, ModulePackageType Type)> items) =>
            new[] { items.First().Module.OwnerPersonId ?? 0 };

    }

    /// <summary>
    /// Marks the modules already registered to a layout of the layout's meeting with who registered them
    /// (<see cref="AvailableModule.RegisteredBy"/>), for example by the other owner of a jointly owned module: a module is at one
    /// layout at a time. Registrations of cancelled participants don't count. The modules in the person's own registration for the
    /// layout are left out, since they are listed as registered.
    /// </summary>
    public static async Task<IEnumerable<AvailableModule>> WithRegistrationsInMeetingAsync(this ModulesDbContext dbContext, IEnumerable<AvailableModule> modules, int layoutId, int personId)
    {
        var moduleIds = modules.Select(m => m.ModuleId).Distinct().ToArray();
        if (moduleIds.Length == 0) return [];
        var meetingId = await dbContext.Layouts.Where(l => l.Id == layoutId).Select(l => l.MeetingId).SingleOrDefaultAsync();
        var registrations = await dbContext.LayoutModules
            .Where(lm => moduleIds.Contains(lm.ModuleId) && lm.LayoutParticipant.Layout.MeetingId == meetingId && lm.LayoutParticipant.MeetingParticipant.CancellationTime == null)
            .Select(lm => new { lm.ModuleId, lm.LayoutParticipant.LayoutId, lm.LayoutParticipant.PersonId, lm.LayoutParticipant.Person })
            .ToListAsync();
        List<AvailableModule> result = [];
        foreach (var module in modules)
        {
            var registered = registrations.Where(r => r.ModuleId == module.ModuleId).ToArray();
            if (registered.Any(r => r.LayoutId == layoutId && r.PersonId == personId)) continue;
            if (registered.Length > 0) module.RegisteredBy = string.Join(", ", registered.Select(r => r.Person.Name()).Distinct());
            result.Add(module);
        }
        return result;
    }

    internal static string OwnerName(this AvailableModule module) =>
        module.OwnerGroupId > 0 ? module.OwnerGroupName ?? string.Empty :
        module.OwnerPersonId > 0 ? $"{module.OwnerFirstName} {module.OwnerLastName}" ?? string.Empty :
        string.Empty;

    public static AvailableModule MapAvailableModule(this IDataRecord record) =>
        new()
        {
            ModuleId = record.GetInt("ModuleId"),
            FullName = record.GetString("ModuleName"),
            ScaleId = record.GetInt("ScaleId"),
            StandardId = record.GetInt("StandardId"),
            FunctionalState = record.GetInt("FunctionalState"),
            Is2R = record.GetBool("Is2R"),
            Is3R = record.GetBool("Is3R"),
            LandscapeSeason = record.GetInt("LandscapeSeason"),
            PackageLabel = record.GetString("PackageLabel"),
            ConfigurationLabel = record.GetString("ConfigurationLabel"),
            FremoNumber = record.GetInt("FremoNumber"),
            StationId = record.GetInt("StationId"),
            //OwnedShare = record.GetInt("OwnedShare"),
            OwnerPersonId = record.GetInt("OwnerPersonId"),
            OwnerFirstName = record.GetString("OwnerFirstName"),
            OwnerLastName = record.GetString("OwnerLastName"),
            OwnerGroupId = record.GetInt("OwnerGroupId"),
            OwnerGroupName = record.GetString("OwnerGroupName"),
            PersonId = record.GetInt("PersonId"),
            FirstName = record.GetString("FirstName"),
            LastName = record.GetString("LastName"),
            FremoOwnerSignature = record.GetString("FremoOwnerSignature"),
            CityName = record.GetString(columnName: "CityName"),
            CountryId = record.GetInt("CountryId"),
            UserId = record.GetInt("UserId")
        };
}
