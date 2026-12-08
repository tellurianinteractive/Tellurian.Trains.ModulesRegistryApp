using ModulesRegistry.Data;
using ModulesRegistry.Services.Implementations;

namespace ModulesRegistry.Extensions;

public static class MeetingPurchaseableItemDisplayExtensions
{
    extension(Meeting meeting)
    {
        /// <summary>
        /// The names of the meeting's days the item is available, in the current language (<c>Friday, Saturday</c>), or
        /// <paramref name="wholeMeetingText"/> when it is for the whole meeting. An accommodation item's days are nights, shown as the
        /// days they are between (<c>Friday–Saturday</c>), with the night before the first day when it is available.
        /// </summary>
        public string AvailableDaysText(MeetingPurchaseableItem item, string wholeMeetingText)
        {
            var days = item.AvailableDays.Where(day => day <= meeting.DaysCount()).ToList();
            if (!item.IsAccommodation) return days.Count == 0 ? wholeMeetingText : string.Join(", ", days.Select(day => meeting.Day(day).AsLocalized()));
            var nights = item.AvailableNightBefore ? days.Prepend(0).ToList() : days;
            return nights.Count == 0 ? wholeMeetingText : string.Join(", ", nights.Select(night => $"{meeting.Day(night).AsLocalized()}–{meeting.Day(night + 1).AsLocalized()}"));
        }
    }
}