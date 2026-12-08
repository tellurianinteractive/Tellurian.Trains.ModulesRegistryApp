using Microsoft.Extensions.Validation;
using ModulesRegistry.Data;
using ModulesRegistry.Forms.Validation;
using System.ComponentModel.DataAnnotations;

namespace ModulesRegistry.Forms.Persons;

/// <summary>
/// What users change about themselves on the user settings page (Migration step 3.6): email addresses, city and, until it is set,
/// the FREMO prefix. The names and the country are shown but changed by an administrator. The first email address is the sign-in
/// address, so it is required. The food restrictions are remembered for the next meeting.
/// </summary>
[ValidatableType]
public class UserSettingsFormData
{
    [Display(Name = "EmailAddresses")]
    [Required]
    [StringLength(50)]
    [EmailAddresses]
    public string EmailAddresses { get; set; } = string.Empty;

    [Display(Name = "CityName")]
    [Required]
    [StringLength(50)]
    [OrdinaryText]
    public string CityName { get; set; } = string.Empty;

    [Display(Name = "FremoPrefix")]
    [StringLength(10)]
    [OrdinaryText]
    public string? FremoOwnerSignature { get; set; }

    /// <summary>
    /// The <see cref="Data.FoodRestrictions"/> as flags. The checkboxes post one value each, so the page reads them with
    /// <see cref="UserSettingsFormExtensions.SetFoodRestrictions"/>: the form model has no binding for them.
    /// </summary>
    public int FoodRestrictions { get; set; }
}

public static class UserSettingsFormExtensions
{
    extension(Person entity)
    {
        /// <summary>Entity → form data (GET: populate the form).</summary>
        public UserSettingsFormData AsUserSettingsFormData() => new()
        {
            EmailAddresses = entity.EmailAddresses.OrEmpty,
            CityName = entity.CityName.OrEmpty,
            FremoOwnerSignature = entity.FremoOwnerSignature,
            FoodRestrictions = entity.FoodRestrictions,
        };
    }

    extension(UserSettingsFormData form)
    {
        /// <summary>
        /// Form data → the stored person: only the settings change. A FREMO prefix once set stays (the page shows it disabled).
        /// Call it only with validated form data.
        /// </summary>
        public Person AsEntity(Person existing)
        {
            existing.EmailAddresses = form.EmailAddresses;
            existing.CityName = form.CityName;
            if (existing.FremoOwnerSignature.IsEmpty) existing.FremoOwnerSignature = form.FremoOwnerSignature;
            existing.FoodRestrictions = form.FoodRestrictions;
            return existing;
        }

        /// <summary>
        /// The food restrictions from the posted values of the checked checkboxes, each the number of one restriction; other values
        /// are ignored.
        /// </summary>
        public void SetFoodRestrictions(IEnumerable<string?> postedValues) =>
            form.FoodRestrictions = postedValues
                .Select(value => int.TryParse(value, out var number) ? number : 0)
                .Where(number => number != 0 && Enum.IsDefined((FoodRestrictions)number))
                .Aggregate(0, (flags, number) => flags | number);
    }
}