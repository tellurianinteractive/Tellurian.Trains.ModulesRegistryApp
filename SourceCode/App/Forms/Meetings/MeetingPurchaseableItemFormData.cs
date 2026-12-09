using Microsoft.Extensions.Validation;
using ModulesRegistry.Data;
using ModulesRegistry.Forms.Validation;
using ModulesRegistry.Resources;
using System.ComponentModel.DataAnnotations;

namespace ModulesRegistry.Forms.Meetings;

/// <summary>
/// The fields of an item a meeting's participants can buy, edited by the meeting's organisers. The meeting's and the item's ids come
/// from the page's address. The display names and the messages are resource keys. The local price is shown only when the meeting's
/// country has a currency other than the euro; the service drops it otherwise. An empty price is a currency
/// not accepted, and at least one price must be given. The days have no display names: their labels are the
/// meeting's days, and with none checked the item is for the whole meeting.
/// </summary>
[ValidatableType]
public class MeetingPurchaseableItemFormData : IValidatableObject
{
    public const int MaxNumberAvailable = 10000;

    [Display(Name = "Category")]
    [Range(1, int.MaxValue, ErrorMessage = "MustBeSelected_Error")]
    public int Category { get; set; }

    // The subtype has one list per category with subtypes, each shown only for its category (shown-by.js); the category's own is saved.
    [Display(Name = "AccommodationType")]
    public int? AccommodationType { get; set; }

    [Display(Name = "MealType")]
    public int? MealType { get; set; }

    // Only for a shared room.
    [Display(Name = "Beds")]
    [Range(MeetingPurchaseableItemExtensions.MinBeds, MeetingPurchaseableItemExtensions.MaxBeds)]
    public int? Beds { get; set; }

    // Only for accommodation, whose days are nights.
    public bool NightBefore { get; set; }

    // Empty is all the meeting's participants.
    [Display(Name = "ForParticipantsIn")]
    public int? LayoutId { get; set; }

    [Display(Name = "DescriptionInAdditionToCategory")]
    [StringLength(MeetingPurchaseableItem.DescriptionMaxLength)]
    [OrdinaryText]
    public string? Description { get; set; }

    [Display(Name = "EnglishDescriptionInAdditionToCategory")]
    [StringLength(MeetingPurchaseableItem.DescriptionMaxLength)]
    [OrdinaryText]
    public string? EnglishDescription { get; set; }

    // Empty is no limit.
    [Display(Name = "NumberAvailable")]
    [Range(1, MaxNumberAvailable)]
    public int? NumberAvailable { get; set; }

    // Empty is no limit.
    [Display(Name = "MaxPerParticipant")]
    [Range(1, MaxNumberAvailable)]
    public int? MaxPerParticipant { get; set; }

    // Empty is euro not accepted. Negative is a discount, only for an item applied automatically with another (MeetingService).
    [Display(Name = "Price")]
    [Range(-100000.0, 100000.0)]
    public decimal? ItemPriceEuro { get; set; }

    // Empty is the local currency not accepted. Wide enough for the currencies with small units, such as the forint.
    [Display(Name = "LocalPrice")]
    [Range(-9999999.0, 9999999.0)] // DECIMAL(9, 2).
    public decimal? ItemPriceLocal { get; set; }

    [Display(Name = "IsMandatory")]
    public bool IsMandatory { get; set; }

    // Empty is no other item required.
    [Display(Name = "RequiredItem")]
    public int? RequiredItemId { get; set; }

    [Display(Name = "IsAppliedAutomatically")]
    public bool IsAppliedAutomatically { get; set; }

    // Empty is no limit.
    [Display(Name = "LastRefundableDate")]
    public DateTime? LastRefundableDate { get; set; }

    public bool Day1 { get; set; }
    public bool Day2 { get; set; }
    public bool Day3 { get; set; }
    public bool Day4 { get; set; }
    public bool Day5 { get; set; }
    public bool Day6 { get; set; }

    // An empty price is a currency not accepted, so one of them must be given; the euro field is always shown, so the message goes there.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ItemPriceEuro is null && ItemPriceLocal is null)
            yield return new ValidationResult(Strings.PriceMustBeGiven, [nameof(ItemPriceEuro)]);
    }
}

public static class MeetingPurchaseableItemFormExtensions
{
    extension(MeetingPurchaseableItem entity)
    {
        /// <summary>Entity → form data (GET: populate the form).</summary>
        public MeetingPurchaseableItemFormData AsFormData() => new()
        {
            Category = entity.Category,
            AccommodationType = entity.IsAccommodation ? entity.Subtype : null,
            MealType = entity.Category == (int)MeetingPurchaseableItemCategory.Meal ? entity.Subtype : null,
            Beds = entity.Beds,
            NightBefore = entity.AvailableNightBefore,
            LayoutId = entity.LayoutId,
            Description = entity.Description,
            EnglishDescription = entity.EnglishDescription,
            NumberAvailable = entity.NumberAvailable,
            MaxPerParticipant = entity.MaxPerParticipant,
            ItemPriceEuro = entity.ItemPriceEuro,
            ItemPriceLocal = entity.ItemPriceLocal,
            IsMandatory = entity.IsMandatory,
            RequiredItemId = entity.RequiredItemId,
            IsAppliedAutomatically = entity.IsAppliedAutomatically,
            LastRefundableDate = entity.LastRefundableDate,
            Day1 = entity.AvailableDay1,
            Day2 = entity.AvailableDay2,
            Day3 = entity.AvailableDay3,
            Day4 = entity.AvailableDay4,
            Day5 = entity.AvailableDay5,
            Day6 = entity.AvailableDay6,
        };
    }

    extension(MeetingPurchaseableItemFormData form)
    {
        /// <summary>
        /// Form data → entity. Edit: <c>form.AsEntity(existing)</c> only touches the fields the form owns; the meeting stays.
        /// Create: <c>form.AsEntity(meetingId: …)</c> starts a new item of the meeting. Call it only with validated form data.
        /// </summary>
        public MeetingPurchaseableItem AsEntity(MeetingPurchaseableItem? existing = null, int meetingId = 0)
        {
            var entity = existing ?? new MeetingPurchaseableItem { MeetingId = meetingId };
            entity.Category = form.Category;
            entity.Subtype = (MeetingPurchaseableItemCategory)form.Category switch
            {
                MeetingPurchaseableItemCategory.Accommodation => form.AccommodationType,
                MeetingPurchaseableItemCategory.Meal => form.MealType,
                _ => null,
            };
            entity.Beds = form.Beds;
            entity.AvailableNightBefore = form.NightBefore;
            entity.LayoutId = form.LayoutId is null or 0 ? null : form.LayoutId;
            entity.Description = form.Description;
            entity.EnglishDescription = form.EnglishDescription;
            entity.NumberAvailable = form.NumberAvailable;
            entity.MaxPerParticipant = form.MaxPerParticipant;
            entity.ItemPriceEuro = form.ItemPriceEuro;
            entity.ItemPriceLocal = form.ItemPriceLocal;
            entity.IsMandatory = form.IsMandatory;
            entity.RequiredItemId = form.RequiredItemId is null or 0 ? null : form.RequiredItemId;
            entity.IsAppliedAutomatically = form.IsAppliedAutomatically;
            entity.LastRefundableDate = form.LastRefundableDate?.Date;
            entity.AvailableDay1 = form.Day1;
            entity.AvailableDay2 = form.Day2;
            entity.AvailableDay3 = form.Day3;
            entity.AvailableDay4 = form.Day4;
            entity.AvailableDay5 = form.Day5;
            entity.AvailableDay6 = form.Day6;
            return entity;
        }
    }
}