using Microsoft.EntityFrameworkCore;

namespace ModulesRegistry.Data;

/// <summary>
/// What an external page says about a meeting's theme, as Markdown without contact details, read every night from the meeting's
/// <see cref="Meeting.ExternalLink"/> (<c>MeetingPageImportTask</c>), so meetings can be found by theme. At most one per meeting.
/// </summary>
/// <remarks>A copy that is renewed every night, so it isn't in the change log.</remarks>
public sealed class MeetingPage
{
    public int MeetingId { get; set; }
    /// <summary>The meeting's link when the page was read.</summary>
    public required string Address { get; set; }
    public required string Text { get; set; }
    /// <summary>When the page was last read; when reading it fails, the earlier text is kept.</summary>
    public DateTimeOffset FetchedAt { get; set; }

    public Meeting Meeting { get; set; } = null!;
}

public static class MeetingPageExtensions
{
    public const int AddressMaxLength = 500;

    extension(ModelBuilder builder)
    {
        internal void MapMeetingPage() =>
            builder.Entity<MeetingPage>(entity =>
            {
                entity.ToTable("MeetingPage");
                entity.HasKey(p => p.MeetingId).HasName("PK_MeetingPage");
                entity.Property(p => p.MeetingId).ValueGeneratedNever();
                entity.Property(p => p.Address).HasMaxLength(AddressMaxLength).IsRequired();
                entity.Property(p => p.Text).IsRequired();
                entity.HasOne(p => p.Meeting)
                    .WithOne()
                    .HasForeignKey<MeetingPage>(p => p.MeetingId)
                    .HasConstraintName("FK_MeetingPage_Meeting")
                    .OnDelete(DeleteBehavior.Cascade);
            });
    }
}