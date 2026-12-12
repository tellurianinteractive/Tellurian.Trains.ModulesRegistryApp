using ModulesRegistry.Forms.Groups;

namespace ModulesRegistry.AppTests.Forms;

/// <summary>
/// The user's own group choices on the settings page. The form binder sets a list without posted values (no checked checkbox in a
/// column) to null, which made saving throw.
/// </summary>
[TestClass]
public sealed class GroupMembershipsFormTests
{
    [TestMethod]
    public void ListsWithoutPostedValuesAreEmpty()
    {
        var form = new GroupMembershipsFormData { Ids = null!, MemberMayBorrowMyModulesIds = null!, AreModulesAccessibleIds = null! };
        Assert.IsEmpty(form.Ids);
        Assert.IsEmpty(form.MemberMayBorrowMyModulesIds);
        Assert.IsEmpty(form.AreModulesAccessibleIds);
    }
}