using Microsoft.EntityFrameworkCore;

namespace ModulesRegistry.Data;

/// <summary>
/// A user's successful authentication, written by <c>UserActivityRecorder</c>: every sign-in, and the first API and MCP call of each
/// user in each hour (UTC), since those authenticate on every call.
/// </summary>
/// <remarks>
/// The key is composite, so the rows aren't in the change log. The rows are kept until the user is deleted.
/// </remarks>
public sealed class UserLogin
{
    public int UserId { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public UserLoginType Type { get; set; }
}

/// <summary>How a user authenticated; stored as an int.</summary>
public enum UserLoginType
{
    /// <summary>Signed in with e-mail address and password.</summary>
    Interactive = 1,
    /// <summary>Called the public API (<c>/api</c>) with an API key.</summary>
    Api = 2,
    /// <summary>Called the MCP server (<c>/mcp</c>) with an API key.</summary>
    Mcp = 3,
}

public static class UserLoginExtensions
{
    extension(ModelBuilder builder)
    {
        internal void MapUserLogin() =>
            builder.Entity<UserLogin>(entity =>
            {
                entity.ToTable("UserLogin", table =>
                    table.HasCheckConstraint("CK_UserLogin_Type", "[Type] IN (1, 2, 3)"));
                entity.HasKey(l => new { l.UserId, l.Timestamp, l.Type }).HasName("PK_UserLogin");

                entity.HasOne<User>()
                    .WithMany()
                    .HasForeignKey(l => l.UserId)
                    .OnDelete(DeleteBehavior.Cascade)
                    .HasConstraintName("FK_UserLogin_User");
            });
    }
}