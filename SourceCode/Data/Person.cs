#nullable disable

using Microsoft.EntityFrameworkCore;
using ModulesRegistry.Data.Extensions;
using ModulesRegistry.Resources;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace ModulesRegistry.Data;

public partial class Person
{
    public Person()
    {
        GroupMembers = new HashSet<GroupMember>();
        ModuleOwnerships = new HashSet<ModuleOwnership>();
        Vehicles = new HashSet<Vehicle>();
    }

    public int Id { get; set; }
    public string FirstName { get; set; }
    public string MiddleName { get; set; }
    public string LastName { get; set; }
    public string EmailAddresses { get; set; }
    public string CityName { get; set; }
    public int CountryId { get; set; }
    public int? UserId { get; set; }
    public string FremoOwnerSignature { get; set; }
    public string FremoReservedAdresses { get; set; }
    public int? FremoMemberNumber { get; set; }
    /// <summary>What the person is called, shown in quotation marks between first and middle name: Karl "Kalle" Svensson.</summary>
    public string NickName { get; set; }
    /// <summary>The person's <see cref="Data.FoodRestrictions"/> as flags, remembered between meetings.</summary>
    public int FoodRestrictions { get; set; }

    public virtual Country Country { get; set; }
    public virtual User User { get; set; }
    public virtual ICollection<GroupMember> GroupMembers { get; set; }
    public virtual ICollection<ModuleOwnership> ModuleOwnerships { get; set; }
    public virtual ICollection<Vehicle> Vehicles { get; set; }
}

# nullable enable
public static partial class PersonExtensions
{
    extension(ModelBuilder builder)
    {
        internal void MapPerson() =>
            builder.Entity<Person>(entity =>
            {
                entity.ToTable("Person");

                entity.Property(e => e.CityName).HasMaxLength(50);

                entity.Property(e => e.EmailAddresses).HasMaxLength(50);

                entity.Property(e => e.FirstName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.FremoOwnerSignature).HasMaxLength(10);

                entity.Property(e => e.LastName)
                    .IsRequired()
                    .HasMaxLength(50);

                entity.Property(e => e.MiddleName).HasMaxLength(50);

                entity.Property(e => e.NickName).HasMaxLength(50);

                entity.Property(e => e.FoodRestrictions).HasDatabaseDefault("0");

                entity.HasOne(d => d.Country)
                    .WithMany(p => p.People)
                    .HasForeignKey(d => d.CountryId)
                    .OnDelete(DeleteBehavior.ClientSetNull);

                entity.HasOne(d => d.User)
                    .WithOne(p => p.Person)
                    .HasForeignKey<Person>(d => d.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.Property(e => e.FremoReservedAdresses).HasMaxLength(200);
                entity.HasIndex(e => e.UserId, "IX_Person_UserId").IsUnique().HasFilter("[UserId] IS NOT NULL");
                entity.HasIndex(e => e.CountryId, "IX_Person_CountryId");
            });
    }

    /// <summary>First name, nickname in quotation marks, middle and last name: Karl "Kalle" Svensson.</summary>
    public static string Name(this Person? person) =>
        person is null ? string.Empty :
        string.Join(' ', new[] { person.FirstName, string.IsNullOrWhiteSpace(person.NickName) ? null : $"\"{person.NickName}\"", person.MiddleName, person.LastName }.Where(part => !string.IsNullOrWhiteSpace(part)));

