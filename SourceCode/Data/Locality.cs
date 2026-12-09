using Microsoft.EntityFrameworkCore;
using ModulesRegistry.Data.Extensions;

namespace ModulesRegistry.Data;

/// <summary>
/// A place where modules are stored or where meetings are held, or both; one that is neither is a club room (<see cref="LocalityExtensions"/>,
/// <c>IsClubRoom</c>). A venue is seen by all; a storage place used by a group
/// is seen only by the group's members and the administrators.
/// </summary>
public class Locality
{
    public int Id { get; set; }
    public int CountryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsModuleStorage { get; set; }
    public bool IsMeetingVenue { get; set; }
    public string? StreetAddress { get; set; }
    public string? PostalCode { get; set; }
    /// <summary>The place name of the postal address (<c>Fagerås</c>).</summary>
    public string PostalName { get; set; } = string.Empty;
    /// <summary>A better known city nearby, when the postal name doesn't tell where the locality is (<c>Kil</c> for Fagerås).</summary>
    public string? NearCityName { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    /// <summary>
    /// Free text, in one language, or in several with a language tag before each language's text (<c>[en] By the station [sv] Vid stationen</c>).
    /// </summary>
    public string? Description { get; set; }
    public int? UsedByGroupId { get; set; }
    /// <summary>The locality drawing of a meeting venue, a locality drawing file from Module Draw.</summary>
    public int? DrawingId { get; set; }

    public Country Country { get; set; } = null!;
    public Group? UsedByGroup { get; set; }
    public Document? Drawing { get; set; }
}

public static class LocalityExtensions
{
    extension(Locality locality)
    {
        /// <summary>Neither a module storage nor a meeting venue: a group's club room.</summary>
        public bool IsClubRoom => !locality.IsModuleStorage && !locality.IsMeetingVenue;

        /// <summary>The address on one line: street, postal code and postal name, as given (<c>Storgatan 1, 331 30 Värnamo</c>).</summary>
        public string FullAddress =>
            string.Join(", ", new[] { locality.StreetAddress, $"{locality.PostalCode} {locality.PostalName}".Trim() }.Where(p => !string.IsNullOrWhiteSpace(p)));

        /// <summary>The postal name, with the city it is near when given, in the current language (<c>Fagerås near Kil</c>).</summary>
        public string Place => $"{locality.PostalName} {locality.NearCity}".Trim();

        /// <summary><see cref="FullAddress"/>, with the city it is near when given, in the current language (<c>Byvägen 1, 665 91 Fagerås, near Kil</c>).</summary>
        public string FullAddressWithNearCity =>
            string.Join(", ", new[] { locality.FullAddress, locality.NearCity }.Where(p => p.Length > 0));

        // "near Kil" in the current language; empty without a city nearby.
        private string NearCity =>
            string.IsNullOrWhiteSpace(locality.NearCityName) ? string.Empty : string.Format(Resources.Strings.NearCity, locality.NearCityName);
    }

    extension(ModelBuilder builder)
    {
        internal void MapLocality() =>
            builder.Entity<Locality>(entity =>
            {
                entity.ToTable("Locality");

                entity.Property(l => l.Name).IsRequired().HasMaxLength(100);
                entity.Property(l => l.IsModuleStorage).HasDatabaseDefault("0");
                entity.Property(l => l.IsMeetingVenue).HasDatabaseDefault("0");
                entity.Property(l => l.StreetAddress).HasMaxLength(100);
                entity.Property(l => l.PostalCode).HasMaxLength(10);
                entity.Property(l => l.PostalName).IsRequired().HasMaxLength(50);
                entity.Property(l => l.NearCityName).HasMaxLength(50);
                entity.Property(l => l.Latitude).HasPrecision(9, 6);
                entity.Property(l => l.Longitude).HasPrecision(9, 6);

                entity.HasIndex(l => l.CountryId, "IX_Locality_CountryId");
                entity.HasIndex(l => l.UsedByGroupId, "IX_Locality_UsedByGroupId");

                entity.HasOne(l => l.Country)
                    .WithMany()
                    .HasForeignKey(l => l.CountryId)
                    .HasConstraintName("FK_Locality_Country")
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(l => l.UsedByGroup)
                    .WithMany()
                    .HasForeignKey(l => l.UsedByGroupId)
                    .HasConstraintName("FK_Locality_UsedByGroup")
                    .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(l => l.Drawing)
                    .WithMany()
                    .HasForeignKey(l => l.DrawingId)
                    .HasConstraintName("FK_Locality_Drawing")
                    .OnDelete(DeleteBehavior.NoAction);
            });
    }
}