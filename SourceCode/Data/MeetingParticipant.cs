#nullable disable

using Microsoft.EntityFrameworkCore;
using ModulesRegistry.Data.Extensions;
using System.Security;

namespace ModulesRegistry.Data;

public class MeetingParticipant
{
    public MeetingParticipant()
    {
        LayoutParticipations = new HashSet<LayoutParticipant>();
        PurchasedItems = new HashSet<MeetingParticipantPurchasedItem>();
    }
    public int Id { get; set; }
    public int PersonId { get; set; }
    public int MeetingId { get; set; }
    public bool ParticipateDay1 { get; set; }
    public bool ParticipateDay2 { get; set; }
    public bool ParticipateDay3 { get; set; }
    public bool ParticipateDay4 { get; set; }
    public bool ParticipateDay5 { get; set; }
    public bool ParticipateDay6 { get; set; }
    public TimeOnly? LatestArrivalTime { get; set; }
    public TimeOnly? EarliestDepartureTime { get; set; }

    public DateTimeOffset RegistrationTime { get; set; }
    public DateTimeOffset? CancellationTime { get; set; }
    public DateTimeOffset? ApprovedDateTime { get; set; }
    public DateTimeOffset? LastModifiedDateTime { get; set; }

    public virtual Person Person { get; set; }
    public virtual Meeting Meeting { get; set; }
    public virtual ICollection<LayoutParticipant> LayoutParticipations { get; set; }
    public virtual ICollection<MeetingParticipantPurchasedItem> PurchasedItems { get; set; }
}

public static class MeetingParticipantMapping
{
    public static void MapMeetingParticipant(this ModelBuilder modelBuilder) =>
        modelBuilder.Entity<MeetingParticipant>(entity =>
        {
            entity.ToTable("MeetingParticipant", tb => tb.HasTrigger("DeleteMeetingParticipant"));

            entity.HasOne(d => d.Meeting)
                .WithMany(d => d.Participants)
                .HasForeignKey(d => d.MeetingId)
                .OnDelete(DeleteBehavior.ClientCascade);

            entity.HasOne(d => d.Person)
                .WithMany()
                .HasForeignKey(d => d.PersonId)
                .OnDelete(DeleteBehavior.ClientCascade);

            entity.HasMany(d => d.LayoutParticipations)
                .WithOne(d => d.MeetingParticipant)
                .HasForeignKey(d => d.MeetingParticipantId);
            entity.Property(e => e.ParticipateDay1).HasDatabaseDefault("0");
            entity.Property(e => e.ParticipateDay2).HasDatabaseDefault("0");
            entity.Property(e => e.ParticipateDay3).HasDatabaseDefault("0");
            entity.Property(e => e.ParticipateDay4).HasDatabaseDefault("0");
            entity.Property(e => e.ParticipateDay5).HasDatabaseDefault("0");
            entity.Property(e => e.ParticipateDay6).HasDatabaseDefault("0");
            entity.Property(e => e.EarliestDepartureTime).HasPrecision(0);
            entity.Property(e => e.LatestArrivalTime).HasPrecision(0);
            entity.HasIndex(e => e.MeetingId, "IX_MeetingParticipant_MeetingId");
        });
}

#nullable enable

public static class MeetingParticipantExtensions
{
    public static bool IsCancelled(this MeetingParticipant participant) => participant.CancellationTime.HasValue;
    public static bool IsApproved(this MeetingParticipant participant) =>
        participant.IsCancelled() == false && 
        participant.ApprovedDateTime > participant.LastModifiedDateTimeIncludingLayouts();

    private static DateTimeOffset? LastModifiedDateTimeIncludingLayouts(this MeetingParticipant participant)
    {
        var values = new List<DateTimeOffset>();
        if (participant.LastModifiedDateTime.HasValue) { values.Add(participant.LastModifiedDateTime.Value); }
        values.AddRange(participant.LayoutParticipations.Where(lp => lp.LastModifiedDateTime.HasValue).Select(lp => lp.LastModifiedDateTime!.Value));
        return values.Count != 0 ? values.Max() : null;
    }

    public static bool IsParticipating(this MeetingParticipant participant) => !participant.IsCancelled();
    public static DateTime FirstParticpationDate(this MeetingParticipant participant) =>
        participant.ParticipateDay1 ? participant.Meeting.StartDate :
        participant.ParticipateDay2 ? participant.Meeting.StartDate.AddDays(1) :
        participant.ParticipateDay3 ? participant.Meeting.StartDate.AddDays(2) :
        participant.ParticipateDay4 ? participant.Meeting.StartDate.AddDays(3) :
        participant.ParticipateDay5 ? participant.Meeting.StartDate.AddDays(4) :
        participant.Meeting.StartDate.AddDays(5);

    public static DateTime LastParticpationDate(this MeetingParticipant participant) =>
        participant.ParticipateDay6 ? participant.Meeting.StartDate.AddDays(5) :
        participant.ParticipateDay5 ? participant.Meeting.StartDate.AddDays(4) :
        participant.ParticipateDay4 ? participant.Meeting.StartDate.AddDays(3) :
        participant.ParticipateDay3 ? participant.Meeting.StartDate.AddDays(2) :
        participant.ParticipateDay2 ? participant.Meeting.StartDate.AddDays(1) :
        participant.Meeting.StartDate;

    public static bool MayRegisterModules(this MeetingParticipant? participant) =>
        participant is not null && 
        participant.Meeting is not null && 
        participant.ArrivalDateTime() <=  participant.Meeting.LatestArrivalDateTimeWithModules() &&
        participant.DepartureDateTime() >= participant.Meeting.EarliestDepartureDateTimeWithModules();

    public static DateTime ArrivalDateTime(this MeetingParticipant participant) =>
        participant.LatestArrivalTime.HasValue ? participant.FirstParticpationDate().Add(participant.LatestArrivalTime.Value.ToTimeSpan()) :
        participant.FirstParticpationDate();

    public static DateTime DepartureDateTime(this MeetingParticipant participant) =>
        participant.EarliestDepartureTime.HasValue ? participant.LastParticpationDate().Add(participant.EarliestDepartureTime.Value.ToTimeSpan()) :
        participant.LastParticpationDate();

    public static string NameWithCity(this MeetingParticipant participant) =>
        participant.Person is not null ? participant.Person.NameWithCity() : string.Empty;

    /// <summary>
    /// A new registration with the meeting's default times. No days are checked: the participant chooses them
    /// (the validator requires at least one).
    /// </summary>
    public static MeetingParticipant DefaultParticipant(this Meeting meeting, int personId)
    {
        var participant = new MeetingParticipant
        {
            MeetingId = meeting.Id,
            PersonId = personId,
            LatestArrivalTime = meeting.LatestArrivalTimeWithModules,
            EarliestDepartureTime = meeting.EarliestDepartureTimeWithModules,
        };
        if (meeting.Layouts.Count == 1)
        {
            participant.LayoutParticipations.Add(new LayoutParticipant() { LayoutId = meeting.Layouts.First().Id, PersonId = personId });
        }
        return participant;
    }


}


