using Microsoft.EntityFrameworkCore;
using ModulesRegistry.Data.Extensions;

namespace ModulesRegistry.Data;

#nullable disable
public partial class Country
{
    public Country()
    {
        Groups = new HashSet<Group>();
        People = new HashSet<Person>();
        Regions = new HashSet<Region>();
    }

    public int Id { get; set; }
    public string EnglishName { get; set; }
    public string IsoCode { get; set; }
    public string DomainSuffix { get; set; }
    public string Languages { get; set; }
    public short PhoneNumber { get; set; }
    public bool IsFullySupported { get; set; }
    /// <summary>The ISO 4217 code of the country's currency (<c>SEK</c>), in which meetings in the country may give local prices.</summary>
    public string Currency { get; set; }

    public virtual ICollection<Group> Groups { get; set; }
    public virtual ICollection<Person> People { get; set; }
    public virtual ICollection<Region> Regions { get; set; }
}

#nullable enable

public static class CountryExtensions
{
    public static string FlagSrc(this Country country) =>
        country is null ? string.Empty :
        $"images/flags/{country.DomainSuffix}.png";

    /// <summary>The currency of the country's local prices, when it is not the euro; null when the country has only prices in euro.</summary>
    public static string? LocalCurrency(this Country? country) => LocalCurrencyOf(country?.Currency);

    /// <summary>The currency code, when it is one other than the euro; else null.</summary>
    public static string? LocalCurrencyOf(string? currency) =>
        currency?.Trim().ToUpperInvariant() is { Length: CurrencyLength } code && code != EuroCurrency ? code : null;

    public const string EuroCurrency = "EUR";
    public const int CurrencyLength = 3;
}

internal static class CountryMapper
{
    public static void MapCountry(this ModelBuilder builder) =>
        builder.Entity<Country>(entity =>
        {
            entity.ToTable("Country");

            entity.Property(e => e.DomainSuffix)
                .IsRequired()
                .HasMaxLength(2)
                .IsFixedLength(true);

            entity.Property(e => e.EnglishName)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.IsoCode)
                .HasMaxLength(2)
                .IsFixedLength(true);

            entity.Property(e => e.Languages)
                .HasMaxLength(10);
            entity.Property<string>("TimeZoneName").HasMaxLength(50);
            entity.Property(e => e.IsFullySupported).HasDatabaseDefault("0");
            entity.Property(e => e.Currency)
                .HasMaxLength(CountryExtensions.CurrencyLength)
                .IsFixedLength(true);
        });
}
