using ModulesRegistry.Resources;

namespace ModulesRegistry.Data.Extensions;

public static class EnumExtensions
{

    public static IEnumerable<ListboxItem> ModuleFunctionalStateListboxItems() =>
        Enum.GetValues<ModuleFunctionalState>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static IEnumerable<ListboxItem> ModuleLandscapeStateListboxItems() =>
       Enum.GetValues<ModuleLandscapeState>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static IEnumerable<ListboxItem> OverheadLineFeatureListboxItems() =>
       Enum.GetValues<OverheadLineFeature>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static IEnumerable<ListboxItem> SignalFeatureListboxItems() =>
       Enum.GetValues<SignalFeature>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static IEnumerable<ListboxItem> StationEntryDirectionsListboxItems() =>
        Enum.GetValues<ModuleExitDirection>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static IEnumerable<ListboxItem> MeetingStatusListboxItems() =>
        Enum.GetValues<MeetingStatus>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));
    public static string MeetingStatus(this int id) => MeetingStatusListboxItems().Single(i => i.Id == id).Description;

    public static IEnumerable<ListboxItem> ObjectVisibilityListboxItems() =>
        Enum.GetValues<ObjectVisibility>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static IEnumerable<ListboxItem> StationTrackDirectionListboxItems() =>
        Enum.GetValues<StationTrackDirection>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));
    public static IEnumerable<string> StationTrackDirections() =>
        Enum.GetValues<StationTrackDirection>().Select(value => AppTexts.Find(value.ToString()) ?? value.ToString());

    public static IEnumerable<ListboxItem> LandscapeSeasonListboxItems() =>
        Enum.GetValues<LandscapeSeason>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static IEnumerable<ListboxItem> MeetingTypeListboxItems() =>
        Enum.GetValues<MeetingType>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static IEnumerable<ListboxItem> MeetingPurchaseableItemCategoryListboxItems() =>
        Enum.GetValues<MeetingPurchaseableItemCategory>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));
    public static string MeetingPurchaseableItemCategory(this int id) =>
        Enum.IsDefined((MeetingPurchaseableItemCategory)id) ? AppTexts.Find(((MeetingPurchaseableItemCategory)id).ToString()) ?? ((MeetingPurchaseableItemCategory)id).ToString() : string.Empty;

    public static IEnumerable<ListboxItem> ThemesListboxItems() =>
        Enum.GetValues<Theme>().Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static IEnumerable<ListboxItem> EnginePowerUnitListboxItems() =>
        Enum.GetValues<EnginePowerUnit>().OrderBy(x => (int)x).Select(value => new ListboxItem((int)value, AppTexts.Find(value.ToString()) ?? value.ToString()));

    public static string ToEnumLocalized<T>(this int value) where T : struct
    {
        var resourceKey = Enum.GetName(typeof(T), value);
        return resourceKey.HasValue ? AppTexts.Find(resourceKey) ?? resourceKey : resourceKey ?? string.Empty;
    }

}
