namespace ModulesRegistry.Forms.Groups;

/// <summary>
/// The user's own choices in their groups, on the user's settings page: one form for all memberships. <see cref="Ids"/> are the
/// memberships shown, and the two other lists the memberships whose checkbox is checked (an unchecked checkbox isn't posted). The form
/// binder sets a list without posted values to null, so a null list becomes an empty one. Modules that aren't accessible in the group
/// are <see cref="GroupMember.IsModulesExcluded"/> in the database.
/// </summary>
public class GroupMembershipsFormData
{
    public List<int> Ids { get; set => field = value ?? []; } = [];
    public List<int> MemberMayBorrowMyModulesIds { get; set => field = value ?? []; } = [];
    public List<int> AreModulesAccessibleIds { get; set => field = value ?? []; } = [];
}