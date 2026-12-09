namespace ModulesRegistry.Services.Implementations;

public class GroupLayoutModuleService(IDbContextFactory<ModulesDbContext> factory)
{
    private readonly IDbContextFactory<ModulesDbContext> Factory = factory;

    public async Task<IEnumerable<GroupLayoutModule>> GetGroupMembersLayoutModulesAsync(ClaimsPrincipal? principal, int groupMemberId)
    {
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            return await dbContext.GroupLayoutModules
                .Include(glm => glm.Module)
                .Where(glm => glm.GroupMemberId == groupMemberId)
                .ToReadOnlyListAsync();
        }
        return [];
    }


    /// <summary>
    /// The member's modules that are not in the group's layout through the member. A module owned jointly with another member, that
    /// the other member has added, is in the list with that member's name (<see cref="GroupMemberModule.AddedBy"/>): it can't be added again.
    /// </summary>
    public async Task<IEnumerable<GroupMemberModule>> GetGroupMemberModulesAsync(ClaimsPrincipal? principal, int groupMemberId)
    {
        if (principal.IsAuthenticated())
        {
            using var dbContext = Factory.CreateDbContext();
            // A member whose modules are excluded has none to offer the group.
            var member = await dbContext.GroupMembers.Where(gm => gm.Id == groupMemberId && !gm.IsModulesExcluded).Select(gm => new { gm.PersonId, gm.GroupId }).SingleOrDefaultAsync();
            if (member is not null)
            {
                var modules = await dbContext.Modules
                    .Where(m => m.ModuleOwnerships.Any(mo => mo.PersonId == member.PersonId) && !m.GroupLayoutModules.Any(glm => glm.GroupId == member.GroupId && glm.GroupMemberId == groupMemberId))
                    .ToListAsync();
                var moduleIds = modules.Select(m => m.Id).ToArray();
                var addedBy = await dbContext.GroupLayoutModules
                    .Where(glm => glm.GroupId == member.GroupId && moduleIds.Contains(glm.ModuleId))
                    .Select(glm => new { glm.ModuleId, glm.GroupMember.Person, GroupName = glm.Group.FullName })
                    .ToListAsync();
                return [.. modules.Select(m => new GroupMemberModule(m, addedBy.FirstOrDefault(a => a.ModuleId == m.Id) is { } added ? AddedByName(added.Person, added.GroupName) : null))];
            }
        }
        return [];

        // A module added without a member is the group's own addition.
        static string AddedByName(Person? person, string groupName) => person is null ? groupName : person.Name();
    }

    /// <summary>
    /// Adds one of a member's own modules to the group's layout modules, if the user administers the group's members
    /// (Migration step 3.6; before, any signed-in user could). The member must belong to the group and own the module, and the group
    /// must have a locality (<see cref="Group.LocalityId"/>): a group without one has no layout.
    /// </summary>
    public async Task<int> AddModule(ClaimsPrincipal? principal, int groupId, int moduleId, int? groupMemberId = null)
    {
        using var dbContext = Factory.CreateDbContext();
        if (!await dbContext.MayAdministerGroupMembersAsync(principal, groupId)) return 0;
        if (!await dbContext.Groups.AnyAsync(g => g.Id == groupId && g.LocalityId != null)) return 0;
        if (groupMemberId.HasValue)
        {
            var personId = await dbContext.GroupMembers.Where(gm => gm.Id == groupMemberId && gm.GroupId == groupId && !gm.IsModulesExcluded).Select(gm => (int?)gm.PersonId).SingleOrDefaultAsync();
            if (personId is null || !await dbContext.ModuleOwnerships.AnyAsync(mo => mo.ModuleId == moduleId && mo.PersonId == personId)) return 0;
        }
        if (await dbContext.GroupLayoutModules.AnyAsync(x => x.GroupId == groupId && x.ModuleId == moduleId)) return 0;
        dbContext.GroupLayoutModules.Add(new GroupLayoutModule { GroupId = groupId, GroupMemberId = groupMemberId, ModuleId = moduleId });
        return await dbContext.SaveChangesAsync();
    }

    /// <summary>Removes a module from the group's layout modules, if the user administers the group's members.</summary>
    public async Task<int> RemoveModule(ClaimsPrincipal? principal, int groupId, int moduleId)
    {
        using var dbContext = Factory.CreateDbContext();
        if (!await dbContext.MayAdministerGroupMembersAsync(principal, groupId)) return 0;
        var existing = await dbContext.GroupLayoutModules.SingleOrDefaultAsync(x => x.GroupId == groupId && x.ModuleId == moduleId);
        if (existing is null) return 0;
        dbContext.GroupLayoutModules.Remove(existing);
        return await dbContext.SaveChangesAsync();
    }
}

/// <summary>A member's module for the group's layout; <see cref="AddedBy"/> is who already added it, when someone has.</summary>
public sealed record GroupMemberModule(Module Module, string? AddedBy)
{
    public bool IsAdded => AddedBy is not null;
}