using ModulesRegistry.Data;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Extensions;

public static class MeetingPurchaseableItemDisplayExtensions
{
    extension(Meeting meeting)
    {
        /// <summary>
        /// The names of the meeting's days the item is available, in the current language (<c>Friday, Saturday</c>), or
        /// <paramref name="wholeMeetingText"/> when it is for the whole meeting.
        /// </summary>
        public string AvailableDaysText(MeetingPurchaseableItem item, string wholeMeetingText) =>
            item.AvailableDays.Count == 0 ? wholeMeetingText :
            string.Join(", ", item.AvailableDays.Where(day => day <= meeting.DaysCount()).Select(day => meeting.Day(day).AsLocalized()));
    }
}