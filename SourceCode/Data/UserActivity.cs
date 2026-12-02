using Microsoft.EntityFrameworkCore;

namespace ModulesRegistry.Data;

/// <summary>
/// How many times a user authenticated in a month, per kind: a history of each user's activity, written by <c>UserActivityRecorder</c>.
/// </summary>
/// <remarks>
/// The key is composite, so the rows aren't in the change log. The rows are deleted with the user.
/// </remarks>
public sealed class UserActivity
{
    public int UserId { get; set; }
    /// <summary>The first day of the month (UTC).</summary>
    public DateOnly Month { get; set; }
    public UserActivityKind Kind { get; set; }
    public int Count { get; set; }
}

public enum UserActivityKind : byte
{
    /// <summary>Signed in with e-mail address and password.</summary>
    SignIn = 1,
    /// <summary>Called the public API (<c>/api</c>) with an API key.</summary>
    Api = 2,
    /// <summary>Called the MCP server (<c>/mcp</c>) with an API key.</summary>
    Mcp = 3,
}

public static class UserActivityExtensions
{
    extension(ModelBuilder builder)
    {
        internal void MapUserActivity() =>
            builder.Entity<UserActivity>(entity =>
            {
                entity.ToTable("UserActivity", table =>
                    table.HasCheckConstraint("CK_UserActivity_Kind", "[Kind] IN (1, 2, 3)"));
                entity.HasKey(a => new { a.UserId, a.Month, a.Kind }).HasName("PK_UserActivity");
                entity.Property(a => a.Kind).HasConversion<byte>();

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_UserActivity_User");
            });
    }
}