namespace ModulesRegistry.Forms.Groups;

/// <summary>
/// The user's own choices in their groups, on the user's settings page: one form for all memberships. <see cref="Ids"/> are the
/// memberships shown, and the two other lists the memberships whose checkbox is checked (an unchecked checkbox isn't posted).
/// </summary>
public class GroupMembershipsFormData
{
    public List<int> Ids { get; set; } = [];
    public List<int> MemberMayBorrowMyModulesIds { get; set; } = [];
    public List<int> IsModulesExcludedIds { get; set; } = [];
}