    /// <summary>
    /// Corrects the names when saving (decided 2026-11-19): a nickname isn't written in quotation marks in a name but in
    /// <see cref="Person.NickName"/>. A quoted part of the first, middle or last name moves there when the nickname is empty and
    /// the name isn't left empty; any other quotation marks are removed. Then the names are made ordinary text and capitalised.
    /// </summary>
    public static void CorrectNames(this Person person)
    {
        person.FirstName = person.FirstName.AsOrdinaryText();
        person.MiddleName = person.MiddleName.AsOrdinaryText();
        person.LastName = person.LastName.AsOrdinaryText();
        person.NickName = WithoutQuotationMarks(person.NickName.AsOrdinaryText());
        person.MiddleName = MovedNickName(person, person.MiddleName, required: false);
        person.FirstName = MovedNickName(person, person.FirstName, required: true);
        person.LastName = MovedNickName(person, person.LastName, required: true);
        person.FirstName = person.FirstName.Corrected(TextCase.GivenName);
        person.NickName = person.NickName.Corrected(TextCase.GivenName, TextCleanup.OrdinaryText | TextCleanup.NullIfEmpty);
        person.MiddleName = person.MiddleName.Corrected(TextCase.FamilyName, TextCleanup.OrdinaryText | TextCleanup.NullIfEmpty);
        person.LastName = person.LastName.Corrected(TextCase.FamilyName);
        person.CityName = person.CityName.Corrected(TextCase.Place);

        static string? MovedNickName(Person person, string? name, bool required)
        {
            if (string.IsNullOrEmpty(name)) return name;
            var quoted = QuotedPart().Match(name);
            if (quoted.Success && string.IsNullOrWhiteSpace(person.NickName))
            {
                var rest = WithoutQuotationMarks(name.Remove(quoted.Index, quoted.Length));
                if (!required || !string.IsNullOrEmpty(rest))
                {
                    person.NickName = quoted.Groups[1].Value.Trim();
                    return rest;
                }
            }
            return WithoutQuotationMarks(name);
        }

        static string? WithoutQuotationMarks(string? name) => name?.WithoutQuotationMarks().AsOrdinaryText();
    }

    [System.Text.RegularExpressions.GeneratedRegex("[\"«»]\\s*([^\"«»]+?)\\s*[\"«»]")]
    private static partial System.Text.RegularExpressions.Regex QuotedPart();


    public static string NameWithCity(this Person? person) =>
        person is not null ? $"{person.Name()}, {person.CityName}" : string.Empty;


    public static bool HasEmail([NotNullWhen(true)] this Person? person) =>
       !string.IsNullOrWhiteSpace(person.PrimaryEmail());

    public static string PrimaryEmail(this Person? person) =>
         person is null || string.IsNullOrWhiteSpace(person.EmailAddresses) ? string.Empty :
         person.EmailAddresses.ToItems()[0];

    public static bool IsInvited([NotNullWhen(true)] this Person? person) =>
        person is not null && person.User is not null && person.User.LastSignInTime is null;

    public static bool MayBeInvited([NotNullWhen(true)] this Person? person) =>
        person is not null && person.IsNeverLoggedIn() && person.HasEmail();

    public static bool HasIdExcept(this Person? me, int? id) =>
        id.HasValue && me is not null && me.UserId.HasValue && me.UserId.Value != id;

    public static string? UserStatus(this Person person) =>
        person.User is null ? Strings.No :
        string.IsNullOrWhiteSpace(person.User.HashedPassword) ? Strings.Invited :
        person.User.LastSignInTime.HasValue ? string.Format(Thread.CurrentThread.CurrentCulture, "{0:g}", person.User.LastSignInTime) :
        Strings.Yes;

    public static bool IsNeverLoggedIn(this Person? person) =>
        person is null || person.User is null || person.User.LastSignInTime is null;

    public static bool IsActiveUser(this Person? person) =>
        person?.User?.IsActiveUser() == true;

    public static string FremoNumber(this Person? person) =>
        person is null || !person.FremoMemberNumber.HasValue ? string.Empty :
        person.Country is null ? $"{person.FremoMemberNumber:0000000}" :
        person.FremoMemberNumber <= 9999 ? $"{person.Country.PhoneNumber:000}{person.FremoMemberNumber:0000}" :
        $"{person.FremoMemberNumber:0000000}";

    public static bool IsFremoMember(this Person person) =>
        person.FremoMemberNumber > 0;

}

