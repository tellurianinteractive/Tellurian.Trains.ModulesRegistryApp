using Microsoft.EntityFrameworkCore;

namespace ModulesRegistry.Data;

/// <summary>
/// A roommate in a room one participant books for several (<see cref="MeetingPurchaseableItemExtensions.get_PersonsPerRoom"/>): the
/// booker orders the room item and names other participants of the meeting as roommates, also later, when they have registered. One
/// row per booking (booker and room item) and roommate, whatever the nights; at most the room's persons less one.
/// </summary>
public sealed class MeetingParticipantRoommate
{
    public int Id { get; set; }
    /// <summary>The participant who books the room.</summary>
    public int MeetingParticipantId { get; set; }
    /// <summary>The room item the booker has ordered.</summary>
    public int MeetingPurchaseableItemId { get; set; }
    /// <summary>Another participant of the same meeting, sharing the room.</summary>
    public int RoommateParticipantId { get; set; }

    public MeetingParticipant MeetingParticipant { get; set; } = null!;
    public MeetingPurchaseableItem MeetingPurchaseableItem { get; set; } = null!;
    public MeetingParticipant RoommateParticipant { get; set; } = null!;
}

public static class MeetingParticipantRoommateExtensions
{
    extension(ModelBuilder builder)
    {
        internal void MapMeetingParticipantRoommate() =>
            builder.Entity<MeetingParticipantRoommate>(entity =>
            {
                entity.ToTable("MeetingParticipantRoommate");
                entity.HasKey(r => r.Id).HasName("PK_MeetingParticipantRoommate");

                entity.HasIndex(r => new { r.MeetingParticipantId, r.MeetingPurchaseableItemId, r.RoommateParticipantId }, "IX_MeetingParticipantRoommate_Booking_Roommate").IsUnique();
                entity.HasIndex(r => r.MeetingPurchaseableItemId, "IX_MeetingParticipantRoommate_MeetingPurchaseableItemId");
                entity.HasIndex(r => r.RoommateParticipantId, "IX_MeetingParticipantRoommate_RoommateParticipantId");

                // The trigger DeleteMeetingParticipant deletes the rows of a participant, as booker or roommate.
                entity.HasOne(r => r.MeetingParticipant)
                    .WithMany()
                    .HasForeignKey(r => r.MeetingParticipantId)
                    .HasConstraintName("FK_MeetingParticipantRoommate_MeetingParticipant")
                    .OnDelete(DeleteBehavior.ClientCascade);

                entity.HasOne(r => r.RoommateParticipant)
                    .WithMany()
                    .HasForeignKey(r => r.RoommateParticipantId)
                    .HasConstraintName("FK_MeetingParticipantRoommate_RoommateParticipant")
                    .OnDelete(DeleteBehavior.ClientCascade);

                // An ordered item isn't deleted (MeetingService); the trigger DeleteLayout deletes the rows of a layout's items.
                entity.HasOne(r => r.MeetingPurchaseableItem)
                    .WithMany()
                    .HasForeignKey(r => r.MeetingPurchaseableItemId)
                    .HasConstraintName("FK_MeetingParticipantRoommate_MeetingPurchaseableItem")
                    .OnDelete(DeleteBehavior.NoAction);
            });
    }
}